using System.Collections.Generic;
using UnityEngine;

public static class G
{
    public const int N = 128;          // cells per side
    public const float CELL = 2f;      // metres per cell
    public const float SIZE = N * CELL;

    // direction index: 0 = +Z, 1 = +X, 2 = -Z, 3 = -X (turning clockwise seen from above)
    public static readonly int[] DX = { 0, 1, 0, -1 };
    public static readonly int[] DZ = { 1, 0, -1, 0 };
    // "right hand" of each direction
    public static readonly int[] RX = { 1, 0, -1, 0 };
    public static readonly int[] RZ = { 0, -1, 0, 1 };

    public static Vector3 CellCenter(int x, int z) { return new Vector3((x + 0.5f) * CELL, 0f, (z + 0.5f) * CELL); }
    public static bool In(int x, int z) { return x >= 0 && z >= 0 && x < N && z < N; }
    public static Vector2Int CellOf(Vector3 p) { return new Vector2Int(Mathf.FloorToInt(p.x / CELL), Mathf.FloorToInt(p.z / CELL)); }
    public static int DirOf(int dx, int dz)
    {
        if (dz > 0) return 0;
        if (dx > 0) return 1;
        if (dz < 0) return 2;
        return 3;
    }
}

public class ResourceNode : MonoBehaviour
{
    public Item item;
    public float mult = 1f;
    public int cx, cz;

    public string PurityName { get { return mult < 0.9f ? "impure" : (mult > 1.5f ? "pure" : "normal"); } }
}

// Generates the map from a seed: terrain heights, ground colours, resource nodes, trees and rocks.
// The middle of the map is a perfectly flat plateau (that's where you build); mountains rise around it.
public static class World
{
    const int VN = 257;   // height samples per side, 1 m apart
    static float ox, oz;

    public static int Seed;
    public static float[,] H;
    public static bool[,] Buildable;
    public static ResourceNode[,] Nodes;
    public static readonly List<ResourceNode> NodeList = new List<ResourceNode>();

    static Material[] rockMat = new Material[Items.Count];
    static Material[] glowMat = new Material[Items.Count];

    static float Fbm(float x, float z)
    {
        float a = Mathf.PerlinNoise(ox + x * 0.020f, oz + z * 0.020f) * 0.6f;
        float b = Mathf.PerlinNoise(ox + 311f + x * 0.050f, oz + 311f + z * 0.050f) * 0.3f;
        float c = Mathf.PerlinNoise(ox + 733f + x * 0.110f, oz + 733f + z * 0.110f) * 0.1f;
        return a + b + c;
    }

    public static float Height(float x, float z)
    {
        float dx = x - 128f, dz = z - 128f;
        float d = Mathf.Sqrt(dx * dx + dz * dz);
        float r0 = 66f + 16f * (Mathf.PerlinNoise(ox + 57f + x * 0.018f, oz + 57f + z * 0.018f) * 2f - 1f);   // 50..82 m
        float t = Mathf.Clamp01((d - r0) / 46f);
        t = t * t * (3f - 2f * t);
        float h = t * (6f + Fbm(x, z) * 34f);
        float e = Mathf.Min(Mathf.Min(x, z), Mathf.Min(256f - x, 256f - z));
        float we = Mathf.Clamp01((26f - e) / 26f);
        h += we * we * 30f;
        return h;
    }

    public static void Generate(int seed, Transform root)
    {
        Seed = seed;
        var rng = new System.Random(seed);
        ox = rng.Next(0, 5000);
        oz = rng.Next(0, 5000);

        H = new float[VN, VN];
        for (int i = 0; i < VN; i++)
            for (int j = 0; j < VN; j++)
                H[i, j] = Height(i, j);

        Buildable = new bool[G.N, G.N];
        Nodes = new ResourceNode[G.N, G.N];
        NodeList.Clear();
        for (int cx = 0; cx < G.N; cx++)
            for (int cz = 0; cz < G.N; cz++)
            {
                int x = cx * 2, z = cz * 2;
                Buildable[cx, cz] = H[x, z] < 0.01f && H[x + 2, z] < 0.01f && H[x, z + 2] < 0.01f && H[x + 2, z + 2] < 0.01f;
            }

        var tex = MakeGroundTexture();
        var groundMat = GameMats.Lit(Color.white, 0.04f, 0f, tex);
        BuildTerrainMeshes(root, groundMat);
        PlaceNodes(root, rng);
        PlaceDecor(root, rng);
    }

    // ------------------------------------------------------------------ ground colours (one 512x512 texture for the whole map)
    static Texture2D MakeGroundTexture()
    {
        const int T = 512;
        var px = new Color32[T * T];
        for (int py = 0; py < T; py++)
            for (int pxl = 0; pxl < T; pxl++)
            {
                float wx = pxl * 0.5f, wz = py * 0.5f;
                int ix = Mathf.Clamp((int)wx, 1, VN - 2), iz = Mathf.Clamp((int)wz, 1, VN - 2);
                float h = H[ix, iz];
                float gx = (H[ix + 1, iz] - H[ix - 1, iz]) * 0.5f, gz = (H[ix, iz + 1] - H[ix, iz - 1]) * 0.5f;
                float slope = Mathf.Sqrt(gx * gx + gz * gz);

                float n1 = Mathf.PerlinNoise(ox + wx * 0.09f, oz + wz * 0.09f);
                float n2 = Mathf.PerlinNoise(ox + 99f + wx * 0.6f, oz + 99f + wz * 0.6f);
                Color grass = Color.Lerp(new Color(0.27f, 0.44f, 0.18f), new Color(0.46f, 0.60f, 0.26f), n1 * 0.7f + n2 * 0.3f);
                Color rock = Color.Lerp(new Color(0.34f, 0.32f, 0.31f), new Color(0.52f, 0.49f, 0.45f), n2);
                float rt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.8f, slope));
                float hi = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14f, 24f, h));
                Color c = Color.Lerp(grass, rock, Mathf.Max(rt, hi * 0.8f));
                float snow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(26f, 34f, h + n2 * 4f));
                c = Color.Lerp(c, new Color(0.92f, 0.94f, 0.97f), snow * (1f - rt * 0.6f));
                // the buildable plateau is a little drier so it reads as "your land"
                if (h < 0.01f) c = Color.Lerp(c, new Color(0.50f, 0.52f, 0.30f), 0.25f);
                px[py * T + pxl] = (Color32)c;
            }
        var tex = new Texture2D(T, T, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels32(px);
        tex.Apply(true);
        return tex;
    }

    // ------------------------------------------------------------------ terrain meshes: 4 x 4 chunks of 64 x 64 m
    static void BuildTerrainMeshes(Transform root, Material mat)
    {
        const int CH = 64, PER = 4;
        var holder = new GameObject("Terrain");
        holder.transform.SetParent(root, false);
        for (int cj = 0; cj < PER; cj++)
            for (int ci = 0; ci < PER; ci++)
            {
                int n = CH + 1;
                var verts = new Vector3[n * n];
                var norms = new Vector3[n * n];
                var uvs = new Vector2[n * n];
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        int x = ci * CH + i, z = cj * CH + j;
                        int k = j * n + i;
                        verts[k] = new Vector3(x, H[x, z], z);
                        float hl = H[Mathf.Max(x - 1, 0), z], hr = H[Mathf.Min(x + 1, VN - 1), z];
                        float hd = H[x, Mathf.Max(z - 1, 0)], hu = H[x, Mathf.Min(z + 1, VN - 1)];
                        norms[k] = new Vector3(hl - hr, 2f, hd - hu).normalized;
                        uvs[k] = new Vector2(x / 256f, z / 256f);
                    }
                var tris = new int[CH * CH * 6];
                int ti = 0;
                for (int j = 0; j < CH; j++)
                    for (int i = 0; i < CH; i++)
                    {
                        int i0 = j * n + i;
                        tris[ti++] = i0; tris[ti++] = i0 + n; tris[ti++] = i0 + 1;
                        tris[ti++] = i0 + 1; tris[ti++] = i0 + n; tris[ti++] = i0 + n + 1;
                    }
                var mesh = new Mesh();
                mesh.vertices = verts; mesh.normals = norms; mesh.uv = uvs; mesh.triangles = tris;
                mesh.RecalculateBounds();

                var go = new GameObject("Chunk_" + ci + "_" + cj);
                go.transform.SetParent(holder.transform, false);
                go.layer = 8;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
    }

    // ------------------------------------------------------------------ resource nodes
    static void PlaceNodes(Transform root, System.Random rng)
    {
        // item, min distance from the spawn (cells), max distance
        object[][] specs =
        {
            new object[] { Item.IronOre, 7, 12 }, new object[] { Item.IronOre, 12, 20 }, new object[] { Item.IronOre, 16, 24 },
            new object[] { Item.CopperOre, 10, 16 }, new object[] { Item.CopperOre, 15, 24 },
            new object[] { Item.Coal, 12, 20 }, new object[] { Item.Coal, 17, 24 },
            new object[] { Item.Limestone, 9, 15 }, new object[] { Item.Limestone, 14, 24 },
            new object[] { Item.IronOre, 18, 25 }, new object[] { Item.CopperOre, 18, 25 },
            new object[] { Item.Limestone, 18, 25 }, new object[] { Item.Coal, 20, 25 },
        };
        var holder = new GameObject("Nodes");
        holder.transform.SetParent(root, false);
        int mid = G.N / 2;

        foreach (var s in specs)
        {
            Item item = (Item)s[0];
            float rMin = (int)s[1], rMax = (int)s[2];
            for (int tries = 0; tries < 300; tries++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = rMin + (float)rng.NextDouble() * (rMax - rMin);
                int cx = mid + Mathf.RoundToInt(Mathf.Cos(ang) * dist);
                int cz = mid + Mathf.RoundToInt(Mathf.Sin(ang) * dist);
                if (!G.In(cx, cz) || !Buildable[cx, cz]) continue;
                bool edgeOk = true;
                for (int dx = -1; dx <= 1 && edgeOk; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                        if (!G.In(cx + dx, cz + dz) || !Buildable[cx + dx, cz + dz]) { edgeOk = false; break; }
                if (!edgeOk) continue;
                bool far = true;
                for (int i = 0; i < NodeList.Count; i++)
                {
                    int ddx = NodeList[i].cx - cx, ddz = NodeList[i].cz - cz;
                    if (ddx * ddx + ddz * ddz < 49) { far = false; break; }
                }
                if (!far) continue;
                double p = rng.NextDouble();
                float mult = p < 0.25 ? 0.5f : (p < 0.75 ? 1f : 2f);
                MakeNode(holder.transform, item, cx, cz, mult, rng);
                break;
            }
        }
    }

    static void MakeNode(Transform parent, Item item, int cx, int cz, float mult, System.Random rng)
    {
        int idx = (int)item;
        if (rockMat[idx] == null)
        {
            Color c = Items.Col(item);
            Color dark = item == Item.Limestone ? new Color(0.62f, 0.60f, 0.55f) : new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f);
            rockMat[idx] = GameMats.Lit(dark, 0.25f, 0.05f);
            Color g = item == Item.Coal ? new Color(0.35f, 0.35f, 0.45f) : c;
            glowMat[idx] = GameMats.Emissive(new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f), g, 0.9f);
        }
        var go = new GameObject(Items.Name(item) + " node");
        go.transform.SetParent(parent, false);
        go.transform.position = G.CellCenter(cx, cz);
        go.layer = 10;
        var node = go.AddComponent<ResourceNode>();
        node.item = item; node.mult = mult; node.cx = cx; node.cz = cz;
        var bc = go.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.7f, 0f);
        bc.size = new Vector3(2.2f, 1.4f, 2.2f);

        for (int k = 0; k < 6; k++)
        {
            float a = (float)rng.NextDouble() * 6.28f, r = (float)rng.NextDouble() * 0.7f;
            float s = 0.6f + (float)rng.NextDouble() * 0.6f;
            var rk = Vis.Box(go.transform, new Vector3(Mathf.Cos(a) * r, 0.35f * s, Mathf.Sin(a) * r), new Vector3(s * 1.1f, s * 0.9f, s * 1.0f), rockMat[idx]);
            rk.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 25f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 25f);
        }
        int chunks = mult < 0.9f ? 2 : (mult > 1.5f ? 5 : 3);
        for (int k = 0; k < chunks; k++)
        {
            float a = (float)rng.NextDouble() * 6.28f, r = 0.15f + (float)rng.NextDouble() * 0.55f;
            float s = 0.25f + (float)rng.NextDouble() * 0.2f;
            var ch = Vis.Box(go.transform, new Vector3(Mathf.Cos(a) * r, 0.7f + (float)rng.NextDouble() * 0.35f, Mathf.Sin(a) * r), new Vector3(s, s * 1.6f, s), glowMat[idx]);
            ch.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 40f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 40f);
        }
        Nodes[cx, cz] = node;
        NodeList.Add(node);
    }

    public static ResourceNode FirstNode(Item item)
    {
        for (int i = 0; i < NodeList.Count; i++) if (NodeList[i].item == item) return NodeList[i];
        return null;
    }

    // ------------------------------------------------------------------ trees and rocks (merged into a handful of meshes)
    static void PlaceDecor(Transform root, System.Random rng)
    {
        var holder = new GameObject("Decor");
        holder.transform.SetParent(root, false);
        var trunk = new Batcher("Trunks", GameMats.Lit(new Color(0.34f, 0.23f, 0.15f), 0.1f), holder.transform);
        var leafA = new Batcher("LeavesA", GameMats.Lit(new Color(0.16f, 0.36f, 0.17f), 0.1f), holder.transform);
        var leafB = new Batcher("LeavesB", GameMats.Lit(new Color(0.22f, 0.44f, 0.22f), 0.1f), holder.transform);
        var rocks = new Batcher("Rocks", GameMats.Lit(new Color(0.45f, 0.43f, 0.41f), 0.15f), holder.transform);

        int trees = 0, rockCount = 0;
        for (int tries = 0; tries < 6000 && (trees < 900 || rockCount < 450); tries++)
        {
            float x = 6f + (float)rng.NextDouble() * 244f, z = 6f + (float)rng.NextDouble() * 244f;
            float h = H[(int)x, (int)z];
            if (h < 0.7f) continue;
            float s = 0.8f + (float)rng.NextDouble() * 0.8f;
            float yaw = (float)rng.NextDouble() * 360f;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            if (trees < 900 && h < 17f && rng.NextDouble() < 0.7)
            {
                trees++;
                var b = (rng.NextDouble() < 0.5) ? leafA : leafB;
                trunk.Add(MeshKit.Cube, Matrix4x4.TRS(new Vector3(x, h + 0.8f * s, z), q, new Vector3(0.35f * s, 1.6f * s, 0.35f * s)));
                b.Add(MeshKit.Cone, Matrix4x4.TRS(new Vector3(x, h + 1.0f * s, z), q, new Vector3(2.6f * s, 2.6f * s, 2.6f * s)));
                b.Add(MeshKit.Cone, Matrix4x4.TRS(new Vector3(x, h + 2.4f * s, z), q, new Vector3(1.9f * s, 2.2f * s, 1.9f * s)));
            }
            else if (rockCount < 450)
            {
                rockCount++;
                float rs = 0.5f + (float)rng.NextDouble() * 1.8f;
                Quaternion rq = Quaternion.Euler((float)rng.NextDouble() * 20f, yaw, (float)rng.NextDouble() * 20f);
                rocks.Add(MeshKit.Cube, Matrix4x4.TRS(new Vector3(x, h + 0.25f * rs, z), rq, new Vector3(1.4f * rs, 0.9f * rs, 1.1f * rs)));
            }
        }
        trunk.Flush(); leafA.Flush(); leafB.Flush(); rocks.Flush();
    }
}
