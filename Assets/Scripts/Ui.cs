using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A button that reports whether it is currently held down (used for MINE and PLACE).
public class HoldBtn : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public bool Held;
    public void OnPointerDown(PointerEventData e) { Held = true; }
    public void OnPointerUp(PointerEventData e) { Held = false; }
    void OnDisable() { Held = false; }
}

public class PadRef
{
    public GameObject go;
    public Image fill;
    public Text label;
    public HoldBtn hold;
}

// Tiny UI toolkit: every sprite is generated in code, so there are no image files.
public static class Ui
{
    public static readonly Color Accent = new Color(1f, 0.69f, 0.13f, 1f);
    public static readonly Color PanelCol = new Color(0.05f, 0.06f, 0.09f, 0.97f);
    public static readonly Color Gray = new Color(0.62f, 0.66f, 0.74f, 1f);
    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

    static Font font;
    static Sprite white, disc, ring;
    static readonly Dictionary<int, Sprite> rr = new Dictionary<int, Sprite>();

    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    static Texture2D MakeTex(int w, int h, Func<int, int, float> alpha)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                byte a = (byte)(Mathf.Clamp01(alpha(x, y)) * 255f);
                px[y * w + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply(false);
        return tex;
    }

    public static Sprite White
    {
        get
        {
            if (white == null)
            {
                var t = MakeTex(4, 4, (x, y) => 1f);
                white = Sprite.Create(t, new Rect(0, 0, 4, 4), Mid, 100f);
            }
            return white;
        }
    }

    public static Sprite Disc
    {
        get
        {
            if (disc == null)
            {
                const int S = 128;
                var t = MakeTex(S, S, (x, y) =>
                {
                    float dx = x + 0.5f - S / 2f, dy = y + 0.5f - S / 2f;
                    return S / 2f - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f;
                });
                disc = Sprite.Create(t, new Rect(0, 0, S, S), Mid, 100f);
            }
            return disc;
        }
    }

    public static Sprite Ring
    {
        get
        {
            if (ring == null)
            {
                const int S = 128;
                var t = MakeTex(S, S, (x, y) =>
                {
                    float dx = x + 0.5f - S / 2f, dy = y + 0.5f - S / 2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float outer = S / 2f - d + 0.5f, inner = d - (S / 2f - 7f) + 0.5f;
                    return Mathf.Min(outer, inner);
                });
                ring = Sprite.Create(t, new Rect(0, 0, S, S), Mid, 100f);
            }
            return ring;
        }
    }

    // rounded rectangle, 9-sliced so it stretches to any size
    public static Sprite RRect(int r)
    {
        Sprite s;
        if (rr.TryGetValue(r, out s)) return s;
        const int S = 64;
        var t = MakeTex(S, S, (x, y) =>
        {
            float px = x + 0.5f, py = y + 0.5f;
            float dx = Mathf.Max(Mathf.Max(r - px, px - (S - r)), 0f);
            float dy = Mathf.Max(Mathf.Max(r - py, py - (S - r)), 0f);
            return r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f;
        });
        s = Sprite.Create(t, new Rect(0, 0, S, S), Mid, 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        rr[r] = s;
        return s;
    }

    public static RectTransform RT(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = Mid;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Img(RectTransform rt, Sprite sprite, Color c, bool sliced = false, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = c;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = raycast;
        return img;
    }

    public static Text Txt(Transform parent, string name, string text, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var rt = RT(name, parent, anchor, pos, box);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.75f);
        sh.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    public static RectTransform Panel(Transform parent, string name, Vector2 size)
    {
        var rt = RT(name, parent, Mid, Vector2.zero, size);
        Img(rt, RRect(26), PanelCol, true, true);
        return rt;
    }

    public static Button Btn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, bool primary, Action onClick, int fontSize = 40)
    {
        var rt = RT(label + "Btn", parent, anchor, pos, size);
        var img = Img(rt, RRect(18), primary ? new Color(0.92f, 0.58f, 0.08f, 1f) : new Color(0.22f, 0.27f, 0.36f, 1f), true, true);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
        b.colors = cb;
        var nav = new Navigation(); nav.mode = Navigation.Mode.None; b.navigation = nav;
        if (onClick != null) b.onClick.AddListener(() => { Sfx.Play("click", 0.6f); onClick(); });
        Txt(rt, "Label", label, fontSize, TextAnchor.MiddleCenter, Mid, Vector2.zero, size);
        return b;
    }

    // round on-screen game button; onClick == null makes it a hold button (read PadRef.hold.Held)
    public static PadRef Pad(Transform parent, string label, Vector2 anchor, Vector2 pos, float size, Color tint, Action onClick, int fontSize = 36)
    {
        var rt = RT(label + "Pad", parent, anchor, pos, new Vector2(size, size));
        var p = new PadRef();
        p.go = rt.gameObject;
        p.fill = Img(Stretch("Fill", rt), Disc, new Color(tint.r * 0.35f, tint.g * 0.35f, tint.b * 0.35f, 0.78f), false, true);
        Img(Stretch("Rim", rt), Ring, new Color(tint.r, tint.g, tint.b, 0.95f));
        p.label = Txt(rt, "Label", label, fontSize, TextAnchor.MiddleCenter, Mid, Vector2.zero, new Vector2(size, size));
        if (onClick == null) p.hold = rt.gameObject.AddComponent<HoldBtn>();
        else
        {
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = p.fill;
            var nav = new Navigation(); nav.mode = Navigation.Mode.None; b.navigation = nav;
            b.onClick.AddListener(() => { Sfx.Play("click", 0.6f); onClick(); });
        }
        return p;
    }

    // a vertical scrolling list; add rows to 'content'
    public static RectTransform ScrollList(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, out RectTransform content)
    {
        var rt = RT("Scroll", parent, anchor, pos, size);
        Img(rt, RRect(14), new Color(0f, 0f, 0f, 0.3f), true, true);
        var vp = Stretch("Viewport", rt);
        vp.gameObject.AddComponent<RectMask2D>();
        Img(vp, White, new Color(1f, 1f, 1f, 0.004f), false, true);

        var cgo = new GameObject("Content", typeof(RectTransform));
        content = cgo.GetComponent<RectTransform>();
        content.SetParent(vp, false);
        content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        var vlg = cgo.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 10;
        vlg.padding = new RectOffset(12, 12, 12, 12);
        vlg.childControlWidth = true; vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        var fit = cgo.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var sr = rt.gameObject.AddComponent<ScrollRect>();
        sr.viewport = vp; sr.content = content;
        sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 30f;
        return rt;
    }

    public static RectTransform Row(Transform parent, float h, Color bg, Action click)
    {
        var rt = RT("Row", parent, new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, h));
        var img = Img(rt, RRect(14), bg, true, true);
        if (click != null)
        {
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            b.colors = cb;
            var nav = new Navigation(); nav.mode = Navigation.Mode.None; b.navigation = nav;
            b.onClick.AddListener(() => { Sfx.Play("click", 0.5f); click(); });
        }
        return rt;
    }
}
