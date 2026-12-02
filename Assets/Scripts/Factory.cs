using System.Collections.Generic;
using UnityEngine;

// Base class of everything the player can build.
public abstract class Building : MonoBehaviour
{
    public BuildDef def;
    public int ax, az, rot;                       // anchor cell (back-centre of the footprint) and direction (0..3)
    public readonly List<Vector2Int> cells = new List<Vector2Int>();

    public Vector2Int OutCell { get { return new Vector2Int(ax + G.DX[rot] * def.d, az + G.DZ[rot] * def.d); } }
    public Building Out() { var c = OutCell; return Factory.I.At(c.x, c.y); }

    public virtual void Build() { }
    public virtual void Tick(float dt) { }
    public virtual bool Accept(Item it, Building from) { return false; }
    public virtual void Removed() { }
    public virtual string Status() { return ""; }
    public virtual void Interact() { }

    protected void Box(Vector3 center, Vector3 size)
    {
        var bc = gameObject.AddComponent<BoxCollider>();
        bc.center = center; bc.size = size;
    }

    // Footprint: width w is centred on the anchor column, depth d runs forward from the anchor row.
    public static List<Vector2Int> Footprint(BuildDef d, int ax, int az, int rot)
    {
        var l = new List<Vector2Int>();
        int hw = (d.w - 1) / 2;
        for (int j = 0; j < d.d; j++)
            for (int i = -hw; i <= hw; i++)
                l.Add(new Vector2Int(ax + i * G.RX[rot] + j * G.DX[rot], az + i * G.RZ[rot] + j * G.DZ[rot]));
        return l;
    }
}

// Owns the grid, runs every machine, and draws the items that ride on belts.
public class Factory : MonoBehaviour
{
    public static Factory I;
    public static int Points;

    public Building[,] grid;
    public ResourceNode[,] nodeAt;
    public bool[,] buildable;
    public readonly List<Building> all = new List<Building>();
    readonly List<Belt> belts = new List<Belt>();

    Material[] itemMats;
    List<Matrix4x4>[] drawLists;
    Matrix4x4[] buf = new Matrix4x4[1000];
    float scroll;

    void Awake()
    {
        I = this;
        Vis.Init();
        itemMats = new Material[Items.Count];
        drawLists = new List<Matrix4x4>[Items.Count];
        for (int i = 1; i < Items.Count; i++)
        {
            Item it = (Item)i;
            bool metal = Items.IsMetal(it);
            itemMats[i] = GameMats.Instanced(Items.Col(it), metal ? 0.6f : 0.25f, metal ? 0.8f : 0f);
            drawLists[i] = new List<Matrix4x4>();
        }
    }

    void OnDestroy() { if (I == this) I = null; }

    public void Init(bool[,] buildableMap, ResourceNode[,] nodes)
    {
        grid = new Building[G.N, G.N];
        buildable = buildableMap;
        nodeAt = nodes;
        Points = 0;
    }

    public Building At(int x, int z) { return G.In(x, z) ? grid[x, z] : null; }

    public static void AddPoints(int n)
    {
        int old = Points;
        Points += n;
        for (int i = 0; i < Defs.All.Length; i++)
        {
            var d = Defs.All[i];
            if (d.unlock > 0 && old < d.unlock && Points >= d.unlock) Hud.Say("UNLOCKED: " + d.name);
        }
    }

    // ------------------------------------------------------------------ placing / removing
    public bool CanPlace(BuildDef d, int ax, int az, int rot, out string why)
    {
        why = "";
        if (!Defs.Unlocked(d)) { why = "Locked: needs " + d.unlock + " points"; return false; }
        var fp = Building.Footprint(d, ax, az, rot);
        for (int i = 0; i < fp.Count; i++)
        {
            int x = fp[i].x, z = fp[i].y;
            if (!G.In(x, z)) { why = "Out of bounds"; return false; }
            if (grid[x, z] != null) { why = "Something is already here"; return false; }
            if (d.IsMiner)
            {
                if (nodeAt[x, z] == null) { why = "Miners go on a resource node"; return false; }
            }
            else
            {
                if (!buildable[x, z]) { why = "Can't build on slopes"; return false; }
                if (nodeAt[x, z] != null) { why = "Resource node in the way"; return false; }
            }
        }
        return true;
    }

    public Building Place(BuildDef d, int ax, int az, int rot)
    {
        var go = new GameObject(d.name);
        go.transform.SetParent(transform, false);
        go.layer = 9;
        Building b;
        switch (d.kind)
        {
            case BuildKind.Belt: b = go.AddComponent<Belt>(); break;
            case BuildKind.Miner:
            case BuildKind.MinerMk2: b = go.AddComponent<Miner>(); break;
            case BuildKind.Splitter:
            case BuildKind.Merger: b = go.AddComponent<Router>(); break;
            case BuildKind.Smelter:
            case BuildKind.Constructor:
            case BuildKind.Foundry:
            case BuildKind.Assembler: b = go.AddComponent<Machine>(); break;
            case BuildKind.Storage: b = go.AddComponent<Storage>(); break;
            default: b = go.AddComponent<Sink>(); break;
        }
        b.def = d; b.ax = ax; b.az = az; b.rot = rot;
        b.cells.AddRange(Building.Footprint(d, ax, az, rot));
        for (int i = 0; i < b.cells.Count; i++) grid[b.cells[i].x, b.cells[i].y] = b;

        Vector3 fwd = new Vector3(G.DX[rot], 0f, G.DZ[rot]);
        go.transform.position = G.CellCenter(ax, az) + fwd * ((d.d - 1) * 0.5f * G.CELL);
        go.transform.rotation = Quaternion.Euler(0f, rot * 90f, 0f);

        all.Add(b);
        var belt = b as Belt;
        if (belt != null) belts.Add(belt);
        b.Build();
        RefreshAround(b);
        return b;
    }

    public void Remove(Building b)
    {
        b.Removed();
        for (int i = 0; i < b.cells.Count; i++)
            if (grid[b.cells[i].x, b.cells[i].y] == b) grid[b.cells[i].x, b.cells[i].y] = null;
        all.Remove(b);
        var belt = b as Belt;
        if (belt != null) belts.Remove(belt);
        RefreshAround(b);
        Destroy(b.gameObject);
    }

    public void SetBeltRot(Belt b, int rot)
    {
        b.rot = rot;
        b.transform.rotation = Quaternion.Euler(0f, rot * 90f, 0f);
        b.RefreshShape();
        RefreshAround(b);
    }

    // belts next to a changed building may need to turn into a corner piece (or back)
    void RefreshAround(Building b)
    {
        for (int i = 0; i < b.cells.Count; i++)
            for (int d = 0; d < 4; d++)
            {
                var nb = At(b.cells[i].x + G.DX[d], b.cells[i].y + G.DZ[d]) as Belt;
                if (nb != null && nb != b) nb.RefreshShape();
            }
        var self = b as Belt;
        if (self != null && self.gameObject != null) self.RefreshShape();
    }

    // ------------------------------------------------------------------ simulation
    void Update()
    {
        if (grid == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        for (int i = 0; i < all.Count; i++) all[i].Tick(dt);

        // belt surface scrolls at belt speed: 4 texture tiles per cell, belt speed is 1 cell per second
        scroll = Mathf.Repeat(scroll + dt * Belt.Speed * 4f, 1f);
        if (Vis.BeltMat != null) Vis.BeltMat.SetTextureOffset("_BaseMap", new Vector2(0f, -scroll));
    }

    void LateUpdate()
    {
        if (grid == null) return;
        for (int i = 1; i < Items.Count; i++) drawLists[i].Clear();
        for (int i = 0; i < belts.Count; i++) belts[i].Draw(drawLists);
        for (int i = 1; i < Items.Count; i++)
        {
            var l = drawLists[i];
            int cnt = l.Count, start = 0;
            while (start < cnt)
            {
                int n = Mathf.Min(1000, cnt - start);
                l.CopyTo(start, buf, 0, n);
                Graphics.DrawMeshInstanced(MeshKit.Cube, 0, itemMats[i], buf, n, null, UnityEngine.Rendering.ShadowCastingMode.Off, false);
                start += n;
            }
        }
    }
}
