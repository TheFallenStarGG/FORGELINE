using System.Collections.Generic;
using UnityEngine;

public class Spin : MonoBehaviour
{
    public Building src;
    public Vector3 axis = Vector3.up;
    public float dps = 90f;
    public bool always;
    float cur;

    void Update()
    {
        cur = Mathf.MoveTowards(cur, KitVis.Rate(src, always), Time.deltaTime * 1.5f);
        if (cur > 0.001f) transform.Rotate(axis, dps * cur * Time.deltaTime, Space.Self);
    }
}

public class Bob : MonoBehaviour
{
    public Building src;
    public float speed = 2f, phase;
    public bool always;
    Transform[] parts = new Transform[0];
    Vector3[] bases, offs;
    float cur, t;

    public void Init(Transform root)
    {
        float unit = Mdl.Measure(root).size.y;
        var l = new List<Transform>();
        var a = Mdl.FindChild(root, "top");
        var b = Mdl.FindChild(root, "arm");
        if (a != null) l.Add(a);
        if (b != null) l.Add(b);
        parts = l.ToArray();
        bases = new Vector3[parts.Length];
        offs = new Vector3[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            bases[i] = parts[i].localPosition;
            offs[i] = parts[i].parent.InverseTransformVector(root.up * 0.3f * unit);
        }
    }

    void Update()
    {
        if (parts.Length == 0) return;
        cur = Mathf.MoveTowards(cur, KitVis.Rate(src, always), Time.deltaTime * 1.5f);
        if (cur < 0.001f) return;
        t += Time.deltaTime * speed * cur;
        float k = 0.5f + 0.5f * Mathf.Sin(t + phase);
        for (int i = 0; i < parts.Length; i++) parts[i].localPosition = bases[i] + offs[i] * k;
    }
}

public class ArmRig : MonoBehaviour
{
    public Building src;
    public float phase;
    public bool always;
    Transform yawH, elbow, clawA, clawB;
    Vector3 baseA, baseB, off;
    float cur, t;

    public void Init(Transform root)
    {
        float unit = Mdl.Measure(root).size.y / 3.1f;
        yawH = Mdl.Hinge(root, root, "element-a", "element-b", "element-c", "element-d", "element-e", "element-f", "claw-a", "claw-b");
        if (yawH == null) return;
        elbow = Mdl.Hinge(root, yawH, "element-c", "element-d", "element-e", "element-f", "claw-a", "claw-b");
        clawA = Mdl.FindChild(root, "claw-a");
        clawB = Mdl.FindChild(root, "claw-b");
        if (clawA != null && clawB != null)
        {
            baseA = clawA.localPosition;
            baseB = clawB.localPosition;
            off = clawA.parent.InverseTransformVector(root.right * 0.1f * unit);
        }
    }

    void Update()
    {
        if (yawH == null) return;
        cur = Mathf.MoveTowards(cur, KitVis.Rate(src, always), Time.deltaTime * 1.5f);
        if (cur < 0.001f) return;
        t += Time.deltaTime * cur;
        yawH.localRotation = Quaternion.AngleAxis(Mathf.Sin(t * 1.1f + phase) * 40f, Vector3.up);
        if (elbow != null) elbow.localRotation = Quaternion.AngleAxis(Mathf.Sin(t * 1.9f + phase) * 18f, Vector3.right);
        if (clawA != null && clawB != null)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(t * 3.3f + phase);
            clawA.localPosition = baseA + off * k;
            clawB.localPosition = baseB - off * k;
        }
    }
}

public static class KitVis
{
    static int beltState = -1, machState = -1;

    public static bool BeltOk
    {
        get
        {
            if (beltState < 0) beltState = Mdl.Has(Mdl.F, "conveyor-sides", "conveyor-corner", "conveyor-sides-cross") ? 1 : 0;
            return beltState == 1;
        }
    }

    public static bool MachOk
    {
        get
        {
            if (machState < 0)
                machState = Mdl.Has(Mdl.F, "machine", "machine-window", "machine-fortified", "robot-arm-a", "robot-arm-b",
                    "cog-a", "cog-b", "cog-c", "cog-e", "piston-square", "piston-thin-square", "piston-thin-round",
                    "hopper-round", "hopper-high-square", "hopper-high-round", "conveyor-sides", "arrow-basic") ? 1 : 0;
            return machState == 1;
        }
    }

    public static float Rate(Building b, bool always)
    {
        if (always) return 1f;
        if (b == null || !b.HumOn) return 0f;
        return Mathf.Max(0.3f, b.PowerFactor());
    }

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Vector3 S(float s) { return new Vector3(s, s, s); }

    static Transform P(Transform t, string key, float x, float y, float z, float yaw, float s)
    {
        return Mdl.Put(Mdl.F, key, t, V(x, y, z), yaw, S(s));
    }

    static Renderer Lamp(Transform t, float x, float y, float z)
    {
        return Vis.Box(t, V(x, y, z), V(0.25f, 0.2f, 0.25f), Vis.GlowAmber).GetComponent<Renderer>();
    }

    static Transform Cog(Building b, Transform t, string key, float x, float y, float z, float s, bool vertical, float dps, bool spin = true)
    {
        var c = P(t, key, x, y, z, 0f, s);
        if (c == null) return null;
        if (vertical) c.localRotation = Quaternion.Euler(0f, 0f, 90f);
        if (spin)
        {
            var sp = c.gameObject.AddComponent<Spin>();
            sp.src = b;
            sp.dps = dps;
            sp.always = b == null;
        }
        return c;
    }

    static void Piston(Building b, Transform t, string key, float x, float y, float z, float s, float speed, float phase)
    {
        var p = P(t, key, x, y, z, 0f, s);
        if (p == null) return;
        var bob = p.gameObject.AddComponent<Bob>();
        bob.src = b;
        bob.speed = speed;
        bob.phase = phase;
        bob.always = b == null;
        bob.Init(p);
    }

    static void Arm(Building b, Transform t, string key, float x, float y, float z, float s, float phase)
    {
        var a = P(t, key, x, y, z, 0f, s);
        if (a == null) return;
        var rig = a.gameObject.AddComponent<ArmRig>();
        rig.src = b;
        rig.phase = phase;
        rig.always = b == null;
        rig.Init(a);
    }

    static void Stub(Transform t, float x, float z, float len)
    {
        Mdl.Put(Mdl.F, "conveyor-sides", t, V(x, 0f, z), -90f, V(len, 1f, 2f));
    }

    static void Chimney(Transform t, float x, float y, float z, float h)
    {
        Mdl.Spawn(Mdl.C, Mdl.K("chimney-large", "chimney-medium", "chimney-basic", "chimney"), t, V(x, y, z), Fit.Height, h, 0f);
    }

    public static bool BeltPiece(Transform t, bool curved, bool left)
    {
        if (!BeltOk) return false;
        if (!curved) Mdl.Put(Mdl.F, "conveyor-sides", t, V(0f, 0f, 0f), -90f, V(2f, 1f, 2f));
        else Mdl.Put(Mdl.F, "conveyor-corner", t, V(0f, 0f, 0f), 0f, V(left ? 2f : -2f, 1f, 2f));
        return true;
    }

    public static Renderer MachineVis(Machine m, MachineKind kind)
    {
        if (!MachOk) return null;
        var t = m.transform;
        Renderer lamp;
        bool big = kind == MachineKind.Assembler;
        Vis.Box(t, V(0f, 0.12f, 0f), big ? V(5.9f, 0.24f, 3.9f) : V(1.9f, 0.24f, 3.9f), Vis.Dark);

        switch (kind)
        {
            case MachineKind.Smelter:
                P(t, "machine-window", 0f, 0.24f, 0.05f, 0f, 1.45f);
                P(t, "hopper-round", 0f, 2.12f, -0.55f, 0f, 1.25f);
                Chimney(t, 0.5f, 2.1f, 0.6f, 2.0f);
                Vis.Box(t, V(0f, 0.9f, 1.17f), V(1.0f, 0.55f, 0.08f), Vis.GlowOrange);
                Cog(m, t, "cog-a", 0.93f, 1.45f, 0.25f, 0.85f, true, 70f);
                Cog(m, t, "cog-c", 0.93f, 0.75f, -0.35f, 0.6f, true, -100f);
                Cog(m, t, "cog-a", -0.93f, 1.45f, 0.25f, 0.85f, true, -70f);
                Cog(m, t, "cog-c", -0.93f, 0.75f, -0.35f, 0.6f, true, 100f);
                Stub(t, 0f, 1.55f, 0.9f);
                Stub(t, 0f, -1.55f, 0.9f);
                lamp = Lamp(t, 0.6f, 2.2f, 0.85f);
                break;
            case MachineKind.Constructor:
                P(t, "machine", 0f, 0.24f, 0.05f, 0f, 1.47f);
                Arm(m, t, "robot-arm-b", 0f, 2.15f, -0.1f, 0.7f, 0f);
                P(t, "screen-wide", -0.45f, 2.15f, 0.8f, 0f, 0.75f);
                Piston(m, t, "piston-thin-square", 0.6f, 2.15f, -0.85f, 0.9f, 3f, 0f);
                Piston(m, t, "piston-thin-square", -0.6f, 2.15f, -0.85f, 0.9f, 3f, 3.14f);
                Cog(m, t, "cog-c", 0.93f, 1.3f, 0.3f, 0.8f, true, 80f);
                Cog(m, t, "cog-c", -0.93f, 1.3f, 0.3f, 0.8f, true, -80f);
                Vis.Box(t, V(0f, 1.0f, 1.2f), V(0.9f, 0.45f, 0.08f), Vis.GlowCyan);
                Stub(t, 0f, 1.55f, 0.9f);
                Stub(t, 0f, -1.55f, 0.9f);
                lamp = Lamp(t, 0.6f, 2.2f, 0.85f);
                break;
            case MachineKind.Foundry:
                P(t, "machine-fortified", 0f, 0.24f, 0.05f, 0f, 1.5f);
                P(t, "hopper-high-square", 0f, 2.27f, -0.65f, 0f, 1.0f);
                Chimney(t, -0.55f, 2.25f, 0.4f, 2.6f);
                Chimney(t, 0.55f, 2.25f, 0.4f, 2.6f);
                Vis.Box(t, V(0f, 0.95f, 1.3f), V(1.1f, 0.5f, 0.08f), Vis.GlowOrange);
                Cog(m, t, "cog-e", 0.95f, 1.35f, 0.2f, 0.9f, true, 60f);
                Cog(m, t, "cog-b", 0.95f, 0.65f, -0.5f, 0.55f, true, -110f);
                Cog(m, t, "cog-e", -0.95f, 1.35f, 0.2f, 0.9f, true, -60f);
                Cog(m, t, "cog-b", -0.95f, 0.65f, -0.5f, 0.55f, true, 110f);
                Stub(t, 0f, 1.55f, 0.9f);
                Stub(t, 0f, -1.55f, 0.9f);
                lamp = Lamp(t, 0.7f, 2.35f, 0.95f);
                break;
            default:
                P(t, "machine-window", -1.2f, 0.24f, -0.3f, 90f, 1.5f);
                P(t, "machine-window", 1.2f, 0.24f, -0.3f, 90f, 1.5f);
                Arm(m, t, "robot-arm-a", -1.2f, 2.19f, -0.3f, 0.7f, 0f);
                Arm(m, t, "robot-arm-a", 1.2f, 2.19f, -0.3f, 0.7f, 3.14f);
                P(t, "hopper-high-square", 0f, 2.19f, -0.3f, 0f, 0.9f);
                P(t, "screen-wide", -1.2f, 2.19f, 0.35f, 0f, 0.8f);
                P(t, "screen-wide", 1.2f, 2.19f, 0.35f, 0f, 0.8f);
                Vis.Box(t, V(-1.2f, 0.9f, 0.65f), V(1.4f, 0.5f, 0.08f), Vis.GlowCyan);
                Vis.Box(t, V(1.2f, 0.9f, 0.65f), V(1.4f, 0.5f, 0.08f), Vis.GlowCyan);
                Cog(m, t, "cog-a", 2.45f, 1.4f, -0.3f, 1.0f, true, 60f);
                Cog(m, t, "cog-c", 2.45f, 0.6f, -0.3f, 0.6f, true, -100f);
                Cog(m, t, "cog-a", -2.45f, 1.4f, -0.3f, 1.0f, true, -60f);
                Cog(m, t, "cog-c", -2.45f, 0.6f, -0.3f, 0.6f, true, 100f);
                Piston(m, t, "piston-square", 2.2f, 0.24f, 1.2f, 1.0f, 2.5f, 0f);
                Piston(m, t, "piston-square", -2.2f, 0.24f, 1.2f, 1.0f, 2.5f, 3.14f);
                Stub(t, 0f, 1.55f, 0.9f);
                Stub(t, -1.2f, -1.65f, 0.7f);
                Stub(t, 1.2f, -1.65f, 0.7f);
                lamp = Lamp(t, 0f, 2.25f, 0.45f);
                break;
        }
        return lamp;
    }

    public static bool MinerVis(Miner m, bool mk2)
    {
        if (!MachOk) return false;
        var t = m.transform;
        Vis.Box(t, V(0f, 0.1f, 0f), V(2.0f, 0.2f, 2.0f), Vis.Dark);
        P(t, "structure-yellow-tall", 0.82f, 0.2f, 0f, 0f, 1.1f);
        P(t, "structure-yellow-tall", -0.82f, 0.2f, 0f, 0f, 1.1f);
        P(t, "machine", 0f, 2.4f, 0f, 90f, 0.95f);
        if (mk2)
        {
            Piston(m, t, "piston-thin-round", 0.3f, 0.2f, 0f, 1.9f, 5f, 0f);
            Piston(m, t, "piston-thin-round", -0.3f, 0.2f, 0f, 1.9f, 5f, 3.14f);
            Cog(m, t, "cog-e", 0f, 3.8f, 0f, 1.2f, false, 180f);
        }
        else
        {
            Piston(m, t, "piston-thin-round", 0f, 0.2f, 0f, 1.9f, 4f, 0f);
            Cog(m, t, "cog-b", 0f, 3.8f, 0f, 1.0f, false, 140f);
        }
        var arrow = P(t, "arrow-basic", 0f, 0.21f, 0.8f, 90f, 0.7f);
        Mdl.Tint(arrow, Vis.GlowAmber);
        Vis.Box(t, V(0.45f, 2.9f, 0.8f), V(0.14f, 0.14f, 0.14f), mk2 ? Vis.GlowAmber : Vis.GlowGreen);
        return true;
    }

    public static bool RouterVis(Router r, bool splitter)
    {
        if (!BeltOk || !MachOk) return false;
        var t = r.transform;
        Mdl.Put(Mdl.F, "conveyor-sides-cross", t, V(0f, 0f, 0f), 0f, V(2f, 1f, 2f));
        Material g = splitter ? Vis.GlowCyan : Vis.GlowMagenta;
        float y = 0.42f;
        if (splitter)
        {
            Mdl.Tint(P(t, "arrow-basic", 0f, y, 0.55f, 90f, 0.8f), g);
            Mdl.Tint(P(t, "arrow-basic", -0.55f, y, 0f, 0f, 0.8f), g);
            Mdl.Tint(P(t, "arrow-basic", 0.55f, y, 0f, 180f, 0.8f), g);
        }
        else
        {
            Mdl.Tint(P(t, "arrow-basic", 0f, y, -0.55f, 90f, 0.8f), g);
            Mdl.Tint(P(t, "arrow-basic", -0.55f, y, 0f, 180f, 0.8f), g);
            Mdl.Tint(P(t, "arrow-basic", 0.55f, y, 0f, 0f, 0.8f), g);
            Mdl.Tint(P(t, "arrow-basic", 0f, y, 0.55f, 90f, 0.8f), Vis.GlowCyan);
        }
        Vis.Box(t, V(0f, 0.43f, 0f), V(0.25f, 0.06f, 0.25f), g);
        return true;
    }

    public static bool StorageVis(Transform t)
    {
        if (!Mdl.Has(Mdl.F, "box-large", "arrow-basic", "warning-orange")) return false;
        P(t, "box-large", 0f, 0f, 0f, 0f, 1.5f);
        P(t, "box-large", 0f, 0.83f, 0f, 90f, 1.5f);
        P(t, "warning-orange", 0.85f, 0f, 0.85f, 0f, 0.6f);
        Mdl.Tint(P(t, "arrow-basic", 0f, 1.67f, 0.2f, 90f, 0.7f), Vis.GlowAmber);
        return true;
    }

    public static Transform SinkVis(Building b)
    {
        if (!MachOk) return null;
        var t = b.transform;
        Vis.Box(t, V(0f, 0.15f, 0f), V(5.8f, 0.3f, 5.8f), Vis.Dark);
        Vis.Box(t, V(0f, 0.35f, 0f), V(5.0f, 0.1f, 5.0f), Vis.Purple);
        P(t, "hopper-high-round", 0f, 0.3f, 0f, 0f, 2.6f);
        Vis.Cyl(t, V(0f, 1.3f, 0f), V(0.7f, 2.2f, 0.7f), Vis.GlowMagenta);
        var ring = Vis.Cyl(t, V(0f, 2.5f, 0f), V(3.9f, 0.14f, 3.9f), Vis.GlowMagenta);
        Cog(null, t, "cog-a", 2.2f, 0.5f, 2.2f, 1.6f, false, 40f);
        Cog(null, t, "cog-b", -2.2f, 0.5f, 2.2f, 1.6f, false, -40f);
        Cog(null, t, "cog-a", -2.2f, 0.5f, -2.2f, 1.6f, false, 40f);
        Cog(null, t, "cog-b", 2.2f, 0.5f, -2.2f, 1.6f, false, -40f);
        Piston(null, t, "piston-thin-square", 2.6f, 0.3f, 0f, 1.5f, 2f, 0f);
        Piston(null, t, "piston-thin-square", -2.6f, 0.3f, 0f, 1.5f, 2f, 1.57f);
        Piston(null, t, "piston-thin-square", 0f, 0.3f, 2.6f, 1.5f, 2f, 3.14f);
        Piston(null, t, "piston-thin-square", 0f, 0.3f, -2.6f, 1.5f, 2f, 4.71f);
        return ring.transform;
    }

    public static bool GeneratorVis(Building b, out Transform fan)
    {
        fan = null;
        if (!MachOk) return false;
        var t = b.transform;
        Vis.Box(t, V(0f, 0.12f, 0f), V(5.9f, 0.24f, 3.9f), Vis.Dark);
        P(t, "machine-fortified", -1.2f, 0.24f, -0.2f, 90f, 1.5f);
        P(t, "machine-fortified", 1.2f, 0.24f, -0.2f, 90f, 1.5f);
        Chimney(t, -1.8f, 2.27f, -0.7f, 3.0f);
        Chimney(t, 1.8f, 2.27f, -0.7f, 3.0f);
        P(t, "hopper-high-square", 0f, 2.27f, -0.2f, 0f, 1.0f);
        fan = Cog(b, t, "cog-e", -1.0f, 2.43f, 0.35f, 1.2f, false, 0f, false);
        Cog(b, t, "cog-e", 1.0f, 2.43f, 0.35f, 1.2f, false, -200f);
        Vis.Box(t, V(-1.2f, 0.9f, 0.75f), V(1.5f, 0.6f, 0.08f), Vis.GlowOrange);
        Vis.Box(t, V(1.2f, 0.9f, 0.75f), V(1.5f, 0.6f, 0.08f), Vis.GlowOrange);
        Cog(b, t, "cog-a", 2.45f, 1.4f, -0.2f, 1.0f, true, 60f);
        Cog(b, t, "cog-a", -2.45f, 1.4f, -0.2f, 1.0f, true, -60f);
        Piston(b, t, "piston-thin-square", 2.6f, 0.24f, 1.3f, 1.0f, 2f, 0f);
        Piston(b, t, "piston-thin-square", -2.6f, 0.24f, 1.3f, 1.0f, 2f, 3.14f);
        Vis.Box(t, V(0f, 2.3f, 0.6f), V(0.25f, 0.2f, 0.25f), Vis.GlowAmber);
        return true;
    }

    public static bool SolarVis(Transform t)
    {
        if (Mdl.Find(Mdl.C, "solar-panel-landscape-group", "solar-panel-landscape") == null) return false;
        Vis.Box(t, V(0f, 0.12f, 0f), V(5.8f, 0.24f, 5.8f), Vis.Dark);
        Mdl.Spawn(Mdl.C, Mdl.K("solar-panel-landscape-group", "solar-panel-landscape"), t, V(0f, 0.24f, 0f), Fit.Footprint, 5.2f, 0f);
        if (Mdl.Has(Mdl.F, "screen-wide")) P(t, "screen-wide", 2.3f, 0.24f, 2.4f, 0f, 1.0f);
        Vis.Box(t, V(2.5f, 0.5f, 2.3f), V(0.25f, 0.2f, 0.25f), Vis.GlowGreen);
        return true;
    }
}
