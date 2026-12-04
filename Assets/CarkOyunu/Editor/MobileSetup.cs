// Unity menüsü: "Zihin Çarkı > Mobil Ayarlarını Uygula"
// Android ve iOS derlemesi için gereken ayarları tek tıkla yapar:
//  - uygulama adı, paket kimliği, sürüm
//  - dönebilen ekran (dikey + yatay)
//  - Android: IL2CPP + ARM64 (Google Play zorunluluğu)
//  - uygulama ikonu (prosedürel olarak çizilir)
//  - Build Settings'e eklenen ana sahne
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MobileSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string IconPath = "Assets/CarkOyunu/Icon/AppIcon.png";
    const string BundleId = "com.burakosmanclk.zihincarki";
    const string ProductName = "Zihin Çarkı";

    [MenuItem("Zihin Çarkı/Mobil Ayarlarını Uygula (Android + iOS)")]
    public static void Apply()
    {
        if (!EnsureScene()) return;

        // Genel
        PlayerSettings.companyName = "BurakOsmanClk";
        PlayerSettings.productName = ProductName;
        if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1")
            PlayerSettings.bundleVersion = "1.0";

        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);

        // Ekran yönü: telefonda dikey, tablette yatay da kullanılabilir
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.useAnimatedAutorotation = true;

        // Android
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;

        // iOS
        if (string.IsNullOrEmpty(PlayerSettings.iOS.buildNumber) || PlayerSettings.iOS.buildNumber == "0")
            PlayerSettings.iOS.buildNumber = "1";

        // İkon
        var icon = CreateIcon();
        if (icon != null)
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog(ProductName,
            "Mobil ayarlar uygulandı.\n\n" +
            "• Sahne: " + ScenePath + " (Build Settings'e eklendi)\n" +
            "• Paket kimliği: " + BundleId + "\n" +
            "• Ekran: dikey + yatay (otomatik döner)\n" +
            "• Android: IL2CPP, ARM64\n\n" +
            "Şimdi File > Build Profiles (Build Settings) içinden Android veya iOS'u seçip " +
            "'Switch Platform' ve ardından 'Build' yapabilirsiniz.",
            "Tamam");
    }

    /// Ana sahneyi oluşturur (yoksa) ve Build Settings'e ekler.
    static bool EnsureScene()
    {
        if (!File.Exists(ScenePath))
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("CarkOyunu").AddComponent<WheelGame>();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        return true;
    }

    /// 1024x1024 uygulama ikonu çizer: mor arka plan, altın çerçeveli renkli çark, kırmızı gösterge.
    static Texture2D CreateIcon()
    {
        const int S = 1024;
        var px = new Color[S * S];

        // arka plan (iOS ikonunda saydamlık olmamalı)
        Color top = new Color32(70, 30, 120, 255), bottom = new Color32(14, 12, 44, 255);
        for (int y = 0; y < S; y++)
        {
            Color c = Color.Lerp(bottom, top, y / (float)(S - 1));
            for (int x = 0; x < S; x++) px[y * S + x] = c;
        }

        // çerçeve ve çark
        const int frameSize = 860, wheelSize = 760;
        var frame = WheelRenderer.DrawFrame(frameSize, 0.875f);
        var wheel = WheelRenderer.NewTexture(wheelSize);
        WheelRenderer.Draw(wheel, 8, -1);
        Blend(px, S, wheel, (S - wheelSize) / 2, (S - wheelSize) / 2 - 30);
        Blend(px, S, frame, (S - frameSize) / 2, (S - frameSize) / 2 - 30);
        Object.DestroyImmediate(frame);
        Object.DestroyImmediate(wheel);

        float cx = (S - 1) / 2f, cy = (S - 1) / 2f - 30;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                // merkez göbeği
                if (d < 95)
                {
                    Color gold = Color.Lerp(new Color32(196, 128, 18, 255), new Color32(255, 214, 90, 255), (y - cy + 95) / 190f);
                    Color c = d < 62 ? (Color)new Color32(44, 26, 84, 255) : gold;
                    px[y * S + x] = Color.Lerp(px[y * S + x], c, Mathf.Clamp01(95 - d));
                }
                // üstte aşağı bakan gösterge
                float tipY = cy + frameSize / 2f - 70, baseY = tipY + 120;
                if (y >= tipY && y <= baseY)
                {
                    float half = (y - tipY) / (baseY - tipY) * 55f;
                    float inside = half - Mathf.Abs(x - cx);
                    if (inside > -1f)
                    {
                        Color red = inside > 7f ? (Color)new Color32(232, 44, 76, 255) : (Color)new Color32(255, 236, 170, 255);
                        px[y * S + x] = Color.Lerp(px[y * S + x], red, Mathf.Clamp01(inside + 1f));
                    }
                }
                px[y * S + x].a = 1f;
            }

        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
        File.WriteAllBytes(IconPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
    }

    static void Blend(Color[] dst, int dstSize, Texture2D src, int ox, int oy)
    {
        var sp = src.GetPixels();
        int w = src.width, h = src.height;
        for (int y = 0; y < h; y++)
        {
            int dy = y + oy;
            if (dy < 0 || dy >= dstSize) continue;
            for (int x = 0; x < w; x++)
            {
                int dx = x + ox;
                if (dx < 0 || dx >= dstSize) continue;
                Color s = sp[y * w + x];
                int i = dy * dstSize + dx;
                dst[i] = Color.Lerp(dst[i], s, s.a);
            }
        }
    }
}
