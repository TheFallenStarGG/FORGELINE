using System.Collections.Generic;
using UnityEngine;

public static class Vis
{
    public static Material Dark, Steel, Yellow, Rust, Blue, Orange, Teal, Purple, Crate, FoundryBody;
    public static Material GlowOrange, GlowCyan, GlowMagenta, GlowGreen, GlowAmber, GlowRed, BeltMat;
    static bool inited;

    public static void Init()
    {
        if (inited) return;
        inited = true;
        Dark = GameMats.Lit(new Color(0.16f, 0.17f, 0.20f), 0.4f, 0.5f);
        Steel = GameMats.Lit(new Color(0.58f, 0.61f, 0.66f), 0.6f, 0.8f);
        Yellow = GameMats.Lit(new Color(0.95f, 0.70f, 0.12f), 0.45f, 0.2f);
        Rust = GameMats.Lit(new Color(0.58f, 0.30f, 0.20f), 0.3f, 0.3f);
        Blue = GameMats.Lit(new Color(0.20f, 0.45f, 0.75f), 0.5f, 0.4f);
        Orange = GameMats.Lit(new Color(0.90f, 0.45f, 0.12f), 0.4f, 0.3f);
        Teal = GameMats.Lit(new Color(0.15f, 0.60f, 0.62f), 0.5f, 0.3f);
        Purple = GameMats.Lit(new Color(0.50f, 0.25f, 0.70f), 0.5f, 0.3f);
        Crate = GameMats.Lit(new Color(0.70f, 0.55f, 0.30f), 0.3f, 0.1f);
        FoundryBody = GameMats.Lit(new Color(0.55f, 0.24f, 0.10f), 0.3f, 0.4f);
        GlowOrange = GameMats.Emissive(new Color(0.3f, 0.1f, 0.02f), new Color(1f, 0.45f, 0.1f), 1.8f);
        GlowCyan = GameMats.Emissive(new Color(0.05f, 0.2f, 0.25f), new Color(0.2f, 0.9f, 1f), 1.6f);
        GlowMagenta = GameMats.Emissive(new Color(0.25f, 0.05f, 0.2f), new Color(1f, 0.2f, 0.8f), 1.8f);
        GlowGreen = GameMats.Emissive(new Color(0.02f, 0.2f, 0.05f), new Color(0.2f, 1f, 0.3f), 2.2f);
        GlowAmber = GameMats.Emissive(new Color(0.2f, 0.12f, 0.02f), new Color(1f, 0.7f, 0.1f), 1.4f);
        GlowRed = GameMats.Emissive(new Color(0.25f, 0.02f, 0.02f), new Color(1f, 0.15f, 0.1f), 2.2f);

        var tex = new Texture2D(32, 32, TextureFormat.RGBA32, true);
        var px = new Color32[32 * 32];
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Mathf.Repeat(y + Mathf.Abs(x - 15.5f), 32f);
                px[y * 32 + x] = d < 8f ? new Color32(150, 154, 166, 255) : new Color32(36, 38, 46, 255);
            }
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply(true);
        BeltMat = GameMats.Lit(Color.white, 0.25f, 0.2f, tex);
    }

    static GameObject Make(Mesh mesh, Transform parent, Vector3 pos, Vector3 size, Material m)
    {
        var go = new GameObject("part");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    public static GameObject Box(Transform p, Vector3 pos, Vector3 size, Material m) { return Make(MeshKit.Cube, p, pos, size, m); }
    public static GameObject Cyl(Transform p, Vector3 pos, Vector3 size, Material m) { return Make(MeshKit.Cylinder, p, pos, size, m); }
    public static GameObject Cone(Transform p, Vector3 pos, Vector3 size, Material m) { return Make(MeshKit.Cone, p, pos, size, m); }
}

public class Belt : Building
{
    public const float Speed = 1f;
    public const float Gap = 0.5f;
    public static float Top = 0.205f;

    readonly List<float> pos = new List<float>();
    readonly List<Item> its = new List<Item>();
    bool curved;
    int sideDir;
    GameObject vis;
    Vector3 center, fwdV, sideV;

    public override void Build()
    {
        if (KitVis.BeltOk) Box(new Vector3(0f, 0.2f, 0f), new Vector3(2f, 0.4f, 2f));
        else Box(new Vector3(0f, 0.15f, 0f), new Vector3(2f, 0.3f, 2f));
        RefreshShape();
    }

    bool FeedsInto(int x, int z)
    {
        var bl = Factory.I.At(x, z) as Belt;
        return bl != null && bl.ax + G.DX[bl.rot] == ax && bl.az + G.DZ[bl.rot] == az;
    }

    public void RefreshShape()
    {
        int back = (rot + 2) % 4, left = (rot + 3) % 4, right = (rot + 1) % 4;
        curved = false;
        if (!FeedsInto(ax + G.DX[back], az + G.DZ[back]))
        {
            if (FeedsInto(ax + G.DX[left], az + G.DZ[left])) { curved = true; sideDir = left; }
            else if (FeedsInto(ax + G.DX[right], az + G.DZ[right])) { curved = true; sideDir = right; }
        }
        BuildVisual();
    }

    void BuildVisual()
    {
        if (vis != null) Destroy(vis);
        vis = new GameObject("vis");
        vis.transform.SetParent(transform, false);
        var t = vis.transform;
        fwdV = new Vector3(G.DX[rot], 0f, G.DZ[rot]);
        center = transform.position;
        bool kit = KitVis.BeltOk;
        Top = kit ? 0.43f : 0.205f;
        if (!curved)
        {
            if (kit)
            {
                KitVis.BeltPiece(t, false, false);
                Surf(t, new Vector3(0f, 0f, -1f), new Vector3(0f, 0f, 1f), 0f, 0.41f, 1.5f);
            }
            else Seg(t, new Vector3(0f, 0f, -1f), new Vector3(0f, 0f, 1f), 0f);
        }
        else
        {
            float sx = (sideDir == (rot + 3) % 4) ? -1f : 1f;
            sideV = new Vector3(G.DX[sideDir], 0f, G.DZ[sideDir]);
            if (kit)
            {
                KitVis.BeltPiece(t, true, sx < 0f);
                Surf(t, new Vector3(sx, 0f, 0f), Vector3.zero, 0f, 0.47f, 1.2f);
                Surf(t, Vector3.zero, new Vector3(0f, 0f, 1f), 0.6f, 0.47f, 1.2f);
            }
            else
            {
                Seg(t, new Vector3(sx, 0f, 0f), Vector3.zero, 0f);
                Seg(t, Vector3.zero, new Vector3(0f, 0f, 1f), 0.85f);
            }
        }
    }

    static Mesh PlaneFor(float len) { return MeshKit.Plane(1.3f, len, len * 2f); }

    void Surf(Transform t, Vector3 a, Vector3 b, float extra, float y, float width)
    {
        Vector3 dir = b - a;
        float len = dir.magnitude;
        dir /= len;
        Quaternion q = Quaternion.LookRotation(dir, Vector3.up);
        Vector3 sa = a - dir * extra;
        float slen = len + extra;
        var surf = new GameObject("surface");
        surf.transform.SetParent(t, false);
        surf.transform.localPosition = (sa + b) * 0.5f + Vector3.up * y;
        surf.transform.localRotation = q;
        surf.AddComponent<MeshFilter>().sharedMesh = MeshKit.Plane(width, slen, slen * 2f);
        surf.AddComponent<MeshRenderer>().sharedMaterial = Vis.BeltMat;
    }

    void Seg(Transform t, Vector3 a, Vector3 b, float extra)
    {
        Vector3 dir = b - a;
        float len = dir.magnitude;
        dir /= len;
        Quaternion q = Quaternion.LookRotation(dir, Vector3.up);
        Vector3 sa = a - dir * extra;
        float slen = len + extra;
        Vector3 mid = (sa + b) * 0.5f;

        var slab = Vis.Box(t, mid + Vector3.up * 0.1f, new Vector3(1.7f, 0.2f, slen), Vis.Dark);
        slab.transform.localRotation = q;
        for (int s = -1; s <= 1; s += 2)
        {
            var rail = Vis.Box(t, mid + q * new Vector3(s * 0.8f, 0f, 0f) + Vector3.up * 0.26f, new Vector3(0.1f, 0.12f, slen), Vis.Yellow);
            rail.transform.localRotation = q;
        }
        var surf = new GameObject("surface");
        surf.transform.SetParent(t, false);
        surf.transform.localPosition = (a + b) * 0.5f + Vector3.up * 0.205f;
        surf.transform.localRotation = q;
        surf.AddComponent<MeshFilter>().sharedMesh = PlaneFor(len);
        surf.AddComponent<MeshRenderer>().sharedMaterial = Vis.BeltMat;
    }

    bool IsFront(Building from)
    {
        return from != null && Factory.I.At(ax + G.DX[rot], az + G.DZ[rot]) == from;
    }

    public override bool Accept(Item it, Building from)
    {
        if (IsFront(from)) return false;
        if (its.Count > 0 && pos[its.Count - 1] < Gap) return false;
        its.Add(it);
        pos.Add(0f);
        return true;
    }

    public override void Tick(float dt)
    {
        int n = its.Count;
        if (n == 0) return;
        for (int i = 0; i < n; i++)
        {
            float lim = i == 0 ? 1f : pos[i - 1] - Gap;
            float np = pos[i] + Speed * dt;
            if (np > lim) np = lim;
            if (np < pos[i]) np = pos[i];
            pos[i] = np;
        }
        if (pos[0] >= 0.999f)
        {
            var nb = Factory.I.At(ax + G.DX[rot], az + G.DZ[rot]);
            if (nb != null && nb.Accept(its[0], this)) { its.RemoveAt(0); pos.RemoveAt(0); }
        }
    }

    Vector3 ItemPos(float p)
    {
        float t = 0.125f + 0.75f * p;
        if (!curved) return center + fwdV * ((t - 0.5f) * G.CELL);
        if (t < 0.5f) return Vector3.Lerp(center + sideV * (G.CELL * 0.5f), center, t * 2f);
        return Vector3.Lerp(center, center + fwdV * (G.CELL * 0.5f), (t - 0.5f) * 2f);
    }

    public void Draw(List<Matrix4x4>[] lists)
    {
        if (its.Count == 0) return;
        Quaternion q = Quaternion.LookRotation(fwdV, Vector3.up);
        for (int i = 0; i < its.Count; i++)
        {
            Vector3 sc = Items.Scale(its[i]);
            Vector3 p = ItemPos(pos[i]);
            p.y = Top + sc.y * 0.5f;
            lists[(int)its[i]].Add(Matrix4x4.TRS(p, q, sc));
        }
    }

    public override string Status() { return its.Count + " item(s) on belt"; }
}

public class Miner : Building
{
    ResourceNode node;
    float timer;
    int buf;
    Transform rotor;
    bool running;

    float Mk { get { return def.kind == BuildKind.MinerMk2 ? 2f : 1f; } }
    public float Rate { get { return node == null ? 0f : 0.5f * node.mult * Mk; } }

    public override void Build()
    {
        node = Factory.I.nodeAt[ax, az];
        var t = transform;
        bool mk2 = def.kind == BuildKind.MinerMk2;
        if (KitVis.MinerVis(this, mk2))
        {
            Box(new Vector3(0f, 1.8f, 0f), new Vector3(2f, 3.6f, 2f));
            return;
        }
        Material body = mk2 ? Vis.Yellow : Vis.Orange;
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Vis.Box(t, new Vector3(sx * 0.8f, 0.7f, sz * 0.8f), new Vector3(0.18f, 1.4f, 0.18f), Vis.Dark);
        Vis.Box(t, new Vector3(0f, 1.45f, 0f), new Vector3(1.9f, 0.22f, 1.9f), Vis.Dark);
        Vis.Cyl(t, new Vector3(0f, 2.05f, 0f), new Vector3(1.2f, 1.0f, 1.2f), body);
        Vis.Cyl(t, new Vector3(0f, 2.7f, 0f), new Vector3(0.7f, 0.35f, 0.7f), Vis.Steel);
        var r = Vis.Box(t, new Vector3(0f, 3.0f, 0f), new Vector3(1.5f, 0.1f, 0.18f), Vis.Steel);
        rotor = r.transform;
        Vis.Box(t, new Vector3(0f, 1.2f, 1.0f), new Vector3(0.5f, 0.35f, 0.7f), Vis.Steel);
        Vis.Box(t, new Vector3(0.45f, 2.3f, 0.45f), new Vector3(0.14f, 0.14f, 0.14f), mk2 ? Vis.GlowAmber : Vis.GlowGreen);
        Box(new Vector3(0f, 1.5f, 0f), new Vector3(2f, 3f, 2f));
    }

    public override float PowerDraw() { return node != null && buf < 5 ? def.draw : 0f; }
    public override bool HumOn { get { return running; } }
    public override string HumClip { get { return "hum_miner"; } }

    public override void Tick(float dt)
    {
        if (node == null) return;
        float pf = PowerFactor();
        running = buf < 5 && pf > 0.01f;
        if (running)
        {
            timer += dt * Rate * pf;
            while (timer >= 1f) { timer -= 1f; if (buf < 5) buf++; }
            if (rotor != null) rotor.Rotate(0f, 180f * dt * Rate * 2f * pf, 0f);
        }
        else if (buf >= 5) timer = 0f;
        if (buf > 0)
        {
            var nb = Out();
            if (nb != null && nb.Accept(node.item, this)) buf--;
        }
    }

    public override string Status()
    {
        if (node == null) return "";
        string s = Items.Name(node.item) + " (" + node.PurityName + " node) - " + Rate.ToString("0.0") + "/s";
        if (PowerFactor() < 0.01f) s += "\n<color=#ff9a5a>NO POWER - put a Power Pole within 9 m</color>";
        else if (PowerFactor() < 0.99f) s += "\n<color=#ffd25a>low power: " + Mathf.RoundToInt(PowerFactor() * 100f) + "%</color>";
        else if (buf >= 5) s += " - output blocked";
        return s;
    }
}

public class Machine : Building
{
    public MachineKind kind;
    public Recipe recipe;
    public int[] inBuf;
    public int outCount;
    float progress, outT;
    bool working;
    Renderer statusLight;
    int lastState = -1;

    public bool Working { get { return working; } }
    public float Progress { get { return recipe == null || recipe.time <= 0f ? 0f : progress / recipe.time; } }
    bool OutputFull { get { return recipe != null && outCount + recipe.outN > recipe.outN * 3; } }

    public override void Build()
    {
        var t = transform;
        switch (def.kind)
        {
            case BuildKind.Smelter: kind = MachineKind.Smelter; break;
            case BuildKind.Constructor: kind = MachineKind.Constructor; break;
            case BuildKind.Foundry: kind = MachineKind.Foundry; break;
            default: kind = MachineKind.Assembler; break;
        }

        var kitLight = KitVis.MachineVis(this, kind);
        if (kitLight != null)
        {
            statusLight = kitLight;
            if (kind == MachineKind.Assembler) Box(new Vector3(0f, 1.6f, 0f), new Vector3(5.9f, 3.2f, 3.9f));
            else Box(new Vector3(0f, 1.7f, 0f), new Vector3(1.9f, 3.4f, 3.9f));
            SetRecipe(Recipes.For(kind)[0], false);
            return;
        }

        float hw = def.w * 1f, hl = def.d * 1f;
        Vis.Box(t, new Vector3(0f, 0.12f, 0f), new Vector3(hw * 2f - 0.1f, 0.24f, hl * 2f - 0.1f), Vis.Dark);

        switch (kind)
        {
            case MachineKind.Smelter:
                Vis.Box(t, new Vector3(0f, 1.0f, -0.3f), new Vector3(1.6f, 1.5f, 2.3f), Vis.Rust);
                Vis.Box(t, new Vector3(0f, 0.8f, 0.88f), new Vector3(0.9f, 0.6f, 0.08f), Vis.GlowOrange);
                var smChim = Vis.Cyl(t, new Vector3(0.45f, 2.35f, -0.9f), new Vector3(0.55f, 1.2f, 0.55f), Vis.Dark);
                Mdl.Swap(new[] { smChim }, "city-industrial", Mdl.K("chimney-large", "chimney-medium", "chimney"), t, new Vector3(0.45f, 1.75f, -0.9f), Fit.Height, 2.4f);
                Box(new Vector3(0f, 1.1f, 0f), new Vector3(1.9f, 2.2f, 3.9f));
                break;
            case MachineKind.Constructor:
                Vis.Box(t, new Vector3(0f, 0.95f, -0.2f), new Vector3(1.6f, 1.4f, 2.2f), Vis.Blue);
                Vis.Box(t, new Vector3(0f, 1.9f, -0.2f), new Vector3(1.3f, 0.5f, 1.8f), Vis.Steel);
                var coArm = Vis.Cyl(t, new Vector3(0f, 2.4f, 0.1f), new Vector3(0.4f, 0.7f, 0.4f), Vis.Steel);
                Mdl.Swap(new[] { coArm }, "conveyor-kit", Mdl.K("robot-arm-a", "robot-arm"), t, new Vector3(0f, 2.15f, -0.1f), Fit.Height, 1.7f);
                Vis.Box(t, new Vector3(0f, 1.0f, 0.92f), new Vector3(1.0f, 0.5f, 0.06f), Vis.GlowCyan);
                Box(new Vector3(0f, 1.1f, 0f), new Vector3(1.9f, 2.2f, 3.9f));
                break;
            case MachineKind.Foundry:
                Vis.Box(t, new Vector3(0f, 1.15f, -0.2f), new Vector3(1.7f, 1.8f, 2.4f), Vis.FoundryBody);
                var foA = Vis.Cyl(t, new Vector3(-0.45f, 2.7f, -0.9f), new Vector3(0.5f, 1.6f, 0.5f), Vis.Dark);
                var foB = Vis.Cyl(t, new Vector3(0.45f, 2.7f, -0.9f), new Vector3(0.5f, 1.6f, 0.5f), Vis.Dark);
                if (Mdl.Swap(new[] { foA }, "city-industrial", Mdl.K("chimney-medium", "chimney-large", "chimney"), t, new Vector3(-0.45f, 2.05f, -0.9f), Fit.Height, 2.8f))
                    Mdl.Swap(new[] { foB }, "city-industrial", Mdl.K("chimney-medium", "chimney-large", "chimney"), t, new Vector3(0.45f, 2.05f, -0.9f), Fit.Height, 2.8f);
                Vis.Box(t, new Vector3(0f, 1.0f, 1.03f), new Vector3(1.1f, 0.5f, 0.06f), Vis.GlowOrange);
                Box(new Vector3(0f, 1.3f, 0f), new Vector3(1.9f, 2.6f, 3.9f));
                break;
            default:
                Vis.Box(t, new Vector3(0f, 1.1f, -0.2f), new Vector3(5.0f, 1.7f, 2.4f), Vis.Blue);
                Vis.Box(t, new Vector3(0f, 2.15f, -0.2f), new Vector3(4.4f, 0.4f, 2.0f), Vis.Dark);
                var asA = Vis.Cyl(t, new Vector3(-1.2f, 2.8f, 0.3f), new Vector3(0.4f, 1.2f, 0.4f), Vis.Steel);
                var asB = Vis.Cyl(t, new Vector3(1.2f, 2.8f, 0.3f), new Vector3(0.4f, 1.2f, 0.4f), Vis.Steel);
                if (Mdl.Swap(new[] { asA }, "conveyor-kit", Mdl.K("robot-arm-b", "robot-arm-a", "robot-arm"), t, new Vector3(-1.2f, 2.35f, 0.3f), Fit.Height, 2.0f))
                    Mdl.Swap(new[] { asB }, "conveyor-kit", Mdl.K("robot-arm-b", "robot-arm-a", "robot-arm"), t, new Vector3(1.2f, 2.35f, 0.3f), Fit.Height, 2.0f, 180f);
                Vis.Box(t, new Vector3(0f, 1.2f, 1.02f), new Vector3(3.0f, 0.7f, 0.06f), Vis.GlowCyan);
                Box(new Vector3(0f, 1.2f, 0f), new Vector3(5.9f, 2.4f, 3.9f));
                break;
        }
        Vis.Box(t, new Vector3(0f, 0.45f, hl - 0.55f), new Vector3(0.7f, 0.5f, 1.1f), Vis.Steel);
        if (def.w == 3)
        {
            Vis.Box(t, new Vector3(-1.2f, 0.5f, -hl + 0.4f), new Vector3(1.0f, 0.6f, 0.8f), Vis.Steel);
            Vis.Box(t, new Vector3(1.2f, 0.5f, -hl + 0.4f), new Vector3(1.0f, 0.6f, 0.8f), Vis.Steel);
        }
        else Vis.Box(t, new Vector3(0f, 0.5f, -hl + 0.4f), new Vector3(1.0f, 0.6f, 0.8f), Vis.Steel);

        var l = Vis.Box(t, new Vector3(def.w == 3 ? 2.2f : -0.6f, def.w == 3 ? 2.5f : 2.0f, 0.5f), new Vector3(0.25f, 0.2f, 0.25f), Vis.GlowAmber);
        statusLight = l.GetComponent<Renderer>();

        SetRecipe(Recipes.For(kind)[0], false);
    }

    public void SetRecipe(Recipe r, bool refund)
    {
        if (refund && recipe != null)
        {
            for (int i = 0; i < recipe.ins.Length; i++) if (inBuf[i] > 0) Inv.Add(recipe.ins[i].item, inBuf[i]);
            if (outCount > 0) Inv.Add(recipe.output, outCount);
        }
        recipe = r;
        inBuf = new int[r.ins.Length];
        outCount = 0; progress = 0f; working = false; lastState = -1;
    }

    public override void Removed()
    {
        if (recipe == null) return;
        for (int i = 0; i < recipe.ins.Length; i++) if (inBuf[i] > 0) Inv.Add(recipe.ins[i].item, inBuf[i]);
        if (outCount > 0) Inv.Add(recipe.output, outCount);
    }

    public override bool Accept(Item it, Building from)
    {
        if (recipe == null) return false;
        for (int i = 0; i < recipe.ins.Length; i++)
            if (recipe.ins[i].item == it && inBuf[i] < recipe.ins[i].n * 2) { inBuf[i]++; return true; }
        return false;
    }

    bool HasInputs()
    {
        for (int i = 0; i < recipe.ins.Length; i++) if (inBuf[i] < recipe.ins[i].n) return false;
        return true;
    }

    public override bool Usable { get { return true; } }
    public override bool HumOn { get { return working && PowerFactor() > 0.05f; } }
    public override string HumClip { get { return "hum_machine"; } }
    public override float PowerDraw()
    {
        if (recipe == null) return 0f;
        return (working || (!OutputFull && HasInputs())) ? def.draw : 0f;
    }

    public override void Tick(float dt)
    {
        if (recipe == null) return;
        float k = PowerFactor();
        if (outCount > 0)
        {
            outT += dt;
            if (outT >= 0.2f)
            {
                outT = 0f;
                var nb = Out();
                if (nb != null && nb.Accept(recipe.output, this)) outCount--;
            }
        }
        if (!working && !OutputFull && k > 0.01f && HasInputs())
        {
            for (int i = 0; i < recipe.ins.Length; i++) inBuf[i] -= recipe.ins[i].n;
            working = true; progress = 0f;
        }
        if (working)
        {
            progress += dt * k;
            if (progress >= recipe.time) { working = false; outCount += recipe.outN; }
        }
        int st = k < 0.01f ? 3 : (working ? 0 : (OutputFull ? 2 : 1));
        if (st != lastState && statusLight != null)
        {
            lastState = st;
            statusLight.sharedMaterial = st == 0 ? Vis.GlowGreen : (st == 2 ? Vis.GlowRed : (st == 3 ? Vis.Dark : Vis.GlowAmber));
        }
    }

    public override void Interact() { Hud.OpenMachine(this); }

    public override string Status()
    {
        if (recipe == null) return "";
        string s = recipe.name + " - ";
        if (PowerFactor() < 0.01f) s += "<color=#ff9a5a>NO POWER</color>";
        else if (working) s += "working " + Mathf.RoundToInt(Progress * 100f) + "%" + (PowerFactor() < 0.99f ? "  <color=#ffd25a>(low power " + Mathf.RoundToInt(PowerFactor() * 100f) + "%)</color>" : "");
        else if (OutputFull) s += "output blocked";
        else s += "waiting for input";
        return s;
    }

    public string BufferText()
    {
        if (recipe == null) return "";
        string s = "Inputs:  ";
        for (int i = 0; i < recipe.ins.Length; i++)
        {
            if (i > 0) s += "    ";
            s += Items.Name(recipe.ins[i].item) + " " + inBuf[i] + "/" + recipe.ins[i].n * 2;
        }
        return s + "\nOutput waiting:  " + outCount + " " + Items.Name(recipe.output);
    }
}

public class Router : Building
{
    bool has;
    Item held;
    Building src;
    float delay;
    int rr;

    bool IsSplitter { get { return def.kind == BuildKind.Splitter; } }

    public override void Build()
    {
        var t = transform;
        bool sp = IsSplitter;
        if (KitVis.RouterVis(this, sp))
        {
            Box(new Vector3(0f, 0.3f, 0f), new Vector3(1.9f, 0.6f, 1.9f));
            return;
        }
        Vis.Box(t, new Vector3(0f, 0.2f, 0f), new Vector3(1.7f, 0.4f, 1.7f), Vis.Dark);
        Vis.Box(t, new Vector3(0f, 0.43f, 0f), new Vector3(1.3f, 0.12f, 1.3f), sp ? Vis.Teal : Vis.Purple);
        Mdl.Spawn("conveyor-kit", Mdl.K(sp ? "scanner-low" : "scanner-high", "scanner"), t, new Vector3(0f, 0.46f, 0f), Fit.Footprint, 1.7f, 0f);
        Material g = sp ? Vis.GlowCyan : Vis.GlowMagenta;
        Vis.Box(t, new Vector3(0f, 0.52f, 0.6f), new Vector3(0.35f, 0.1f, 0.35f), g);
        if (sp)
        {
            Vis.Box(t, new Vector3(-0.6f, 0.52f, 0f), new Vector3(0.35f, 0.1f, 0.35f), g);
            Vis.Box(t, new Vector3(0.6f, 0.52f, 0f), new Vector3(0.35f, 0.1f, 0.35f), g);
        }
        else
        {
            Vis.Box(t, new Vector3(-0.6f, 0.52f, 0f), new Vector3(0.2f, 0.1f, 0.2f), Vis.Steel);
            Vis.Box(t, new Vector3(0.6f, 0.52f, 0f), new Vector3(0.2f, 0.1f, 0.2f), Vis.Steel);
            Vis.Box(t, new Vector3(0f, 0.52f, -0.6f), new Vector3(0.2f, 0.1f, 0.2f), Vis.Steel);
        }
        Box(new Vector3(0f, 0.3f, 0f), new Vector3(1.9f, 0.6f, 1.9f));
    }

    public override bool Accept(Item it, Building from)
    {
        if (has) return false;
        held = it; has = true; src = from; delay = 0f;
        return true;
    }

    public override void Tick(float dt)
    {
        if (!has) return;
        delay += dt;
        if (delay < 0.2f) return;
        int n = IsSplitter ? 3 : 1;
        for (int k = 0; k < n; k++)
        {
            int idx = (rr + k) % n;
            int dir = idx == 0 ? rot : (idx == 1 ? (rot + 3) % 4 : (rot + 1) % 4);
            var nb = Factory.I.At(ax + G.DX[dir], az + G.DZ[dir]);
            if (nb == null || nb == src) continue;
            if (nb.Accept(held, this)) { has = false; rr = (idx + 1) % n; return; }
        }
    }

    public override string Status() { return IsSplitter ? "Splits into front / left / right" : "Merges into front"; }
}

public class Storage : Building
{
    public const int Cap = 400;
    public int[] store = new int[Items.Count];
    public int total;
    float t;
    int rr = 1;

    public override void Build()
    {
        var tr = transform;
        if (KitVis.StorageVis(tr))
        {
            Box(new Vector3(0f, 0.85f, 0f), new Vector3(1.9f, 1.7f, 1.9f));
            return;
        }
        var crate = Vis.Box(tr, new Vector3(0f, 0.65f, 0f), new Vector3(1.7f, 1.3f, 1.7f), Vis.Crate);
        var lid = Vis.Box(tr, new Vector3(0f, 1.34f, 0f), new Vector3(1.85f, 0.14f, 1.85f), Vis.Steel);
        var stripe = Vis.Box(tr, new Vector3(0f, 0.65f, 0f), new Vector3(1.78f, 0.2f, 1.78f), Vis.Yellow);
        Mdl.Swap(new[] { crate, lid, stripe }, "conveyor-kit", Mdl.K("box-large", "box-wide", "box"), tr, Vector3.zero, Fit.Footprint, 1.7f);
        Vis.Box(tr, new Vector3(0f, 0.45f, 0.95f), new Vector3(0.5f, 0.3f, 0.4f), Vis.Steel);
        Box(new Vector3(0f, 0.7f, 0f), new Vector3(1.9f, 1.4f, 1.9f));
    }

    public override bool Accept(Item it, Building from)
    {
        if (total >= Cap) return false;
        store[(int)it]++; total++;
        return true;
    }

    public override void Tick(float dt)
    {
        if (total <= 0) return;
        t += dt;
        if (t < 0.25f) return;
        t = 0f;
        var nb = Out();
        if (nb == null) return;
        for (int k = 0; k < Items.Count; k++)
        {
            int i = (rr + k) % Items.Count;
            if (i == 0 || store[i] == 0) continue;
            if (nb.Accept((Item)i, this)) { store[i]--; total--; rr = i + 1; return; }
        }
    }

    public void TakeAll()
    {
        for (int i = 1; i < Items.Count; i++)
            if (store[i] > 0) { Inv.Add((Item)i, store[i]); store[i] = 0; }
        total = 0;
    }

    public override void Removed() { TakeAll(); }
    public override bool Usable { get { return true; } }
    public override void Interact() { Hud.OpenStorage(this); }
    public override string Status() { return total + " / " + Cap + " items"; }
}

public class Sink : Building
{
    public int received;
    Transform ring;

    public override void Build()
    {
        var t = transform;
        ring = KitVis.SinkVis(this);
        if (ring != null)
        {
            Box(new Vector3(0f, 1.6f, 0f), new Vector3(5.8f, 3.2f, 5.8f));
            return;
        }
        Vis.Box(t, new Vector3(0f, 0.15f, 0f), new Vector3(5.8f, 0.3f, 5.8f), Vis.Dark);
        Vis.Box(t, new Vector3(0f, 0.35f, 0f), new Vector3(5.0f, 0.1f, 5.0f), Vis.Purple);
        var funnel = Vis.Cone(t, new Vector3(0f, 2.3f, 0f), new Vector3(3.6f, 1.6f, 3.6f), Vis.Steel);
        funnel.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
        Vis.Cyl(t, new Vector3(0f, 1.0f, 0f), new Vector3(1.0f, 1.4f, 1.0f), Vis.Purple);
        Vis.Cyl(t, new Vector3(0f, 1.3f, 0f), new Vector3(0.7f, 2.2f, 0.7f), Vis.GlowMagenta);
        var r = Vis.Cyl(t, new Vector3(0f, 2.5f, 0f), new Vector3(3.9f, 0.14f, 3.9f), Vis.GlowMagenta);
        ring = r.transform;
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f;
            Vis.Box(t, new Vector3(Mathf.Cos(a) * 2.5f, 0.7f, Mathf.Sin(a) * 2.5f), new Vector3(0.4f, 0.8f, 0.4f), Vis.GlowCyan);
        }
        Box(new Vector3(0f, 1.2f, 0f), new Vector3(5.8f, 2.4f, 5.8f));
    }

    public override bool Accept(Item it, Building from)
    {
        received++;
        Factory.AddPoints(Items.Points(it));
        return true;
    }

    public override void Tick(float dt) { if (ring != null) ring.Rotate(0f, 40f * dt, 0f); }
    public override bool Usable { get { return true; } }
    public override void Interact() { Hud.OpenSink(this); }
    public override string Status() { return "Points: " + Factory.Points; }
}
