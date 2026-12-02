using System.Collections.Generic;
using UnityEngine;

// Hand-made low-poly meshes (no art files needed) and a helper that merges many static meshes into a few draw calls.
public static class MeshKit
{
    static Mesh cube, cyl, cone;
    static readonly Dictionary<int, Mesh> planes = new Dictionary<int, Mesh>();

    public static Mesh Cube { get { if (cube == null) cube = BuildCube(); return cube; } }
    public static Mesh Cylinder { get { if (cyl == null) cyl = BuildCylinder(10); return cyl; } }
    // base at y = 0, apex at y = 1, radius 0.5
    public static Mesh Cone { get { if (cone == null) cone = BuildCone(8); return cone; } }

    class MB
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Vector3> n = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int> t = new List<int>();

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nrm)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), nrm) < 0f) { Vector3 tmp = b; b = d; d = tmp; }
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int k = 0; k < 4; k++) n.Add(nrm);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            Vector3 nrm = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(nrm, outward) < 0f) { Vector3 tmp = b; b = c; c = tmp; nrm = -nrm; }
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            n.Add(nrm); n.Add(nrm); n.Add(nrm);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(0.5f, 1f));
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        public Mesh Build()
        {
            var m = new Mesh();
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    static Mesh BuildCube()
    {
        var b = new MB();
        float h = 0.5f;
        b.Quad(new Vector3(-h, h, -h), new Vector3(-h, h, h), new Vector3(h, h, h), new Vector3(h, h, -h), Vector3.up);
        b.Quad(new Vector3(-h, -h, -h), new Vector3(h, -h, -h), new Vector3(h, -h, h), new Vector3(-h, -h, h), Vector3.down);
        b.Quad(new Vector3(h, -h, -h), new Vector3(h, h, -h), new Vector3(h, h, h), new Vector3(h, -h, h), Vector3.right);
        b.Quad(new Vector3(-h, -h, -h), new Vector3(-h, -h, h), new Vector3(-h, h, h), new Vector3(-h, h, -h), Vector3.left);
        b.Quad(new Vector3(-h, -h, h), new Vector3(h, -h, h), new Vector3(h, h, h), new Vector3(-h, h, h), Vector3.forward);
        b.Quad(new Vector3(-h, -h, -h), new Vector3(-h, h, -h), new Vector3(h, h, -h), new Vector3(h, -h, -h), Vector3.back);
        return b.Build();
    }

    // radius 0.5, height 1, centred on the origin
    static Mesh BuildCylinder(int seg)
    {
        var b = new MB();
        Vector3 top = new Vector3(0f, 0.5f, 0f), bot = new Vector3(0f, -0.5f, 0f);
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
            float am = (a0 + a1) * 0.5f;
            Vector3 p0b = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
            Vector3 p1b = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
            Vector3 p0t = p0b + Vector3.up;
            Vector3 p1t = p1b + Vector3.up;
            b.Quad(p0b, p1b, p1t, p0t, new Vector3(Mathf.Cos(am), 0f, Mathf.Sin(am)));
            b.Tri(top, p0t, p1t, Vector3.up);
            b.Tri(bot, p0b, p1b, Vector3.down);
        }
        return b.Build();
    }

    static Mesh BuildCone(int seg)
    {
        var b = new MB();
        Vector3 apex = new Vector3(0f, 1f, 0f), c0 = Vector3.zero;
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
            float am = (a0 + a1) * 0.5f;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);
            b.Tri(p0, p1, apex, new Vector3(Mathf.Cos(am), 0.3f, Mathf.Sin(am)));
            b.Tri(c0, p0, p1, Vector3.down);
        }
        return b.Build();
    }

    // flat rectangle facing up, centred, u across (0..1), v along (0..vTiles); used for the moving belt surface
    public static Mesh Plane(float w, float l, float vTiles)
    {
        int key = Mathf.RoundToInt(l * 100f) * 1000 + Mathf.RoundToInt(w * 10f);
        Mesh m;
        if (planes.TryGetValue(key, out m)) return m;
        m = new Mesh();
        m.vertices = new[]
        {
            new Vector3(-w / 2f, 0f, -l / 2f), new Vector3(w / 2f, 0f, -l / 2f),
            new Vector3(w / 2f, 0f, l / 2f), new Vector3(-w / 2f, 0f, l / 2f)
        };
        m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, vTiles), new Vector2(0f, vTiles) };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        m.RecalculateBounds();
        planes[key] = m;
        return m;
    }
}

// Collects many meshes that share one material and merges them into as few Meshes as the 16-bit index limit allows.
public class Batcher
{
    readonly List<CombineInstance> list = new List<CombineInstance>();
    readonly Material mat;
    readonly Transform parent;
    readonly string name;
    int verts, idx;

    public Batcher(string name, Material mat, Transform parent) { this.name = name; this.mat = mat; this.parent = parent; }

    public void Add(Mesh m, Matrix4x4 mtx)
    {
        if (verts + m.vertexCount > 60000) Flush();
        var ci = new CombineInstance();
        ci.mesh = m; ci.transform = mtx;
        list.Add(ci);
        verts += m.vertexCount;
    }

    public void Flush()
    {
        if (list.Count == 0) return;
        var go = new GameObject(name + idx++);
        go.transform.SetParent(parent, false);
        var mesh = new Mesh();
        mesh.CombineMeshes(list.ToArray(), true, true);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        list.Clear();
        verts = 0;
    }
}
