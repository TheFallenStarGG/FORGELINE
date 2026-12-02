using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// All on-screen UI: game buttons, joystick, info text, and the panels (build menu, backpack, machines, menus).
public class Hud : MonoBehaviour
{
    public static Hud I;
    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

    Canvas canvas;
    RectTransform root;
    GameObject gameSet, normalSet, buildSet;
    PadRef minePad, usePad, jumpPad, placePad, rotPad, cancelPad;
    Text pointsTxt, infoTxt, toastTxt;
    RectTransform joyRing, joyKnob;
    Image joyRingImg, joyKnobImg;
    float toastT, pointsT;
    string infoStr = "";

    GameObject panel;
    Action panelRefresh;
    float refreshT;

    public static bool Blocking { get { return I != null && I.panel != null; } }
    public static bool MineHeld { get { return I != null && I.minePad != null && I.minePad.hold != null && I.minePad.hold.Held && I.normalSet.activeInHierarchy; } }
    public static bool PlaceHeld { get { return I != null && I.placePad != null && I.placePad.hold != null && I.placePad.hold.Held && I.buildSet.activeInHierarchy; } }
    public static void Say(string s) { if (I != null) I.ToastNow(s); }
    public static void SetInfo(string s) { if (I != null) I.infoStr = s; }

    // ------------------------------------------------------------------ creation
    public static void Create()
    {
        var go = new GameObject("HUD");
        I = go.AddComponent<Hud>();
        I.BuildUi();
    }

    void BuildUi()
    {
        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var cgo = new GameObject("Canvas");
        cgo.transform.SetParent(transform, false);
        canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var cs = cgo.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();
        root = cgo.GetComponent<RectTransform>();

        gameSet = Ui.Stretch("GameHud", root).gameObject;

        // joystick (ring follows the thumb; a faint hint shows where it starts)
        joyRing = Ui.RT("joyRing", gameSet.transform, Vector2.zero, new Vector2(260f, 260f), new Vector2(260f, 260f));
        joyRingImg = Ui.Img(joyRing, Ui.Ring, new Color(1f, 1f, 1f, 0.2f));
        joyKnob = Ui.RT("joyKnob", gameSet.transform, Vector2.zero, new Vector2(260f, 260f), new Vector2(110f, 110f));
        joyKnobImg = Ui.Img(joyKnob, Ui.Disc, new Color(1f, 1f, 1f, 0.25f));

        // crosshair
        var dot = Ui.RT("dot", gameSet.transform, Mid, Vector2.zero, new Vector2(10f, 10f));
        Ui.Img(dot, Ui.Disc, new Color(1f, 1f, 1f, 0.9f));
        var cring = Ui.RT("cring", gameSet.transform, Mid, Vector2.zero, new Vector2(40f, 40f));
        Ui.Img(cring, Ui.Ring, new Color(1f, 1f, 1f, 0.35f));

        pointsTxt = Ui.Txt(gameSet.transform, "points", "", 36, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(330f, -90f), new Vector2(600f, 170f));
        infoTxt = Ui.Txt(gameSet.transform, "info", "", 36, TextAnchor.UpperCenter, Mid, new Vector2(0f, -110f), new Vector2(1100f, 200f));
        toastTxt = Ui.Txt(gameSet.transform, "toast", "", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1200f, 80f));
        toastTxt.color = new Color(1f, 0.9f, 0.5f, 0f);

        normalSet = new GameObject("Normal", typeof(RectTransform));
        normalSet.GetComponent<RectTransform>().SetParent(gameSet.transform, false);
        Stretch(normalSet);
        buildSet = new GameObject("BuildSet", typeof(RectTransform));
        buildSet.GetComponent<RectTransform>().SetParent(gameSet.transform, false);
        Stretch(buildSet);

        var br = new Vector2(1f, 0f);
        minePad = Ui.Pad(normalSet.transform, "MINE", br, new Vector2(-200f, 230f), 210f, new Color(1f, 0.6f, 0.15f), null, 40);
        usePad = Ui.Pad(normalSet.transform, "USE", br, new Vector2(-470f, 170f), 150f, new Color(0.3f, 0.85f, 1f), () => { if (PlayerCtl.I != null) PlayerCtl.I.UseOnce(); }, 36);
        placePad = Ui.Pad(buildSet.transform, "PLACE", br, new Vector2(-200f, 230f), 210f, new Color(0.3f, 1f, 0.45f), null, 38);
        rotPad = Ui.Pad(buildSet.transform, "ROT", br, new Vector2(-470f, 170f), 150f, new Color(0.3f, 0.85f, 1f), () => { if (PlayerCtl.I != null) PlayerCtl.I.Rotate(); }, 36);
        cancelPad = Ui.Pad(buildSet.transform, "X", br, new Vector2(-470f, 350f), 130f, new Color(1f, 0.35f, 0.3f), () => { if (PlayerCtl.I != null) PlayerCtl.I.CancelTool(); }, 46);
        jumpPad = Ui.Pad(gameSet.transform, "JUMP", br, new Vector2(-200f, 490f), 150f, new Color(0.9f, 0.9f, 1f), () => { if (PlayerCtl.I != null) PlayerCtl.I.jumpReq = true; }, 32);

        var tr = new Vector2(1f, 1f);
        Ui.Btn(gameSet.transform, "BUILD", tr, new Vector2(-550f, -70f), new Vector2(190f, 90f), true, OpenBuildMenu, 38);
        Ui.Btn(gameSet.transform, "PACK", tr, new Vector2(-330f, -70f), new Vector2(190f, 90f), false, OpenPack, 38);
        Ui.Btn(gameSet.transform, "MENU", tr, new Vector2(-110f, -70f), new Vector2(190f, 90f), false, OpenPause, 38);

        SetMode(PlayerCtl.Mode.Normal, null);
        gameSet.SetActive(false);
    }

    static void Stretch(GameObject g)
    {
        var rt = g.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    public void ShowGame(bool on) { gameSet.SetActive(on); }

    public void SetMode(PlayerCtl.Mode m, BuildDef d)
    {
        normalSet.SetActive(m == PlayerCtl.Mode.Normal);
        buildSet.SetActive(m != PlayerCtl.Mode.Normal);
        rotPad.go.SetActive(m == PlayerCtl.Mode.Build);
        placePad.label.text = m == PlayerCtl.Mode.Demolish ? "REMOVE" : "PLACE";
        placePad.fill.color = m == PlayerCtl.Mode.Demolish ? new Color(0.5f, 0.1f, 0.1f, 0.8f) : new Color(0.1f, 0.4f, 0.15f, 0.78f);
    }

    void ToastNow(string s)
    {
        toastTxt.text = s;
        toastT = 2.2f;
    }

    // ------------------------------------------------------------------ per frame
    void Update()
    {
        if (toastT > 0f)
        {
            toastT -= Time.unscaledDeltaTime;
            var c = toastTxt.color; c.a = Mathf.Clamp01(toastT / 0.5f); toastTxt.color = c;
            if (toastT <= 0f) toastTxt.text = "";
        }
        if (!gameSet.activeSelf) { UpdatePanel(); return; }

        infoTxt.text = Blocking ? "" : infoStr;

        pointsT -= Time.unscaledDeltaTime;
        if (pointsT <= 0f)
        {
            pointsT = 0.25f;
            BuildDef next = null;
            for (int i = 0; i < Defs.All.Length; i++)
            {
                var d = Defs.All[i];
                if (d.unlock > Factory.Points && (next == null || d.unlock < next.unlock)) next = d;
            }
            string pw = "";
            if (Factory.PowerSupply > 0.01f || Factory.PowerDemand > 0.01f)
            {
                bool lack = Factory.PowerDemand > Factory.PowerSupply + 0.01f;
                pw = "\n<size=30><color=" + (lack ? "#ff8a6a" : "#8ff0a0") + ">POWER  " + Factory.PowerDemand.ToString("0") + " / " + Factory.PowerSupply.ToString("0") + " MW</color></size>";
            }
            pointsTxt.text = "<b>POINTS  " + Factory.Points + "</b>" + pw + (next != null ? "\n<size=26><color=#b8c0d0>Next unlock: " + next.name + " at " + next.unlock + "</color></size>" : "");
        }

        // joystick
        float sf = canvas.scaleFactor;
        var p = PlayerCtl.I;
        if (p != null && p.JoyActive)
        {
            joyRing.anchoredPosition = p.JoyOrigin / sf;
            joyKnob.anchoredPosition = p.JoyKnob / sf;
            joyRingImg.color = new Color(1f, 1f, 1f, 0.5f);
            joyKnobImg.color = new Color(1f, 1f, 1f, 0.55f);
        }
        else
        {
            joyRing.anchoredPosition = new Vector2(260f, 260f);
            joyKnob.anchoredPosition = new Vector2(260f, 260f);
            joyRingImg.color = new Color(1f, 1f, 1f, 0.16f);
            joyKnobImg.color = new Color(1f, 1f, 1f, 0.2f);
        }
        UpdatePanel();
    }

    void UpdatePanel()
    {
        if (panel == null || panelRefresh == null) return;
        refreshT -= Time.unscaledDeltaTime;
        if (refreshT <= 0f) { refreshT = 0.25f; panelRefresh(); }
    }

    // ------------------------------------------------------------------ panels
    RectTransform OpenPanel(string title, Vector2 size, bool closable)
    {
        ClosePanel();
        panel = new GameObject("Panel", typeof(RectTransform));
        var prt = panel.GetComponent<RectTransform>();
        prt.SetParent(root, false);
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
        var dim = panel.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.6f);
        var box = Ui.Panel(prt, "Box", size);
        Ui.Txt(box, "Title", title, 54, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(size.x - 280f, 80f));
        if (closable) Ui.Btn(box, "X", new Vector2(1f, 1f), new Vector2(-70f, -60f), new Vector2(100f, 90f), false, ClosePanel, 44);
        refreshT = 0f;
        panelRefresh = null;
        return box;
    }

    public void ClosePanel()
    {
        if (panel != null) Destroy(panel);
        panel = null;
        panelRefresh = null;
    }

    public static void ShowMessage(string msg)
    {
        var box = I.OpenPanel("", new Vector2(900f, 300f), false);
        Ui.Txt(box, "m", msg, 48, TextAnchor.MiddleCenter, Mid, Vector2.zero, new Vector2(800f, 200f));
    }

    // ---- build menu
    public static void OpenBuildMenu() { if (I != null && !Blocking) I.DoBuildMenu(); }

    void DoBuildMenu()
    {
        var box = OpenPanel("BUILD", new Vector2(1240f, 860f), true);
        RectTransform content;
        Ui.ScrollList(box, Mid, new Vector2(0f, -50f), new Vector2(1180f, 700f), out content);

        var dr = Ui.Row(content, 100f, new Color(0.35f, 0.1f, 0.1f, 0.95f), () => { ClosePanel(); PlayerCtl.I.BeginDemolish(); });
        Ui.Txt(dr, "n", "DEMOLISH", 38, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(400f, 18f), new Vector2(540f, 50f));
        var dd = Ui.Txt(dr, "d", "Remove buildings. Full refund.", 26, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(400f, -22f), new Vector2(540f, 44f));
        dd.color = Ui.Gray;

        for (int i = 0; i < Defs.Menu.Length; i++)
        {
            BuildDef d = Defs.Get(Defs.Menu[i]);
            bool ok = Defs.Unlocked(d);
            Action click = null;
            if (ok) click = () => { ClosePanel(); PlayerCtl.I.BeginBuild(d); };
            var row = Ui.Row(content, 130f, ok ? new Color(0.11f, 0.14f, 0.20f, 0.97f) : new Color(0.07f, 0.07f, 0.09f, 0.95f), click);
            var sw = Ui.RT("sw", row, new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(64f, 64f));
            Ui.Img(sw, Ui.RRect(12), ok ? d.col : new Color(d.col.r * 0.4f, d.col.g * 0.4f, d.col.b * 0.4f, 1f), true, false);
            Ui.Txt(row, "n", d.name + "  <size=28><color=#9aa4b5>" + d.w + "x" + d.d + "</color></size>", 38, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(400f, 26f), new Vector2(540f, 52f));
            var ds = Ui.Txt(row, "d", d.desc, 25, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(400f, -26f), new Vector2(540f, 56f));
            ds.color = Ui.Gray;
            string cost = ok ? Inv.CostRich(d.cost) : "<color=#8a8f9b>LOCKED\nneeds " + d.unlock + " points</color>";
            Ui.Txt(row, "c", cost, 26, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-240f, 0f), new Vector2(440f, 116f));
        }
    }

    // ---- backpack + hand crafting
    public static void OpenPack() { if (I != null && !Blocking) I.DoPack(); }

    static string InvText()
    {
        string s = "<b>INVENTORY</b>\n";
        bool any = false;
        for (int i = 1; i < Items.Count; i++)
        {
            if (Inv.c[i] <= 0) continue;
            any = true;
            s += Items.Name((Item)i) + "   <color=#ffd25a>" + Inv.c[i] + "</color>\n";
        }
        if (!any) s += "<color=#8a8f9b>(empty)</color>";
        return s;
    }

    void DoPack()
    {
        var box = OpenPanel("BACKPACK", new Vector2(1640f, 860f), true);
        var inv = Ui.Txt(box, "inv", "", 32, TextAnchor.UpperLeft, Mid, new Vector2(-520f, -50f), new Vector2(520f, 700f));
        RectTransform content;
        Ui.ScrollList(box, Mid, new Vector2(280f, -50f), new Vector2(1000f, 700f), out content);
        var btns = new List<Button>();
        for (int i = 0; i < Recipes.Hand.Count; i++)
        {
            Recipe r = Recipes.Hand[i];
            var row = Ui.Row(content, 120f, new Color(0.11f, 0.14f, 0.20f, 0.97f), null);
            Ui.Txt(row, "n", "<b>" + r.name + "</b>", 36, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(370f, 22f), new Vector2(620f, 50f));
            var ds = Ui.Txt(row, "d", r.Describe(), 25, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(370f, -24f), new Vector2(620f, 50f));
            ds.color = Ui.Gray;
            var b = Ui.Btn(row, "CRAFT", new Vector2(1f, 0.5f), new Vector2(-130f, 0f), new Vector2(210f, 86f), true, () => Craft(r), 34);
            btns.Add(b);
        }
        panelRefresh = () =>
        {
            inv.text = InvText();
            for (int i = 0; i < btns.Count; i++) btns[i].interactable = Inv.Has(Recipes.Hand[i].ins);
        };
        panelRefresh();
    }

    void Craft(Recipe r)
    {
        if (!Inv.Spend(r.ins)) return;
        Inv.Add(r.output, r.outN);
        Say("Crafted " + r.outN + " " + Items.Name(r.output));
        Sfx.Play("craft", 0.7f);
        if (panelRefresh != null) panelRefresh();
    }

    // ---- machine (recipe picker)
    public static void OpenMachine(Machine m) { if (I != null && !Blocking) I.DoMachine(m); }

    void DoMachine(Machine m)
    {
        var box = OpenPanel(m.def.name.ToUpper(), new Vector2(1300f, 860f), true);
        var status = Ui.Txt(box, "s", "", 36, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 290f), new Vector2(1200f, 60f));
        var buf = Ui.Txt(box, "b", "", 30, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 210f), new Vector2(1200f, 100f));
        RectTransform content;
        Ui.ScrollList(box, Mid, new Vector2(0f, -100f), new Vector2(1240f, 490f), out content);
        var list = Recipes.For(m.kind);
        var rows = new List<Image>();
        for (int i = 0; i < list.Count; i++)
        {
            Recipe r = list[i];
            var row = Ui.Row(content, 110f, new Color(0.11f, 0.14f, 0.20f, 0.97f), () => { m.SetRecipe(r, true); if (panelRefresh != null) panelRefresh(); });
            Ui.Txt(row, "n", "<b>" + r.name + "</b>   <size=26><color=#9aa4b5>" + (r.outN * 60f / r.time).ToString("0") + "/min</color></size>", 36, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(500f, 22f), new Vector2(900f, 50f));
            var ds = Ui.Txt(row, "d", r.Describe(), 27, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(500f, -24f), new Vector2(900f, 46f));
            ds.color = Ui.Gray;
            rows.Add(row.GetComponent<Image>());
        }
        panelRefresh = () =>
        {
            if (m == null) { ClosePanel(); return; }
            status.text = m.Status();
            buf.text = m.BufferText();
            for (int i = 0; i < rows.Count; i++)
                rows[i].color = m.recipe == list[i] ? new Color(0.55f, 0.36f, 0.08f, 0.98f) : new Color(0.11f, 0.14f, 0.20f, 0.97f);
        };
        panelRefresh();
    }

    // ---- storage
    public static void OpenStorage(Storage s) { if (I != null && !Blocking) I.DoStorage(s); }

    void DoStorage(Storage s)
    {
        var box = OpenPanel("STORAGE CRATE", new Vector2(1000f, 780f), true);
        var txt = Ui.Txt(box, "t", "", 34, TextAnchor.UpperLeft, Mid, new Vector2(0f, 20f), new Vector2(880f, 520f));
        Ui.Btn(box, "TAKE ALL", Mid, new Vector2(0f, -310f), new Vector2(460f, 110f), true, () => { s.TakeAll(); if (panelRefresh != null) panelRefresh(); }, 44);
        panelRefresh = () =>
        {
            if (s == null) { ClosePanel(); return; }
            string t = "<b>" + s.total + " / " + Storage.Cap + "</b>\n";
            for (int i = 1; i < Items.Count; i++) if (s.store[i] > 0) t += Items.Name((Item)i) + "   <color=#ffd25a>" + s.store[i] + "</color>\n";
            if (s.total == 0) t += "<color=#8a8f9b>(empty)</color>";
            txt.text = t;
        };
        panelRefresh();
    }

    // ---- sink
    public static void OpenSink(Sink s) { if (I != null && !Blocking) I.DoSink(s); }

    void DoSink(Sink s)
    {
        var box = OpenPanel("RESEARCH SINK", new Vector2(1100f, 860f), true);
        var txt = Ui.Txt(box, "t", "", 36, TextAnchor.UpperLeft, Mid, new Vector2(0f, -30f), new Vector2(980f, 650f));
        panelRefresh = () =>
        {
            string t = "<size=48><b>POINTS  " + Factory.Points + "</b></size>\n\n";
            t += "Every item you feed it is worth points (rare items are worth more).\n\n<b>UNLOCKS</b>\n";
            for (int i = 0; i < Menu().Count; i++)
            {
                var d = Menu()[i];
                bool ok = Factory.Points >= d.unlock;
                t += (ok ? "<color=#7dff9a>" : "<color=#8a8f9b>") + d.name + "   " + (ok ? "unlocked" : d.unlock + " pts") + "</color>\n";
            }
            txt.text = t;
        };
        panelRefresh();
    }

    static List<BuildDef> Menu()
    {
        var l = new List<BuildDef>();
        for (int i = 0; i < Defs.Menu.Length; i++)
        {
            var d = Defs.Get(Defs.Menu[i]);
            if (d.unlock > 0) l.Add(d);
        }
        return l;
    }

    // ---- coal generator
    public static void OpenGenerator(CoalGenerator g) { if (I != null && !Blocking) I.DoGenerator(g); }

    void DoGenerator(CoalGenerator g)
    {
        var box = OpenPanel("COAL GENERATOR", new Vector2(1000f, 760f), true);
        var txt = Ui.Txt(box, "t", "", 36, TextAnchor.UpperCenter, Mid, new Vector2(0f, 120f), new Vector2(900f, 360f));
        Ui.Btn(box, "ADD 10 COAL", Mid, new Vector2(0f, -170f), new Vector2(520f, 100f), true, () => { g.AddFuel(10); if (panelRefresh != null) panelRefresh(); }, 40);
        Ui.Btn(box, "FILL TANK", Mid, new Vector2(0f, -290f), new Vector2(520f, 100f), false, () => { g.AddFuel(CoalGenerator.MaxFuel); if (panelRefresh != null) panelRefresh(); }, 40);
        panelRefresh = () =>
        {
            if (g == null) { ClosePanel(); return; }
            string t = "<b>Fuel  " + g.fuel + " / " + CoalGenerator.MaxFuel + "</b>      Coal in backpack  <color=#ffd25a>" + Inv.Get(Item.Coal) + "</color>\n\n";
            t += g.Status().Replace("\n", "  ") + "\n\n";
            t += "<size=28><color=#b8c0d0>It only burns coal while machines on its network want power.\nA belt of coal into any side keeps it fuelled automatically.</color></size>";
            txt.text = t;
        };
        panelRefresh();
    }

    // ---- model list (shows which downloaded models are available / in use)
    void DoModels(Action back)
    {
        var box = OpenPanel("MODEL LIST", new Vector2(1300f, 900f), false);
        RectTransform content;
        Ui.ScrollList(box, Mid, new Vector2(0f, -30f), new Vector2(1240f, 650f), out content);
        string text = Mdl.Describe(new[] { "conveyor-kit", "city-industrial" });
        float h = Mathf.Max(300f, Mathf.CeilToInt(text.Length / 55f) * 34f + 120f);
        var row = Ui.Row(content, h, new Color(0.08f, 0.1f, 0.14f, 0.97f), null);
        Ui.Txt(row, "t", text, 28, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -h * 0.5f), new Vector2(1100f, h - 20f));
        Ui.Btn(box, "BACK", Mid, new Vector2(0f, -400f), new Vector2(360f, 90f), true, () => { if (back != null) back(); else ClosePanel(); }, 40);
    }

    // ---- help
    void DoHelp(Action back)
    {
        var box = OpenPanel("HOW TO PLAY", new Vector2(1500f, 900f), false);
        string t =
            "<b>MOVE</b> drag on the left half.   <b>LOOK</b> drag on the right half.\n\n" +
            "<b>1.</b> Walk to a glowing ore node. Hold <b>MINE</b> to gather ore by hand.\n" +
            "<b>2.</b> Open <b>PACK</b> to hand-craft ingots, plates, rods, wire and concrete.\n" +
            "<b>3.</b> Open <b>BUILD</b>, pick a machine, aim at the ground (green = OK) and tap <b>PLACE</b>.\n" +
            "     Belts: hold PLACE and sweep along the ground. ROT turns a machine.\n" +
            "<b>4.</b> <color=#ffd25a>POWER:</color> machines and miners need electricity. Build a <b>Coal Generator</b> and a <b>Power Pole</b> next to your\n" +
            "     machines (poles power everything within 9 m). Tap <b>USE</b> on the generator to hand-feed it coal, or belt coal in.\n" +
            "<b>5.</b> Machines take items from any side and output out the front arrow.\n" +
            "     Miner > Belt > Smelter > Belt > Constructor > Belt > Research Sink.\n" +
            "<b>6.</b> Tap <b>USE</b> on a Smelter or Constructor to choose its recipe.\n" +
            "<b>7.</b> Sink points unlock new machines (Solar Panels at 600). The game autosaves.";
        Ui.Txt(box, "t", t, 33, TextAnchor.UpperLeft, Mid, new Vector2(0f, 30f), new Vector2(1380f, 650f));
        Ui.Btn(box, "OK", Mid, new Vector2(0f, -370f), new Vector2(360f, 100f), true, () => { if (back != null) back(); else ClosePanel(); }, 44);
    }

    public static void ShowHelp() { if (I != null) I.DoHelp(null); }

    // ---- main menu / pause
    public static void ShowMain(bool hasSave) { I.DoMain(hasSave); }

    void DoMain(bool hasSave)
    {
        var box = OpenPanel("FORGELINE", new Vector2(900f, 780f), false);
        var sub = Ui.Txt(box, "sub", "Build. Automate. Expand.", 34, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 220f), new Vector2(800f, 60f));
        sub.color = Ui.Gray;
        float y = 80f;
        if (hasSave)
        {
            Ui.Btn(box, "CONTINUE", Mid, new Vector2(0f, y), new Vector2(560f, 120f), true, () => { ClosePanel(); Game.Continue(); }, 46);
            y -= 150f;
        }
        Ui.Btn(box, "NEW WORLD", Mid, new Vector2(0f, y), new Vector2(560f, 120f), !hasSave, () => { ClosePanel(); Game.NewWorld(); }, 46);
        y -= 150f;
        Ui.Btn(box, "HOW TO PLAY", Mid, new Vector2(0f, y), new Vector2(560f, 100f), false, () => DoHelp(() => DoMain(hasSave)), 40);
    }

    public static void OpenPause() { if (I != null && !Blocking && Game.Running) I.DoPause(); }

    void DoPause()
    {
        var box = OpenPanel("PAUSED", new Vector2(800f, 1000f), true);
        Ui.Btn(box, "RESUME", Mid, new Vector2(0f, 330f), new Vector2(520f, 100f), true, ClosePanel, 42);
        Ui.Btn(box, "SAVE GAME", Mid, new Vector2(0f, 205f), new Vector2(520f, 100f), false, () => { Game.Save(); Say("Game saved"); }, 40);
        Button snd = null, mus = null;
        snd = Ui.Btn(box, "SOUND: " + (Sfx.SoundOn ? "ON" : "OFF"), Mid, new Vector2(0f, 80f), new Vector2(520f, 100f), false, () =>
        {
            Sfx.SetSound(!Sfx.SoundOn);
            snd.GetComponentInChildren<Text>().text = "SOUND: " + (Sfx.SoundOn ? "ON" : "OFF");
        }, 40);
        mus = Ui.Btn(box, "MUSIC: " + (Sfx.MusicOn ? "ON" : "OFF"), Mid, new Vector2(0f, -45f), new Vector2(520f, 100f), false, () =>
        {
            Sfx.SetMusic(!Sfx.MusicOn);
            mus.GetComponentInChildren<Text>().text = "MUSIC: " + (Sfx.MusicOn ? "ON" : "OFF");
        }, 40);
        Ui.Btn(box, "MODEL LIST", Mid, new Vector2(0f, -170f), new Vector2(520f, 100f), false, () => DoModels(DoPause), 40);
        Ui.Btn(box, "HOW TO PLAY", Mid, new Vector2(0f, -295f), new Vector2(520f, 100f), false, () => DoHelp(DoPause), 40);
        bool confirm = false;
        Button nw = null;
        nw = Ui.Btn(box, "NEW WORLD", Mid, new Vector2(0f, -420f), new Vector2(520f, 100f), false, () =>
        {
            if (!confirm) { confirm = true; nw.GetComponentInChildren<Text>().text = "TAP AGAIN TO CONFIRM"; nw.GetComponentInChildren<Text>().fontSize = 30; }
            else { ClosePanel(); Game.NewWorld(); }
        }, 42);
    }
}
