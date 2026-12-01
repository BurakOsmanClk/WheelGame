// =============================================================
//  ŞANS ÇARKI - Unity (tek dosya, sahne kurulumu gerektirmez)
//  Play'e basıldığında tüm UI kod ile otomatik oluşturulur.
//  - Seçenek/soru ekleme, silme
//  - Çark rastgele döner, gelen seçenek parlar ve büyük gösterilir
//  - "Devam" ile seçenek çarktan kaldırılır, oyun böyle devam eder
//  - Seçenekler PlayerPrefs ile kaydedilir
// =============================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class WheelGame : MonoBehaviour
{
    // ---------- Otomatik başlatma (boş sahnede bile çalışır) ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        if (FindAny<WheelGame>() == null)
            new GameObject("CarkOyunu").AddComponent<WheelGame>();
    }

    static T FindAny<T>() where T : Object
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindAnyObjectByType<T>();
#else
        return Object.FindObjectOfType<T>();
#endif
    }

    // ---------- Inspector ayarları ----------
    // Varsayılan içerik: DefaultTopics.cs (tartışma konuları)

    [Header("Çark etiketleri")]
    [Tooltip("Seçenek sayısı bu değerden fazlaysa çarkta metin yerine numara gösterilir.")]
    public int showTextOnWheelUpTo = 12;

    [Header("Dönüş ayarları")]
    public float spinDuration = 4.5f;
    public int minFullTurns = 4;
    public int maxFullTurns = 7;
    public bool playSounds = true;

    static readonly Color[] Palette =
    {
        new Color32(239, 71, 111, 255), new Color32(255, 159, 28, 255),
        new Color32(255, 209, 102, 255), new Color32(6, 214, 160, 255),
        new Color32(17, 138, 178, 255), new Color32(131, 56, 236, 255),
        new Color32(58, 134, 255, 255), new Color32(251, 86, 7, 255),
        new Color32(46, 196, 182, 255), new Color32(255, 0, 110, 255),
    };

    const int TexSize = 512;
    const float WheelSize = 760f;
    const string PrefsData = "CarkOyunu_Data_v2";

    [System.Serializable]
    class SaveData
    {
        public List<WheelItem> items = new List<WheelItem>();
        public List<WheelItem> removed = new List<WheelItem>();
    }

    readonly Color bgColor = new Color32(22, 27, 48, 255);
    readonly Color panelColor = new Color32(36, 43, 74, 255);
    readonly Color accent = new Color32(255, 196, 0, 255);

    // ---------- Durum ----------
    List<WheelItem> items = new List<WheelItem>();
    List<WheelItem> removed = new List<WheelItem>();
    bool spinning;
    int pendingResult = -1;

    // ---------- UI referansları ----------
    Font font;
    Sprite roundSprite, circleSprite;
    RectTransform canvasRt, wheelRect, labelRoot, listContent, resultCard;
    RawImage wheelImage;
    Texture2D wheelTex;
    InputField input;
    Button spinButton, addButton, restoreButton, clearButton, hubButton, defaultsButton;
    Text headerText, restoreText, spinText, resultText, resultCategory, resultTitle;
    GameObject resultPanel;
    readonly List<Button> rowButtons = new List<Button>();
    readonly List<Text> segmentLabels = new List<Text>();

    AudioSource audioSrc;
    AudioClip tickClip, winClip;

    // =============================================================
    void Start()
    {
        LoadFont();
        roundSprite = MakeRoundedSprite(64, 22);
        circleSprite = MakeRoundedSprite(128, 64);
        wheelTex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        EnsureCameraAndEventSystem();
        SetupAudio();
        LoadItems();
        BuildUI();
        RefreshAll();
    }

    void Update()
    {
        // Boşluk tuşu ile çevir (yazı yazarken değil)
        if (!spinning && resultPanel != null && !resultPanel.activeSelf &&
            (input == null || !input.isFocused) && SpacePressed())
            TrySpin();
    }

    // =============================================================
    //  VERİ
    // =============================================================
    void LoadItems()
    {
        items = new List<WheelItem>();
        removed = new List<WheelItem>();
        string json = PlayerPrefs.GetString(PrefsData, "");
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data != null)
                {
                    if (data.items != null) items = data.items;
                    if (data.removed != null) removed = data.removed;
                    return;
                }
            }
            catch { /* bozuk kayıt: varsayılana dön */ }
        }
        items.AddRange(DefaultTopics.All);
    }

    void Save()
    {
        var data = new SaveData { items = items, removed = removed };
        PlayerPrefs.SetString(PrefsData, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    void LoadDefaults()
    {
        if (spinning) return;
        items = new List<WheelItem>(DefaultTopics.All);
        removed = new List<WheelItem>();
        Save();
        RefreshAll();
    }

    void AddItemFromInput()
    {
        if (spinning) return;
        string t = input.text.Trim().Replace("\n", " ");
        if (t.Length == 0) return;
        items.Add(new WheelItem("Eklenen", "", t));
        input.text = "";
        Save();
        RefreshAll();
        input.ActivateInputField();
    }

    void RemoveItemAt(int i)
    {
        if (spinning || i < 0 || i >= items.Count) return;
        items.RemoveAt(i);
        Save();
        RefreshAll();
    }

    void RestoreRemoved()
    {
        if (spinning || removed.Count == 0) return;
        items.AddRange(removed);
        removed.Clear();
        Save();
        RefreshAll();
    }

    void ClearAll()
    {
        if (spinning) return;
        items.Clear();
        removed.Clear();
        Save();
        RefreshAll();
    }

    // =============================================================
    //  ÇEVİRME
    // =============================================================
    void TrySpin()
    {
        if (spinning || items.Count == 0) return;
        StartCoroutine(SpinRoutine());
    }

    IEnumerator SpinRoutine()
    {
        spinning = true;
        SetInteractable(false);

        int n = items.Count;
        float seg = 360f / n;
        int target = Random.Range(0, n);
        float targetAngle = target * seg + Random.Range(0.15f, 0.85f) * seg;

        float start = wheelRect.localEulerAngles.z;
        float diff = Mathf.Repeat(targetAngle - Mathf.Repeat(start, 360f), 360f);
        float end = start + diff + 360f * Random.Range(minFullTurns, maxFullTurns + 1);

        int lastIdx = IndexAt(start, n);
        float t = 0f;
        while (t < spinDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / spinDuration);
            float eased = 1f - Mathf.Pow(1f - k, 4f); // ease-out
            float ang = Mathf.Lerp(start, end, eased);
            wheelRect.localEulerAngles = new Vector3(0, 0, ang);
            int idx = IndexAt(ang, n);
            if (idx != lastIdx) { lastIdx = idx; PlaySound(tickClip, 0.35f); }
            yield return null;
        }
        wheelRect.localEulerAngles = new Vector3(0, 0, end);

        int result = IndexAt(end, n);
        pendingResult = result;
        PlaySound(winClip, 0.6f);

        // Seçilen dilim öne çıkar (yanıp söner)
        for (int i = 0; i < 6; i++)
        {
            DrawWheel(i % 2 == 0 ? result : -1);
            yield return new WaitForSeconds(0.18f);
        }
        DrawWheel(result);

        // Sonuç kartı
        var it = items[result];
        resultCategory.text = "★  " + (string.IsNullOrEmpty(it.category) ? "ÇARKTAN ÇIKAN" : it.category) + "  ★";
        resultTitle.text = it.title ?? "";
        resultText.text = it.text;
        resultPanel.SetActive(true);
        resultPanel.transform.SetAsLastSibling();
        StartCoroutine(PopIn(resultCard));
    }

    // Pointer üstte; çark z ekseninde (saat yönü tersine) döner.
    // Saat yönünde açı ölçüsüyle, pointer altındaki yerel açı = z açısı.
    static int IndexAt(float zAngle, int n)
    {
        float a = Mathf.Repeat(zAngle, 360f);
        return Mathf.Min((int)(a / (360f / n)), n - 1);
    }

    void OnResultContinue(bool removeFromWheel)
    {
        if (pendingResult >= 0 && pendingResult < items.Count && removeFromWheel)
        {
            removed.Add(items[pendingResult]);
            items.RemoveAt(pendingResult);
            Save();
        }
        pendingResult = -1;
        resultPanel.SetActive(false);
        spinning = false;
        RefreshAll();
    }

    IEnumerator PopIn(RectTransform rt)
    {
        float t = 0f, d = 0.35f;
        while (t < d)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / d);
            // back-out easing
            float s = 1.70158f;
            float e = 1f + (s + 1f) * Mathf.Pow(k - 1f, 3) + s * Mathf.Pow(k - 1f, 2);
            rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, e);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    // =============================================================
    //  YENİLEME
    // =============================================================
    void RefreshAll()
    {
        DrawWheel(-1);
        RebuildList();
        headerText.text = "Seçenekler (" + items.Count + ")";
        restoreText.text = "Çıkanları Geri Getir (" + removed.Count + ")";
        spinText.text = items.Count == 0 ? "Seçenek ekle!" : "ÇEVİR";
        SetInteractable(!spinning);
    }

    void SetInteractable(bool on)
    {
        spinButton.interactable = on && items.Count > 0;
        hubButton.interactable = on && items.Count > 0;
        addButton.interactable = on;
        input.interactable = on;
        restoreButton.interactable = on && removed.Count > 0;
        clearButton.interactable = on && (items.Count > 0 || removed.Count > 0);
        defaultsButton.interactable = on;
        foreach (var b in rowButtons) if (b) b.interactable = on;
    }

    // ---------- Çark çizimi (prosedürel doku) ----------
    void DrawWheel(int highlight)
    {
        int n = items.Count;
        var px = new Color32[TexSize * TexSize];
        float c = (TexSize - 1) / 2f;
        float rOuter = c;
        float rRing = c - 14f;
        float seg = n > 0 ? 360f / n : 360f;
        Color ring = new Color32(255, 214, 90, 255);
        Color ringDark = new Color32(180, 120, 20, 255);

        for (int y = 0; y < TexSize; y++)
        {
            float dy = y - c;
            for (int x = 0; x < TexSize; x++)
            {
                float dx = x - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > rOuter + 1f) { px[y * TexSize + x] = new Color32(0, 0, 0, 0); continue; }

                Color col;
                if (d > rRing)
                {
                    float k = (d - rRing) / (rOuter - rRing);
                    col = Color.Lerp(ring, ringDark, Mathf.Abs(k - 0.5f) * 2f);
                }
                else if (n == 0)
                {
                    col = new Color32(70, 78, 110, 255);
                }
                else
                {
                    float a = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                    if (a < 0) a += 360f;
                    int i = Mathf.Min((int)(a / seg), n - 1);
                    col = SegmentColor(i, n);
                    // hafif radyal gölge
                    col = Color.Lerp(col, col * 0.75f, Mathf.Clamp01(d / rRing) * 0.5f);

                    if (n > 1)
                    {
                        float local = a - i * seg;
                        float edgePx = Mathf.Min(local, seg - local) * Mathf.Deg2Rad * d;
                        if (edgePx < 2f) col = Color.Lerp(Color.white, col, edgePx / 2f);
                    }
                    if (highlight >= 0)
                        col = i == highlight ? Color.Lerp(col, Color.white, 0.3f)
                                             : Color.Lerp(col, Color.black, 0.65f);
                    col.a = 1f;
                }
                col.a = Mathf.Clamp01(rOuter - d + 0.5f);
                px[y * TexSize + x] = col;
            }
        }
        wheelTex.SetPixels32(px);
        wheelTex.Apply();
        wheelImage.texture = wheelTex;

        RebuildLabels(highlight);
    }

    static Color SegmentColor(int i, int n)
    {
        int idx = i % Palette.Length;
        // son dilim ilk dilimle aynı renk olmasın
        if (n > 1 && i == n - 1 && idx == 0) idx = 1 + (i % (Palette.Length - 1));
        return Palette[idx];
    }

    void RebuildLabels(int highlight)
    {
        int n = items.Count;
        // dilim etiketleri yalnızca sayı değiştiğinde yeniden oluşturulur
        if (segmentLabels.Count != n)
        {
            foreach (Transform ch in labelRoot) Destroy(ch.gameObject);
            segmentLabels.Clear();
            for (int i = 0; i < n; i++)
            {
                var rt = NewRect("Etiket" + i, labelRoot);
                var t = AddText(rt, "", 30, TextAnchor.MiddleCenter, Color.white);
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 10;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Truncate;
                t.raycastTarget = false;
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0, 0, 0, 0.7f);
                o.effectDistance = new Vector2(2, -2);
                segmentLabels.Add(t);
            }
        }
        if (n == 0) return;

        float seg = 360f / n;
        float radius = WheelSize / 2f;
        float r0 = radius * 0.58f;
        float width = radius * 0.62f;
        float height = Mathf.Min(90f, 2f * Mathf.PI * r0 / n * 0.9f);
        int maxSize = n <= 6 ? 34 : n <= 10 ? 28 : n <= 16 ? 22 : 16;

        for (int i = 0; i < n; i++)
        {
            float mid = (i + 0.5f) * seg;
            float rad = mid * Mathf.Deg2Rad;
            var t = segmentLabels[i];
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * r0;
            rt.localEulerAngles = new Vector3(0, 0, 90f - mid);
            bool numbers = n > showTextOnWheelUpTo;
            t.text = numbers ? (i + 1).ToString() : items[i].Label;
            int size = numbers ? Mathf.Clamp(Mathf.RoundToInt(height * 0.8f), 12, 40) : maxSize;
            t.resizeTextMaxSize = size;
            t.fontSize = size;
            t.color = (highlight < 0 || highlight == i) ? Color.white : new Color(1, 1, 1, 0.3f);
        }
    }

    // ---------- Liste ----------
    void RebuildList()
    {
        foreach (Transform ch in listContent) Destroy(ch.gameObject);
        rowButtons.Clear();

        if (items.Count == 0)
        {
            var rt = NewRect("Bos", listContent);
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 80;
            AddText(rt, "Henüz seçenek yok. Yukarıdan ekleyin.", 26, TextAnchor.MiddleCenter,
                new Color(1, 1, 1, 0.5f));
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            int index = i;
            var row = NewRect("Satir" + i, listContent);
            var img = AddImage(row, new Color(1, 1, 1, 0.07f), roundSprite);
            img.raycastTarget = false;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 78;

            var dot = NewRect("Renk", row);
            SetRect(dot, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(22, 22));
            AddImage(dot, SegmentColor(i, items.Count), circleSprite);

            var txtRt = NewRect("Yazi", row);
            Stretch(txtRt, new Vector2(50, 4), new Vector2(-80, -4));
            var t = AddText(txtRt, (i + 1) + ".  " + items[i].Label, 24, TextAnchor.MiddleLeft, Color.white);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = 24;

            var del = MakeButton(row, "X", new Color32(220, 60, 80, 255), () => RemoveItemAt(index), out _);
            var drt = (RectTransform)del.transform;
            SetRect(drt, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-38, 0), new Vector2(52, 46));
            rowButtons.Add(del);
        }
    }

    // =============================================================
    //  UI KURULUMU
    // =============================================================
    void BuildUI()
    {
        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        canvasRt = (RectTransform)canvasGo.transform;

        // Arka plan
        var bg = NewRect("ArkaPlan", canvasRt);
        Stretch(bg, Vector2.zero, Vector2.zero);
        AddImage(bg, bgColor, null).raycastTarget = false;

        // Başlık
        var title = NewRect("Baslik", canvasRt);
        SetRect(title, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-380, -62), new Vector2(900, 90));
        var tt = AddText(title, "ŞANS ÇARKI", 64, TextAnchor.MiddleCenter, accent);
        tt.fontStyle = FontStyle.Bold;

        BuildWheel();
        BuildSidePanel();
        BuildResultPanel();
    }

    void BuildWheel()
    {
        Vector2 center = new Vector2(-380, -20);

        // gölge
        var shadow = NewRect("CarkGolge", canvasRt);
        SetRect(shadow, Vector2.one * 0.5f, Vector2.one * 0.5f, center + new Vector2(8, -12), Vector2.one * (WheelSize + 10));
        AddImage(shadow, new Color(0, 0, 0, 0.35f), circleSprite).raycastTarget = false;

        wheelRect = NewRect("Cark", canvasRt);
        SetRect(wheelRect, Vector2.one * 0.5f, Vector2.one * 0.5f, center, Vector2.one * WheelSize);
        wheelImage = wheelRect.gameObject.AddComponent<RawImage>();
        wheelImage.raycastTarget = false;

        labelRoot = NewRect("Etiketler", wheelRect);
        Stretch(labelRoot, Vector2.zero, Vector2.zero);

        // merkez (tıklanabilir)
        var hub = NewRect("Merkez", canvasRt);
        SetRect(hub, Vector2.one * 0.5f, Vector2.one * 0.5f, center, Vector2.one * 130);
        var hubImg = AddImage(hub, Color.white, circleSprite);
        hubButton = hub.gameObject.AddComponent<Button>();
        hubButton.targetGraphic = hubImg;
        hubButton.onClick.AddListener(TrySpin);
        var hubInner = NewRect("Ic", hub);
        Stretch(hubInner, new Vector2(10, 10), new Vector2(-10, -10));
        AddImage(hubInner, new Color32(40, 46, 80, 255), circleSprite).raycastTarget = false;
        var ht = AddText(hubInner, "ÇEVİR", 26, TextAnchor.MiddleCenter, accent);
        ht.fontStyle = FontStyle.Bold;

        // gösterge (üstte, aşağı bakan üçgen)
        var ptr = NewRect("Gosterge", canvasRt);
        SetRect(ptr, Vector2.one * 0.5f, Vector2.one * 0.5f, center + new Vector2(0, WheelSize / 2f + 6), new Vector2(70, 84));
        var pImg = ptr.gameObject.AddComponent<Image>();
        pImg.sprite = MakeTriangleSprite();
        pImg.raycastTarget = false;

        // çevir butonu
        spinButton = MakeButton(canvasRt, "ÇEVİR", accent, TrySpin, out spinText);
        SetRect((RectTransform)spinButton.transform, Vector2.one * 0.5f, Vector2.one * 0.5f,
            new Vector2(center.x, -480), new Vector2(360, 86));
        spinText.color = new Color32(30, 30, 40, 255);
        spinText.fontSize = 40;
        spinText.fontStyle = FontStyle.Bold;
    }

    void BuildSidePanel()
    {
        var panel = NewRect("Panel", canvasRt);
        SetRect(panel, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(530, -20), new Vector2(720, 960));
        AddImage(panel, panelColor, roundSprite);

        var head = NewRect("PanelBaslik", panel);
        SetRect(head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -50), new Vector2(-60, 60));
        headerText = AddText(head, "Seçenekler", 38, TextAnchor.MiddleLeft, Color.white);
        headerText.fontStyle = FontStyle.Bold;

        // giriş satırı
        var inRt = NewRect("Giris", panel);
        SetRect(inRt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(-85, -125), new Vector2(-230, 66));
        input = MakeInputField(inRt, "Yeni soru / seçenek yaz...");
        input.onEndEdit.AddListener(_ => { if (EnterPressed()) AddItemFromInput(); });

        addButton = MakeButton(panel, "+ Ekle", new Color32(6, 190, 140, 255), AddItemFromInput, out var at);
        SetRect((RectTransform)addButton.transform, new Vector2(1, 1), new Vector2(1, 1),
            new Vector2(-105, -125), new Vector2(150, 66));
        at.fontStyle = FontStyle.Bold;

        // kaydırılabilir liste
        var scrollRt = NewRect("Liste", panel);
        SetRect(scrollRt, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, -15), Vector2.zero);
        scrollRt.offsetMin = new Vector2(30, 120);
        scrollRt.offsetMax = new Vector2(-30, -175);
        AddImage(scrollRt, new Color(0, 0, 0, 0.18f), roundSprite);
        var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 35f;

        var viewport = NewRect("Viewport", scrollRt);
        Stretch(viewport, new Vector2(8, 8), new Vector2(-8, -8));
        viewport.gameObject.AddComponent<RectMask2D>();

        listContent = NewRect("Icerik", viewport);
        listContent.anchorMin = new Vector2(0, 1);
        listContent.anchorMax = new Vector2(1, 1);
        listContent.pivot = new Vector2(0.5f, 1);
        listContent.anchoredPosition = Vector2.zero;
        listContent.sizeDelta = Vector2.zero;
        var vlg = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8;
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.childControlHeight = true;
        vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = true;
        listContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = listContent;

        // alt butonlar
        restoreButton = MakeButton(panel, "Çıkanları Geri Getir", new Color32(58, 134, 255, 255), RestoreRemoved, out restoreText);
        SetRect((RectTransform)restoreButton.transform, new Vector2(0, 0), new Vector2(0, 0),
            new Vector2(30 + 140, 60), new Vector2(280, 70));

        defaultsButton = MakeButton(panel, "Konuları Yükle", new Color32(131, 56, 236, 255), LoadDefaults, out _);
        SetRect((RectTransform)defaultsButton.transform, new Vector2(0, 0), new Vector2(0, 0),
            new Vector2(30 + 280 + 10 + 105, 60), new Vector2(210, 70));

        clearButton = MakeButton(panel, "Hepsini Sil", new Color32(200, 55, 75, 255), ClearAll, out _);
        SetRect((RectTransform)clearButton.transform, new Vector2(1, 0), new Vector2(1, 0),
            new Vector2(-30 - 75, 60), new Vector2(150, 70));
    }

    void BuildResultPanel()
    {
        var overlay = NewRect("SonucPaneli", canvasRt);
        Stretch(overlay, Vector2.zero, Vector2.zero);
        AddImage(overlay, new Color(0, 0, 0, 0.55f), null); // arkadaki tıklamaları engeller
        resultPanel = overlay.gameObject;

        resultCard = NewRect("Kart", overlay);
        SetRect(resultCard, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(0, 0), new Vector2(1240, 720));
        AddImage(resultCard, accent, roundSprite);
        var inner = NewRect("Ic", resultCard);
        Stretch(inner, new Vector2(8, 8), new Vector2(-8, -8));
        AddImage(inner, new Color32(30, 36, 64, 255), roundSprite);

        var lbl = NewRect("Etiket", inner);
        SetRect(lbl, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -55), new Vector2(-40, 60));
        resultCategory = AddText(lbl, "", 30, TextAnchor.MiddleCenter, accent);
        resultCategory.fontStyle = FontStyle.Bold;

        var ttl = NewRect("Baslik", inner);
        SetRect(ttl, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -120), new Vector2(-80, 64));
        resultTitle = AddText(ttl, "", 46, TextAnchor.MiddleCenter, Color.white);
        resultTitle.fontStyle = FontStyle.Bold;
        resultTitle.resizeTextForBestFit = true;
        resultTitle.resizeTextMinSize = 20;
        resultTitle.resizeTextMaxSize = 46;

        var res = NewRect("Sonuc", inner);
        Stretch(res, new Vector2(50, 130), new Vector2(-50, -160));
        resultText = AddText(res, "", 44, TextAnchor.MiddleCenter, Color.white);
        resultText.horizontalOverflow = HorizontalWrapMode.Wrap;
        resultText.verticalOverflow = VerticalWrapMode.Truncate;
        resultText.resizeTextForBestFit = true;
        resultText.resizeTextMinSize = 18;
        resultText.resizeTextMaxSize = 52;

        var cont = MakeButton(inner, "Devam (çarktan kaldır)", new Color32(6, 190, 140, 255),
            () => OnResultContinue(true), out var ct);
        SetRect((RectTransform)cont.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0),
            new Vector2(-150, 70), new Vector2(460, 80));
        ct.fontStyle = FontStyle.Bold;

        var keep = MakeButton(inner, "Çarkta Kalsın", new Color32(90, 98, 130, 255),
            () => OnResultContinue(false), out _);
        SetRect((RectTransform)keep.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0),
            new Vector2(240, 70), new Vector2(280, 80));

        resultPanel.SetActive(false);
    }

    // =============================================================
    //  UI YARDIMCILARI
    // =============================================================
    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void SetRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt, Vector2 offMin, Vector2 offMax)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = offMin;
        rt.offsetMax = offMax;
    }

    Image AddImage(RectTransform rt, Color c, Sprite sprite)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = sprite == roundSprite ? Image.Type.Sliced : Image.Type.Simple;
        }
        return img;
    }

    Text AddText(RectTransform rt, string s, int size, TextAnchor anchor, Color c)
    {
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = s;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = c;
        t.raycastTarget = false;
        t.supportRichText = false;
        return t;
    }

    Button MakeButton(Transform parent, string label, Color color, UnityAction onClick, out Text labelText)
    {
        var rt = NewRect("Buton_" + label, parent);
        var img = AddImage(rt, color, roundSprite);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        b.colors = cb;
        b.onClick.AddListener(onClick);

        var trt = NewRect("Yazi", rt);
        Stretch(trt, new Vector2(8, 4), new Vector2(-8, -4));
        labelText = AddText(trt, label, 28, TextAnchor.MiddleCenter, Color.white);
        labelText.resizeTextForBestFit = true;
        labelText.resizeTextMinSize = 12;
        labelText.resizeTextMaxSize = 30;
        return b;
    }

    InputField MakeInputField(RectTransform rt, string placeholder)
    {
        rt.gameObject.SetActive(false);
        var img = AddImage(rt, Color.white, roundSprite);

        var textRt = NewRect("Text", rt);
        Stretch(textRt, new Vector2(18, 6), new Vector2(-18, -6));
        var t = AddText(textRt, "", 28, TextAnchor.MiddleLeft, new Color32(25, 25, 35, 255));

        var phRt = NewRect("Placeholder", rt);
        Stretch(phRt, new Vector2(18, 6), new Vector2(-18, -6));
        var ph = AddText(phRt, placeholder, 26, TextAnchor.MiddleLeft, new Color(0.4f, 0.4f, 0.45f, 0.8f));
        ph.fontStyle = FontStyle.Italic;

        var f = rt.gameObject.AddComponent<InputField>();
        f.textComponent = t;
        f.placeholder = ph;
        f.targetGraphic = img;
        f.characterLimit = 80;
        f.lineType = InputField.LineType.SingleLine;
        rt.gameObject.SetActive(true);
        return f;
    }

    void LoadFont()
    {
        try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { font = null; }
        if (font == null)
            try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { font = null; }
        if (font == null)
            font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Segoe UI", "Helvetica", "DejaVu Sans" }, 32);
    }

    static Sprite MakeRoundedSprite(int size, int radius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float cx = Mathf.Clamp(fx, radius, size - radius);
                float cy = Mathf.Clamp(fy, radius, size - radius);
                float d = Vector2.Distance(new Vector2(fx, fy), new Vector2(cx, cy));
                byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    static Sprite MakeTriangleSprite()
    {
        int w = 70, h = 84;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[w * h];
        Color fill = new Color32(235, 50, 70, 255);
        Color edge = Color.white;
        float cx = (w - 1) / 2f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float half = (y / (float)(h - 1)) * (w / 2f); // tepe aşağıda
                float inside = half - Mathf.Abs(x - cx);
                Color c = inside > 5f ? fill : edge;
                c.a = Mathf.Clamp01(inside + 0.5f);
                px[y * w + x] = c;
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    void EnsureCameraAndEventSystem()
    {
        if (Camera.main == null && FindAny<Camera>() == null)
        {
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bgColor;
        }

        if (FindAny<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }
    }

    // ---------- Giriş (eski ve yeni Input System uyumlu) ----------
    static bool EnterPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) return true;
#endif
        return false;
    }

    static bool SpacePressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Space)) return true;
#endif
        return false;
    }

    // ---------- Ses (prosedürel, dosya gerekmez) ----------
    void SetupAudio()
    {
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        const int rate = 44100;

        int tn = (int)(rate * 0.035f);
        var td = new float[tn];
        for (int i = 0; i < tn; i++)
        {
            float t = i / (float)rate;
            td[i] = Mathf.Sin(2 * Mathf.PI * 1800 * t) * Mathf.Exp(-t * 120f);
        }
        tickClip = AudioClip.Create("tik", tn, 1, rate, false);
        tickClip.SetData(td, 0);

        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        float noteLen = 0.12f;
        int wn = (int)(rate * (noteLen * notes.Length + 0.3f));
        var wd = new float[wn];
        for (int n = 0; n < notes.Length; n++)
        {
            int startS = (int)(n * noteLen * rate);
            for (int i = startS; i < wn; i++)
            {
                float t = (i - startS) / (float)rate;
                wd[i] += 0.3f * Mathf.Sin(2 * Mathf.PI * notes[n] * t) * Mathf.Exp(-t * 6f);
            }
        }
        winClip = AudioClip.Create("kazan", wn, 1, rate, false);
        winClip.SetData(wd, 0);
    }

    void PlaySound(AudioClip clip, float vol)
    {
        if (playSounds && clip != null) audioSrc.PlayOneShot(clip, vol);
    }
}
