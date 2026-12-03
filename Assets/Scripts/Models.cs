using System.Collections.Generic;
using UnityEngine;

public enum Fit { Height, Footprint, Width, Length }

public static class Mdl
{
    public const string F = "conveyor-kit";
    public const string C = "city-industrial";

    const string Root = "Downloaded/";
    static readonly Dictionary<string, GameObject[]> cache = new Dictionary<string, GameObject[]>();
    static readonly Dictionary<Material, Material> mats = new Dictionary<Material, Material>();
    static readonly HashSet<string> used = new HashSet<string>();

    public static GameObject[] Pack(string pack)
    {
        GameObject[] m;
        if (cache.TryGetValue(pack, out m)) return m;
        try { m = Resources.LoadAll<GameObject>(Root + pack); }
        catch (System.Exception) { m = null; }
        if (m == null) m = new GameObject[0];
        System.Array.Sort(m, (a, b) => string.CompareOrdinal(a.name, b.name));
        cache[pack] = m;
        return m;
    }

    public static GameObject Find(string pack, params string[] keys)
    {
        var all = Pack(pack);
        for (int k = 0; k < keys.Length; k++)
        {
            string key = keys[k].ToLowerInvariant();
            GameObject best = null;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                string n = all[i].name.ToLowerInvariant();
                if (n == key) { best = all[i]; break; }
                if (!n.Contains(key)) continue;
                if (best == null || n.Length < best.name.Length) best = all[i];
            }
            if (best != null) return best;
        }
        return null;
    }

    public static bool Has(string pack, params string[] keys)
    {
        for (int i = 0; i < keys.Length; i++) if (Find(pack, keys[i]) == null) return false;
        return true;
    }

    static Material ToLit(Material src)
    {
        if (src == null) return GameMats.Lit(new Color(0.6f, 0.6f, 0.6f), 0.35f);
        Material dst;
        if (mats.TryGetValue(src, out dst) && dst != null) return dst;
        Color c = Color.white;
        Texture t = null;
        try
        {
            if (src.HasProperty("_BaseColor")) c = src.GetColor("_BaseColor");
            else if (src.HasProperty("_Color")) c = src.GetColor("_Color");
            if (src.HasProperty("_BaseMap")) t = src.GetTexture("_BaseMap");
            if (t == null && src.HasProperty("_MainTex")) t = src.GetTexture("_MainTex");
        }
        catch (System.Exception) { }
        c.a = 1f;
        dst = GameMats.Lit(c, 0.35f, 0f, t);
        mats[src] = dst;
        return dst;
    }

    static void Prepare(GameObject go)
    {
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
        foreach (var c in go.GetComponentsInChildren<Camera>(true)) Object.Destroy(c);
        foreach (var l in go.GetComponentsInChildren<Light>(true)) Object.Destroy(l);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var src = r.sharedMaterials;
            var dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++) dst[i] = ToLit(src[i]);
            r.sharedMaterials = dst;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = true;
        }
    }

    static Bounds BoundsOf(GameObject go)
    {
        bool has = false;
        var b = new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }

    public static Bounds Measure(Transform t) { return BoundsOf(t.gameObject); }

    public static Transform Spawn(string pack, string[] keys, Transform parent, Vector3 localPos, Fit fit, float size, float yaw)
    {
        var prefab = Find(pack, keys);
        if (prefab == null) return null;
        GameObject pivotGo = null;
        try
        {
            pivotGo = new GameObject("model_" + prefab.name);
            var inst = Object.Instantiate(prefab);
            inst.name = "Model";
            Prepare(inst);
            inst.transform.SetParent(pivotGo.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var b = BoundsOf(pivotGo);
            float dim;
            switch (fit)
            {
                case Fit.Height: dim = b.size.y; break;
                case Fit.Width: dim = b.size.x; break;
                case Fit.Length: dim = b.size.z; break;
                default: dim = Mathf.Max(b.size.x, b.size.z); break;
            }
            if (dim < 0.0001f) { Object.Destroy(pivotGo); return null; }
            float s = size / dim;
            inst.transform.localScale = inst.transform.localScale * s;
            b = BoundsOf(pivotGo);
            inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);

            pivotGo.transform.SetParent(parent, false);
            pivotGo.transform.localPosition = localPos;
            pivotGo.transform.localRotation = Quaternion.identity;
            used.Add(prefab.name + "  (" + pack + ")");
            return pivotGo.transform;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Model skipped: " + e.Message);
            if (pivotGo != null) Object.Destroy(pivotGo);
            return null;
        }
    }

    public static Transform Put(string pack, string key, Transform parent, Vector3 localPos, float yaw, Vector3 scale)
    {
        var prefab = Find(pack, key);
        if (prefab == null) return null;
        try
        {
            var inst = Object.Instantiate(prefab);
            inst.name = "kit_" + prefab.name;
            Prepare(inst);
            var t = inst.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.localScale = Vector3.Scale(t.localScale, scale);
            used.Add(prefab.name + "  (" + pack + ")");
            return t;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Model skipped: " + e.Message);
            return null;
        }
    }

    public static Transform FindChild(Transform root, string name)
    {
        if (root == null) return null;
        var all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
            if (all[i] != root && string.Equals(all[i].name, name, System.StringComparison.OrdinalIgnoreCase)) return all[i];
        return null;
    }

    public static Transform Hinge(Transform root, Transform parent, params string[] names)
    {
        var found = new List<Transform>();
        for (int i = 0; i < names.Length; i++)
        {
            var c = FindChild(root, names[i]);
            if (c != null) found.Add(c);
        }
        if (found.Count == 0) return null;
        bool has = false;
        var b = new Bounds();
        for (int i = 0; i < found.Count; i++)
        {
            var rs = found[i].GetComponentsInChildren<Renderer>();
            for (int k = 0; k < rs.Length; k++)
            {
                if (!has) { b = rs[k].bounds; has = true; }
                else b.Encapsulate(rs[k].bounds);
            }
        }
        if (!has) return null;
        var go = new GameObject("hinge");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
        for (int i = 0; i < found.Count; i++) found[i].SetParent(go.transform, true);
        return go.transform;
    }

    public static void Tint(Transform t, Material m)
    {
        if (t == null || m == null) return;
        foreach (var r in t.GetComponentsInChildren<Renderer>(true))
        {
            var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < arr.Length; i++) arr[i] = m;
            r.sharedMaterials = arr;
        }
    }

    public static bool Swap(GameObject[] hide, string pack, string[] keys, Transform parent, Vector3 localPos, Fit fit, float size, float yaw = 0f)
    {
        var t = Spawn(pack, keys, parent, localPos, fit, size, yaw);
        if (t == null) return false;
        if (hide != null)
            for (int i = 0; i < hide.Length; i++) if (hide[i] != null) hide[i].SetActive(false);
        return true;
    }

    public static string[] K(params string[] keys) { return keys; }

    public static string Describe(string[] packs)
    {
        string s = "";
        for (int p = 0; p < packs.Length; p++)
        {
            var all = Pack(packs[p]);
            s += "<b>" + packs[p] + "</b>  (" + all.Length + " models)\n";
            if (all.Length == 0) { s += "<color=#ff8080>not downloaded</color>\n\n"; continue; }
            string line = "";
            for (int i = 0; i < all.Length; i++) line += all[i].name + (i < all.Length - 1 ? ",  " : "");
            s += "<size=24><color=#b8c0d0>" + line + "</color></size>\n\n";
        }
        s += "<b>In use</b>\n";
        if (used.Count == 0) s += "<color=#8a8f9b>none yet</color>";
        else foreach (var u in used) s += "<size=24>" + u + "</size>\n";
        return s;
    }
}
