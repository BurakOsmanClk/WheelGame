using System.Collections.Generic;
using UnityEngine;

/// Çark dokularını prosedürel olarak çizer.
public static class WheelRenderer
{
    public static readonly Color[] Palette =
    {
        new Color32(239, 71, 111, 255), new Color32(255, 159, 28, 255),
        new Color32(255, 209, 102, 255), new Color32(6, 214, 160, 255),
        new Color32(17, 138, 178, 255), new Color32(131, 56, 236, 255),
        new Color32(58, 134, 255, 255), new Color32(251, 86, 7, 255),
        new Color32(46, 196, 182, 255), new Color32(255, 0, 110, 255),
    };

    public static Color PaletteAt(int i)
    {
        int n = Palette.Length;
        return Palette[((i % n) + n) % n];
    }

    public static Color SegmentColor(int i, int n)
    {
        int idx = i % Palette.Length;
        // son dilim ilk dilimle aynı renk olmasın
        if (n > 1 && i == n - 1 && idx == 0) idx = 1 + (i % (Palette.Length - 1));
        return Palette[idx];
    }

    public static Texture2D NewTexture(int size)
    {
        return new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
    }

    /// Dilimler. highlight >= 0 ise o dilim parlar, diğerleri kararır.
    static Color32[] buffer; // her çizimde yeni dizi açmamak için (mobilde GC takılmasını önler)

    public static void Draw(Texture2D tex, int n, int highlight, int colorOffset = 0)
    {
        int size = tex.width;
        if (buffer == null || buffer.Length != size * size) buffer = new Color32[size * size];
        var px = buffer;
        float c = (size - 1) / 2f;
        float R = c;
        float seg = n > 0 ? 360f / n : 360f;
        Color empty = new Color32(52, 44, 84, 255);

        for (int y = 0; y < size; y++)
        {
            float dy = y - c;
            for (int x = 0; x < size; x++)
            {
                float dx = x - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > R + 1f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                float t = d / R;

                Color col;
                if (n == 0)
                {
                    col = empty;
                }
                else
                {
                    float a = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                    if (a < 0) a += 360f;
                    int i = Mathf.Min((int)(a / seg), n - 1);
                    col = SegmentColor(i + colorOffset, n + colorOffset);

                    // merkezden kenara hafif kararma
                    col *= Mathf.Lerp(1.1f, 0.82f, t);

                    // dilim ayırıcı çizgiler
                    if (n > 1)
                    {
                        float local = a - i * seg;
                        float edgePx = Mathf.Min(local, seg - local) * Mathf.Deg2Rad * d;
                        if (edgePx < 2.2f) col = Color.Lerp(new Color(1f, 0.95f, 0.8f), col, edgePx / 2.2f);
                    }

                    if (highlight >= 0)
                        col = i == highlight ? Color.Lerp(col, Color.white, 0.28f)
                                             : Color.Lerp(col, new Color(0.05f, 0.03f, 0.1f), 0.68f);
                }

                // kenarda iç gölge
                if (t > 0.9f) col = Color.Lerp(col, Color.black, (t - 0.9f) / 0.1f * 0.45f);

                col.a = Mathf.Clamp01(R - d + 0.5f);
                px[y * size + x] = col;
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
    }

    /// Altın metalik çerçeve halkası (içi boş). innerRatio: iç yarıçap / dış yarıçap.
    public static Texture2D DrawFrame(int size, float innerRatio)
    {
        var tex = NewTexture(size);
        var px = new Color32[size * size];
        float c = (size - 1) / 2f;
        float R = c;
        float rIn = R * innerRatio;
        Color gold = UIKit.Gold;
        Color dark = new Color32(120, 70, 10, 255);
        Color light = new Color32(255, 240, 180, 255);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - c, dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > R + 1f || d < rIn - 1f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                float k = (d - rIn) / (R - rIn); // 0 iç, 1 dış
                float ang = Mathf.Atan2(dy, dx);
                float sheen = 0.5f + 0.5f * Mathf.Cos(ang * 2f - 0.8f);
                Color col = Color.Lerp(gold, light, sheen * 0.55f);
                // yuvarlak profil: ortası parlak, kenarlar koyu
                float profile = 1f - Mathf.Abs(k - 0.45f) * 2f;
                col = Color.Lerp(dark, col, Mathf.Clamp01(0.35f + profile));
                if (k < 0.08f || k > 0.93f) col = Color.Lerp(col, dark, 0.7f);

                float aOut = Mathf.Clamp01(R - d + 0.5f);
                float aIn = Mathf.Clamp01(d - rIn + 0.5f);
                col.a = Mathf.Min(aOut, aIn);
                px[y * size + x] = col;
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
