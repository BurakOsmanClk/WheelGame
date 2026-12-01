using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// Koddan uGUI oluşturmak için yardımcılar ve prosedürel (dosyasız) görseller.
public static class UIKit
{
    public static Font Font;
    public static Sprite Rounded;      // düz, köşeleri yuvarlak (9-slice)
    public static Sprite RoundedGrad;  // dikey gradyanlı, köşeleri yuvarlak (9-slice)
    public static Sprite Pill;         // tam yuvarlak uçlu (9-slice)
    public static Sprite Circle;
    public static Sprite Orb;          // üstten parlayan daire
    public static Sprite Glow;         // yumuşak ışık lekesi

    public static readonly Color Gold = new Color32(255, 200, 61, 255);
    public static readonly Color GoldDark = new Color32(196, 128, 18, 255);
    public static readonly Color Ink = new Color32(28, 22, 44, 255);

    static bool inited;

    public static void Init()
    {
        if (inited) return;
        inited = true;
        LoadFont();
        Rounded = MakeRounded(64, 22, false);
        RoundedGrad = MakeRounded(64, 22, true);
        Pill = MakeRounded(64, 31, true);
        Circle = MakeCircle(128, false);
        Orb = MakeCircle(128, true);
        Glow = MakeGlow(128);
    }

    static void LoadFont()
    {
        try { Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { Font = null; }
        if (Font == null)
            try { Font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { Font = null; }
        if (Font == null)
            Font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Segoe UI", "Helvetica", "DejaVu Sans" }, 32);
    }

    // ---------------- RectTransform ----------------
    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    /// Tek bir çapa noktasına göre konum + boyut.
    public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    /// Ebeveyni doldurur; kenarlardan içeri boşluk (sol, alt, sağ, üst).
    public static RectTransform Fill(this RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }

    // ---------------- Grafikler ----------------
    public static Image Img(RectTransform rt, Color c, Sprite sprite = null, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = raycast;
        if (sprite != null)
        {
            img.sprite = sprite;
            bool sliced = sprite == Rounded || sprite == RoundedGrad || sprite == Pill;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        }
        return img;
    }

    /// Yazı ekler. Objede zaten bir Graphic (Image vb.) varsa yazıyı alt objeye koyar
    /// (Unity bir objede iki Graphic'e izin vermez).
    public static Text Txt(RectTransform rt, string s, int size, Color c,
        TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
    {
        if (rt.GetComponent<Graphic>() != null)
            rt = Rect("Text", rt).Fill();
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = s;
        t.fontSize = size;
        t.color = c;
        t.alignment = anchor;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.supportRichText = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    public static Text BestFit(this Text t, int min, int max)
    {
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = min;
        t.resizeTextMaxSize = max;
        t.fontSize = max;
        return t;
    }

    public static T AddShadow<T>(T g, float dist = 4f, float alpha = 0.45f) where T : Graphic
    {
        var s = g.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0, 0, 0, alpha);
        s.effectDistance = new Vector2(0, -dist);
        return g;
    }

    public static T AddOutline<T>(T g, Color c, float dist = 2f) where T : Graphic
    {
        var o = g.gameObject.AddComponent<Outline>();
        o.effectColor = c;
        o.effectDistance = new Vector2(dist, -dist);
        return g;
    }

    /// Kenarlıklı cam panel: dışta ince renkli çerçeve, içte koyu dolgu. İç RectTransform'u döner.
    public static RectTransform Panel(RectTransform rt, Color fill, Color border, float borderWidth = 3f)
    {
        AddShadow(Img(rt, border, Rounded, true), 10f, 0.4f);
        var inner = Rect("Ic", rt).Fill(borderWidth, borderWidth, borderWidth, borderWidth);
        Img(inner, fill, RoundedGrad);
        return inner;
    }

    public static Button Btn(Transform parent, string label, Color color, UnityAction onClick, out Text text,
        int fontSize = 30, Color? textColor = null)
    {
        var rt = Rect("Buton_" + label, parent);
        var img = AddShadow(Img(rt, color, RoundedGrad, true), 5f, 0.45f);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
        cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.6f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        b.transition = Selectable.Transition.ColorTint;
        var nav = b.navigation;
        nav.mode = Navigation.Mode.None; // Boşluk tuşu son tıklanan butonu tekrar tetiklemesin
        b.navigation = nav;
        if (onClick != null) b.onClick.AddListener(onClick);
        rt.gameObject.AddComponent<HoverScale>();

        var trt = Rect("Yazi", rt).Fill(12, 4, 12, 4);
        text = Txt(trt, label, fontSize, textColor ?? Color.white, TextAnchor.MiddleCenter, FontStyle.Bold)
            .BestFit(12, fontSize);
        AddShadow(text, 2f, 0.35f);
        return b;
    }

    public static Button Btn(Transform parent, string label, Color color, UnityAction onClick, int fontSize = 30)
    {
        return Btn(parent, label, color, onClick, out _, fontSize);
    }

    public static InputField MakeInput(RectTransform rt, string placeholder, int fontSize = 28)
    {
        rt.gameObject.SetActive(false);
        var img = Img(rt, new Color(1, 1, 1, 0.95f), Rounded, true);

        var textRt = Rect("Text", rt).Fill(20, 6, 20, 6);
        var t = Txt(textRt, "", fontSize, Ink, TextAnchor.MiddleLeft);
        t.verticalOverflow = VerticalWrapMode.Overflow;

        var phRt = Rect("Placeholder", rt).Fill(20, 6, 20, 6);
        var ph = Txt(phRt, placeholder, fontSize - 2, new Color(0.35f, 0.33f, 0.45f, 0.75f),
            TextAnchor.MiddleLeft, FontStyle.Italic);

        var f = rt.gameObject.AddComponent<InputField>();
        f.textComponent = t;
        f.placeholder = ph;
        f.targetGraphic = img;
        f.characterLimit = 200;
        f.lineType = InputField.LineType.SingleLine;
        f.caretColor = Ink;
        f.customCaretColor = true;
        f.selectionColor = new Color(1f, 0.78f, 0.24f, 0.5f);
        var nav = f.navigation;
        nav.mode = Navigation.Mode.None;
        f.navigation = nav;
        rt.gameObject.SetActive(true);
        return f;
    }

    public static CanvasGroup Group(Component c)
    {
        var g = c.GetComponent<CanvasGroup>();
        return g != null ? g : c.gameObject.AddComponent<CanvasGroup>();
    }

    // ---------------- Prosedürel dokular ----------------
    static Texture2D NewTex(int w, int h)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
    }

    public static Sprite MakeRounded(int size, int radius, bool gradient)
    {
        var tex = NewTex(size, size);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            // üst açık, alt koyu
            byte shade = gradient ? (byte)Mathf.Lerp(200, 255, y / (float)(size - 1)) : (byte)255;
            for (int x = 0; x < size; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float cx = Mathf.Clamp(fx, radius, size - radius);
                float cy = Mathf.Clamp(fy, radius, size - radius);
                float d = Vector2.Distance(new Vector2(fx, fy), new Vector2(cx, cy));
                byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255);
                px[y * size + x] = new Color32(shade, shade, shade, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    public static Sprite MakeCircle(int size, bool orb)
    {
        var tex = NewTex(size, size);
        var px = new Color32[size * size];
        float c = (size - 1) / 2f, r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - c, dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d - 0.5f);
                float shade = 1f;
                if (orb)
                {
                    float k = (dy / r + 1f) * 0.5f;              // 0 alt, 1 üst
                    shade = Mathf.Lerp(0.72f, 1f, k);
                    float hl = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(dx, dy), new Vector2(0, r * 0.45f)) / (r * 0.55f));
                    shade = Mathf.Min(1f, shade + hl * 0.25f);
                }
                byte s = (byte)(shade * 255);
                px[y * size + x] = new Color32(s, s, s, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    public static Sprite MakeGlow(int size)
    {
        var tex = NewTex(size, size);
        var px = new Color32[size * size];
        float c = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - d);
                a = a * a;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    public static Texture2D MakeVerticalGradient(Color top, Color bottom)
    {
        var tex = NewTex(2, 256);
        for (int y = 0; y < 256; y++)
        {
            var c = Color.Lerp(bottom, top, y / 255f);
            tex.SetPixel(0, y, c);
            tex.SetPixel(1, y, c);
        }
        tex.Apply();
        return tex;
    }

    /// Kazanma ekranının arkasında dönen ışık hüzmeleri.
    public static Texture2D MakeSunburst(int size, int rays)
    {
        var tex = NewTex(size, size);
        var px = new Color32[size * size];
        float c = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - c, dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / c;
                float ang = Mathf.Atan2(dy, dx);
                float ray = Mathf.Clamp01(Mathf.Cos(ang * rays) * 3f - 1.2f);
                float fade = Mathf.Clamp01(1f - d) * Mathf.Clamp01(d * 4f);
                byte a = (byte)(ray * fade * 255);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    /// Çarkın üstündeki gösterge (aşağı bakan, kenarlı üçgen + üstte top).
    public static Sprite MakePointer()
    {
        int w = 80, h = 100;
        var tex = NewTex(w, h);
        var px = new Color32[w * h];
        Color fill = new Color32(232, 44, 76, 255);
        Color fillTop = new Color32(255, 92, 120, 255);
        Color edge = new Color32(255, 236, 170, 255);
        float cx = (w - 1) / 2f;
        float triTop = h - 30f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // üçgen: tepe y=0'da, taban y=triTop'ta
                float half = Mathf.Clamp01(y / triTop) * (w / 2f - 2f);
                float inTri = Mathf.Min(half - Mathf.Abs(x - cx), triTop - y + 10f);
                // üstteki top
                float dBall = Vector2.Distance(new Vector2(x, y), new Vector2(cx, h - 26f));
                float inBall = 24f - dBall;
                float inside = Mathf.Max(inTri, inBall);
                Color c = inside > 4.5f ? Color.Lerp(fill, fillTop, y / (float)h) : edge;
                c.a = Mathf.Clamp01(inside + 0.5f);
                px[y * w + x] = c;
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }
}
