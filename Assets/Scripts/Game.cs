using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[System.Serializable]
public class BSave
{
    public int kind, x, z, rot, rec;
    public int[] store;
}

[System.Serializable]
public class SaveData
{
    public int seed, points;
    public int[] inv;
    public float px, pz, yaw;
    public List<BSave> bs = new List<BSave>();
}

// Autosave and pause hooks.
public class GameHost : MonoBehaviour
{
    float t;
    void Update()
    {
        if (!Game.Running) { t = 0f; return; }
        t += Time.unscaledDeltaTime;
        if (t > 45f) { t = 0f; Game.Save(); }
    }
    void OnApplicationPause(bool paused) { if (paused && Game.Running) Game.Save(); }
    void OnApplicationQuit() { if (Game.Running) Game.Save(); }
}

// Start-up: builds camera, light, post-processing, player and HUD from code, then runs the menu / world lifecycle.
public static class Game
{
    public static bool Running;
    static GameObject worldRoot;
    static PlayerCtl player;
    static GameHost host;
    static int seed;

    static string SavePath { get { return Path.Combine(Application.persistentDataPath, "forgeline_save.json"); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        var hostGo = new GameObject("GameHost");
        host = hostGo.AddComponent<GameHost>();
        Sfx.Init(hostGo);
        host.StartCoroutine(Sfx.Build());

        SetupLighting();
        SetupPostFx();
        SetupPlayer();
        Hud.Create();
        Hud.I.ShowGame(false);
        Hud.ShowMain(File.Exists(SavePath));
    }

    static void SetupLighting()
    {
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.93f, 0.80f);
        sun.intensity = 1.35f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.9f;
        sun.shadowBias = 0.05f;
        sun.shadowNormalBias = 0.4f;
        sunGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
        RenderSettings.sun = sun;

        var sky = Resources.Load<Material>("Sky");
        if (sky != null) RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.90f);
        RenderSettings.ambientEquatorColor = new Color(0.50f, 0.52f, 0.50f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.24f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0042f;
        RenderSettings.fogColor = new Color(0.66f, 0.76f, 0.90f);
    }

    static void SetupPostFx()
    {
        var go = new GameObject("PostFX");
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 1f;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        vol.sharedProfile = prof;

        var bloom = prof.Add<Bloom>(true);
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(0.7f);
        bloom.scatter.Override(0.65f);
        var tm = prof.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.ACES);
        var ca = prof.Add<ColorAdjustments>(true);
        ca.contrast.Override(10f);
        ca.saturation.Override(14f);
        var vg = prof.Add<Vignette>(true);
        vg.intensity.Override(0.2f);
        vg.smoothness.Override(0.5f);
    }

    static void SetupPlayer()
    {
        var pgo = new GameObject("Player");
        pgo.layer = 2;
        var cc = pgo.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.45f; cc.slopeLimit = 50f; cc.skinWidth = 0.05f;

        var camRoot = new GameObject("CamRoot").transform;
        camRoot.SetParent(pgo.transform, false);
        camRoot.localPosition = new Vector3(0f, 1.65f, 0f);

        var cgo = new GameObject("MainCamera");
        cgo.tag = "MainCamera";
        cgo.transform.SetParent(camRoot, false);
        var cam = cgo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 72f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 450f;
        cgo.AddComponent<AudioListener>();
        var ucd = cgo.AddComponent<UniversalAdditionalCameraData>();
        ucd.renderPostProcessing = true;

        player = pgo.AddComponent<PlayerCtl>();
        player.Init(cc, camRoot, cam);
        player.active = false;
        pgo.transform.position = new Vector3(128f, 0.3f, 128f);
    }

    // ------------------------------------------------------------------ world lifecycle
    public static void NewWorld()
    {
        host.StartCoroutine(StartRoutine(Random.Range(1, 999999), null));
    }

    public static void Continue()
    {
        SaveData data = null;
        try { data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath)); }
        catch (System.Exception e) { Debug.LogWarning("Load failed: " + e.Message); }
        if (data == null || data.seed == 0) { NewWorld(); return; }
        host.StartCoroutine(StartRoutine(data.seed, data));
    }

    static IEnumerator StartRoutine(int sd, SaveData data)
    {
        Running = false;
        player.active = false;
        player.CancelTool();
        Hud.I.ShowGame(false);
        Hud.ShowMessage("Generating world...");
        yield return null;
        yield return null;

        if (worldRoot != null) Object.Destroy(worldRoot);
        Inv.Clear();
        Factory.Points = 0;
        yield return null;

        seed = sd;
        worldRoot = new GameObject("World");
        var fac = worldRoot.AddComponent<Factory>();
        World.Generate(sd, worldRoot.transform);
        fac.Init(World.Buildable, World.Nodes);
        yield return null;

        Vector3 spawn = G.CellCenter(G.N / 2, G.N / 2) + Vector3.up * 0.3f;
        float yaw = 0f;
        var iron = World.FirstNode(Item.IronOre);
        if (iron != null)
        {
            Vector3 d = iron.transform.position - spawn;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        if (data != null)
        {
            Factory.Points = data.points;
            if (data.inv != null)
                for (int i = 0; i < Items.Count && i < data.inv.Length; i++) Inv.c[i] = data.inv[i];
            Inv.Add(Item.None, 0);
            for (int i = 0; i < data.bs.Count; i++)
            {
                var s = data.bs[i];
                if (s.kind < 0 || s.kind >= Defs.All.Length) continue;
                var def = Defs.All[s.kind];
                string why;
                if (!fac.CanPlace(def, s.x, s.z, s.rot, out why)) continue;
                var b = fac.Place(def, s.x, s.z, s.rot);
                var m = b as Machine;
                if (m != null && s.rec >= 0)
                {
                    var list = Recipes.For(m.kind);
                    if (s.rec < list.Count) m.SetRecipe(list[s.rec], false);
                }
                var gen = b as CoalGenerator;
                if (gen != null && s.rec >= 0) gen.fuel = Mathf.Min(s.rec, CoalGenerator.MaxFuel);
                var st = b as Storage;
                if (st != null && s.store != null)
                    for (int k = 0; k < Items.Count && k < s.store.Length; k++) { st.store[k] = s.store[k]; st.total += s.store[k]; }
            }
            spawn = new Vector3(data.px, 0.3f, data.pz);
            yaw = data.yaw;
        }
        else
        {
            // starter kit
            Inv.Add(Item.IronPlate, 40);
            Inv.Add(Item.IronRod, 20);
            Inv.Add(Item.Concrete, 10);
            Inv.Add(Item.CopperWire, 20);
            Inv.Add(Item.Coal, 10);
        }

        player.Teleport(spawn, yaw);
        player.rot = 0;
        Hud.I.ClosePanel();
        Hud.I.ShowGame(true);
        Hud.I.SetMode(PlayerCtl.Mode.Normal, null);
        player.active = true;
        Running = true;
        if (data == null) Hud.ShowHelp();
    }

    // ------------------------------------------------------------------ saving
    public static void Save()
    {
        if (!Running || Factory.I == null) return;
        try
        {
            var d = new SaveData();
            d.seed = seed;
            d.points = Factory.Points;
            d.inv = (int[])Inv.c.Clone();
            d.px = player.transform.position.x;
            d.pz = player.transform.position.z;
            d.yaw = player.Yaw;
            var all = Factory.I.all;
            for (int i = 0; i < all.Count; i++)
            {
                var b = all[i];
                var s = new BSave();
                s.kind = (int)b.def.kind; s.x = b.ax; s.z = b.az; s.rot = b.rot; s.rec = -1;
                var m = b as Machine;
                if (m != null) s.rec = Recipes.For(m.kind).IndexOf(m.recipe);
                var gn = b as CoalGenerator;
                if (gn != null) s.rec = gn.fuel;
                var st = b as Storage;
                if (st != null) s.store = (int[])st.store.Clone();
                d.bs.Add(s);
            }
            File.WriteAllText(SavePath, JsonUtility.ToJson(d));
        }
        catch (System.Exception e) { Debug.LogWarning("Save failed: " + e.Message); }
    }
}
