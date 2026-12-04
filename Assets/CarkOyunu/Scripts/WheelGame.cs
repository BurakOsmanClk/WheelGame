// =============================================================
//  ZİHİN ÇARKI - Unity
//  Play'e basıldığında tüm arayüz kod ile otomatik oluşturulur,
//  sahneye hiçbir şey eklemek gerekmez.
//
//  Akış: Başlangıç ekranı -> çark seçimi -> çevir -> çıkan konu
//  öne çıkar -> "Tartışıldı" ile çarktan kaldırılır -> devam.
// =============================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class WheelGame : MonoBehaviour
{
    // ---------- Otomatik başlatma ----------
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

    // ---------- Inspector ----------
    [Header("Dönüş")]
    public float spinDuration = 5f;
    public int minFullTurns = 5;
    public int maxFullTurns = 8;

    [Header("Çark etiketleri")]
    [Tooltip("Seçenek sayısı bu değerden fazlaysa çarkta metin yerine numara gösterilir.")]
    public int showTextOnWheelUpTo = 12;

    [Header("Ses / Titreşim")]
    public bool playSounds = true;
    [Tooltip("Mobilde konu çıkınca telefon titresin.")]
    public bool vibrate = true;

    // ---------- Tema ----------
    static readonly Color BgTop = new Color32(52, 22, 92, 255);
    static readonly Color BgBottom = new Color32(8, 10, 32, 255);
    static readonly Color PanelFill = new Color32(30, 24, 62, 235);
    static readonly Color PanelBorder = new Color(1f, 0.78f, 0.24f, 0.35f);
    static readonly Color Green = new Color32(16, 185, 129, 255);
    static readonly Color Blue = new Color32(59, 130, 246, 255);
    static readonly Color Purple = new Color32(139, 92, 246, 255);
    static readonly Color Red = new Color32(225, 29, 72, 255);
    static readonly Color Gray = new Color32(88, 86, 120, 255);
    static readonly Color BulbOn = new Color32(255, 247, 200, 255);
    static readonly Color BulbOff = new Color32(150, 90, 20, 255);

    const float FrameInner = 0.875f;
    const int WheelTexSize = 512;

    // Ekran yönüne göre değişen ölçüler (dikey: telefon, yatay: tablet/PC)
    bool portrait;
    float frameDisplay = 770f;
    float wheelDisplay = 680f;

    static bool IsPortraitScreen() { return Screen.height > Screen.width; }

    void ApplyLayoutSizes()
    {
        frameDisplay = portrait ? 860f : 770f;
        wheelDisplay = frameDisplay * 0.883f;
    }

    // ---------- Durum ----------
    WheelLibrary lib;
    WheelSet current;
    bool spinning;
    int pendingResult = -1;
    int bulbMode;          // 0 bekleme, 1 dönüş, 2 kazanma
    float bulbTimer, pointerKick;

    // ---------- Genel UI ----------
    RectTransform canvasRt, safeRoot;
    CanvasGroup menuCg, gameCg;

    // Menü
    RectTransform cardGrid, menuWheelRt;
    readonly List<Texture2D> cardTextures = new List<Texture2D>();

    // Oyun ekranı
    Text gameTitle, remainingText, headerText, restoreText, emptyWheelText;
    RectTransform wheelRect, labelRoot, listContent, pointerRt;
    RawImage wheelImage;
    Texture2D wheelTex;
    InputField input;
    Button spinButton, hubButton, addButton, restoreButton, clearButton, defaultsButton, backButton;
    readonly List<Button> rowButtons = new List<Button>();
    readonly List<Text> segmentLabels = new List<Text>();
    readonly List<Image> bulbs = new List<Image>();

    // Sonuç kartı
    GameObject resultPanel;
    RectTransform resultCard, sunburstRt;
    Image resultChip;
    Text resultChipText, resultTitle, resultText, resultPrimaryText, resultSecondaryText;
    Image resultPrimaryImg, resultSecondaryImg;
    Action onResultPrimary, onResultSecondary;
    Confetti confetti;

    // Diyalog
    GameObject dialog;
    RectTransform dialogCard;
    Text dialogTitle, dialogMsg, dialogYesText;
    Image dialogYesImg;
    InputField dialogInput;
    bool dialogWithInput;
    Action<string> dialogAction;

    // Ses
    AudioSource audioSrc;
    AudioClip tickClip, winClip, clickClip;

    // =============================================================
    void Start()
    {
        // Mobil: akıcı animasyon, ekran kararmasın, dönebilen ekran
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        if (Application.isMobilePlatform)
        {
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }
        portrait = IsPortraitScreen();
        ApplyLayoutSizes();

        UIKit.Init();
        lib = WheelLibrary.Load();
        wheelTex = WheelRenderer.NewTexture(WheelTexSize);

        EnsureCameraAndEventSystem();
        SetupAudio();
        BuildUI();

        RebuildMenu();
        menuCg.gameObject.SetActive(true);
        menuCg.alpha = 1f;
        gameCg.gameObject.SetActive(false);
    }

    void Update()
    {
        if (menuCg == null) return; // arayüz henüz kurulmadı
        float dt = Time.unscaledDeltaTime;
        bool overlayOpen = resultPanel.activeSelf || dialog.activeSelf;

        // Telefon döndürülünce arayüzü yeni yöne göre yeniden kur
        if (IsPortraitScreen() != portrait && !spinning && !overlayOpen && !input.isFocused)
        {
            RebuildForOrientation();
            return;
        }
        bool inGame = gameCg.gameObject.activeSelf && gameCg.interactable;

        // Menüdeki dekoratif çark yavaşça döner
        if (menuCg.gameObject.activeSelf)
            menuWheelRt.localEulerAngles = new Vector3(0, 0, Time.unscaledTime * 6f);

        // Kazanma ekranındaki ışık hüzmeleri
        if (resultPanel.activeSelf)
            sunburstRt.localEulerAngles = new Vector3(0, 0, -Time.unscaledTime * 12f);

        if (inGame)
        {
            UpdateBulbs(dt);
            pointerKick = Mathf.Lerp(pointerKick, 0f, 1f - Mathf.Exp(-14f * dt));
            pointerRt.localEulerAngles = new Vector3(0, 0, pointerKick);
        }

        // Tıklanan buton seçili kalmasın (Boşluk/Enter onu tekrar tetiklemesin)
        var es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject != null &&
            es.currentSelectedGameObject.GetComponent<Button>() != null)
            es.SetSelectedGameObject(null);

        // Klavye
        bool typing = input.isFocused || dialogInput.isFocused;
        // Esc / Android geri tuşu
        if (KeyPressed(Key.Escape))
        {
            if (dialog.activeSelf) dialog.SetActive(false);
            else if (resultPanel.activeSelf || spinning) { }
            else if (inGame) BackToMenu();
            else if (Application.platform == RuntimePlatform.Android)
                ShowDialog("Çıkış", "Oyundan çıkmak istiyor musun?", false, "Çık", Red, _ => Application.Quit());
        }
        if (inGame && !overlayOpen && !typing && !spinning && KeyPressed(Key.Space))
            TrySpin();
    }

    // =============================================================
    //  EKRAN GEÇİŞLERİ
    // =============================================================
    void OpenWheel(WheelSet w)
    {
        current = w;
        wheelRect.localEulerAngles = Vector3.zero;
        input.text = "";
        RefreshGame();
        SwitchScreen(true);
    }

    void BackToMenu()
    {
        if (spinning) return;
        RebuildMenu();
        SwitchScreen(false);
    }

    Coroutine menuFade, gameFade;

    void SwitchScreen(bool game)
    {
        if (menuFade != null) StopCoroutine(menuFade);
        if (gameFade != null) StopCoroutine(gameFade);
        menuFade = StartCoroutine(Fade(menuCg, !game));
        gameFade = StartCoroutine(Fade(gameCg, game));
    }

    /// Ekran yönü değişince tüm arayüzü yeni yerleşimle yeniden kurar; açık çark ve dönüş açısı korunur.
    void RebuildForOrientation()
    {
        bool wasInGame = gameCg.gameObject.activeSelf && gameCg.interactable && current != null;
        float rotation = wheelRect != null ? wheelRect.localEulerAngles.z : 0f;
        if (menuFade != null) StopCoroutine(menuFade);
        if (gameFade != null) StopCoroutine(gameFade);
        menuFade = gameFade = null;

        Destroy(canvasRt.gameObject);
        bulbs.Clear();
        segmentLabels.Clear();
        rowButtons.Clear();

        portrait = IsPortraitScreen();
        ApplyLayoutSizes();
        BuildUI();
        RebuildMenu();

        menuCg.gameObject.SetActive(!wasInGame);
        menuCg.alpha = 1f;
        gameCg.gameObject.SetActive(wasInGame);
        gameCg.alpha = 1f;
        gameCg.interactable = gameCg.blocksRaycasts = wasInGame;
        if (wasInGame)
        {
            RefreshGame();
            wheelRect.localEulerAngles = new Vector3(0, 0, rotation);
        }
    }

    IEnumerator Fade(CanvasGroup cg, bool show)
    {
        if (show)
        {
            cg.gameObject.SetActive(true);
            cg.alpha = 0f;
        }
        cg.interactable = show;
        cg.blocksRaycasts = show;
        float from = cg.alpha, to = show ? 1f : 0f, t = 0f, d = 0.3f;
        var rt = (RectTransform)cg.transform;
        while (t < d)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / d);
            cg.alpha = Mathf.Lerp(from, to, k);
            float s = show ? Mathf.Lerp(1.04f, 1f, k) : Mathf.Lerp(1f, 0.97f, k);
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        cg.alpha = to;
        rt.localScale = Vector3.one;
        if (!show) cg.gameObject.SetActive(false);
    }

    IEnumerator PopIn(RectTransform rt)
    {
        float t = 0f, d = 0.4f;
        while (t < d)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / d);
            const float s = 1.70158f; // back-out
            float e = 1f + (s + 1f) * Mathf.Pow(k - 1f, 3) + s * Mathf.Pow(k - 1f, 2);
            rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, e);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    // =============================================================
    //  VERİ İŞLEMLERİ
    // =============================================================
    void AddItemFromInput()
    {
        if (spinning || current == null) return;
        string t = input.text.Trim().Replace("\n", " ");
        if (t.Length == 0) return;
        current.items.Add(new WheelItem(current.custom ? current.name : "Eklenen", "", t));
        input.text = "";
        lib.Save();
        RefreshGame();
        input.ActivateInputField();
        PlaySound(clickClip, 0.5f);
    }

    void RemoveItemAt(int i)
    {
        if (spinning || i < 0 || i >= current.items.Count) return;
        current.items.RemoveAt(i);
        lib.Save();
        RefreshGame();
    }

    void RestoreRemoved()
    {
        if (spinning || current.removed.Count == 0) return;
        current.items.AddRange(current.removed);
        current.removed.Clear();
        lib.Save();
        RefreshGame();
    }

    void ResetToDefaults()
    {
        if (spinning || current.custom) return;
        ShowDialog("Konuları Yükle", "\"" + current.name + "\" çarkı başlangıç konularıyla yeniden doldurulsun mu?\nEklediğiniz seçenekler silinir.",
            false, "Yükle", Purple, _ =>
            {
                current.items = WheelLibrary.DefaultItemsFor(current);
                current.removed.Clear();
                lib.Save();
                RefreshGame();
            });
    }

    void ClearAll()
    {
        if (spinning) return;
        ShowDialog("Hepsini Sil", "Bu çarktaki tüm seçenekler silinsin mi?", false, "Sil", Red, _ =>
        {
            current.items.Clear();
            current.removed.Clear();
            lib.Save();
            RefreshGame();
        });
    }

    // =============================================================
    //  ÇEVİRME
    // =============================================================
    void TrySpin()
    {
        if (spinning || current == null || current.items.Count == 0) return;
        StartCoroutine(SpinRoutine());
    }

    IEnumerator SpinRoutine()
    {
        spinning = true;
        bulbMode = 1;
        SetInteractable(false);

        int n = current.items.Count;
        float seg = 360f / n;
        int target = Random.Range(0, n);
        float targetAngle = target * seg + Random.Range(0.15f, 0.85f) * seg;

        float start = wheelRect.localEulerAngles.z;
        float diff = Mathf.Repeat(targetAngle - Mathf.Repeat(start, 360f), 360f);
        float end = start + diff + 360f * Random.Range(minFullTurns, maxFullTurns + 1);

        // kısa geri çekilme (anticipation)
        float back = 0f;
        while (back < 0.18f)
        {
            back += Time.deltaTime;
            wheelRect.localEulerAngles = new Vector3(0, 0, start - Mathf.Sin(Mathf.Clamp01(back / 0.18f) * Mathf.PI) * 6f);
            yield return null;
        }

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
            if (idx != lastIdx)
            {
                lastIdx = idx;
                pointerKick = 22f;
                PlaySound(tickClip, 0.3f);
            }
            yield return null;
        }
        wheelRect.localEulerAngles = new Vector3(0, 0, end);

        int result = IndexAt(end, n);
        pendingResult = result;
        bulbMode = 2;
        PlaySound(winClip, 0.6f);
#if UNITY_ANDROID || UNITY_IOS
        if (vibrate) Handheld.Vibrate();
#endif

        // seçilen dilim yanıp söner
        for (int i = 0; i < 6; i++)
        {
            DrawWheel(i % 2 == 0 ? result : -1);
            yield return new WaitForSeconds(0.16f);
        }
        DrawWheel(result);
        yield return new WaitForSeconds(0.25f);

        var it = current.items[result];
        Color chipCol = WheelRenderer.SegmentColor(result, n);
        ShowResultCard(
            string.IsNullOrEmpty(it.category) ? "ÇARKTAN ÇIKAN" : it.category, chipCol,
            it.title ?? "", it.text,
            "Tartışıldı  •  Çarktan Çıkar", Green, () => ResolveResult(true),
            "Çarkta Kalsın", Gray, () => ResolveResult(false));
        confetti.Burst(140, WheelRenderer.Palette);
    }

    /// Gösterge üstte; çark z ekseninde döner. Saat yönünde ölçülen yerel açı = z açısı.
    static int IndexAt(float zAngle, int n)
    {
        float a = Mathf.Repeat(zAngle, 360f);
        return Mathf.Min((int)(a / (360f / n)), n - 1);
    }

    void ResolveResult(bool remove)
    {
        if (remove && pendingResult >= 0 && pendingResult < current.items.Count)
        {
            current.removed.Add(current.items[pendingResult]);
            current.items.RemoveAt(pendingResult);
            lib.Save();
        }
        pendingResult = -1;
        HideResult();
        spinning = false;
        bulbMode = 0;
        RefreshGame();

        if (remove && current.items.Count == 0 && current.Total > 0)
            ShowComplete();
    }

    void ShowComplete()
    {
        ShowResultCard("ÇARK TAMAMLANDI", UIKit.Gold, "Tebrikler!",
            "\"" + current.name + "\" çarkındaki tüm konular tartışıldı.",
            "Baştan Başla", Green, () => { HideResult(); RestoreRemoved(); },
            "Menüye Dön", Gray, () => { HideResult(); BackToMenu(); });
        confetti.Burst(220, WheelRenderer.Palette);
        PlaySound(winClip, 0.7f);
    }

    // =============================================================
    //  YENİLEME
    // =============================================================
    void RefreshGame()
    {
        if (current == null) return;
        DrawWheel(-1);
        RebuildList();
        gameTitle.text = current.name;
        remainingText.text = "Kalan  " + current.items.Count + " / " + current.Total;
        headerText.text = "Seçenekler (" + current.items.Count + ")";
        restoreText.text = "Geri Getir (" + current.removed.Count + ")";
        emptyWheelText.gameObject.SetActive(current.items.Count == 0);
        defaultsButton.gameObject.SetActive(!current.custom);
        SetInteractable(!spinning);
    }

    void SetInteractable(bool on)
    {
        bool has = current != null && current.items.Count > 0;
        spinButton.interactable = on && has;
        hubButton.interactable = on && has;
        addButton.interactable = on;
        input.interactable = on;
        backButton.interactable = on;
        restoreButton.interactable = on && current != null && current.removed.Count > 0;
        clearButton.interactable = on && current != null && current.Total > 0;
        defaultsButton.interactable = on;
        foreach (var b in rowButtons) if (b) b.interactable = on;
    }

    void UpdateBulbs(float dt)
    {
        bulbTimer += dt;
        int count = bulbs.Count;
        for (int i = 0; i < count; i++)
        {
            bool on;
            if (bulbMode == 1) on = (i + (int)(bulbTimer * 16f)) % 4 == 0;
            else if (bulbMode == 2) on = (int)(bulbTimer * 6f) % 2 == 0;
            else on = (i + (int)(bulbTimer * 1.6f)) % 2 == 0;
            bulbs[i].color = on ? BulbOn : BulbOff;
        }
    }

    void DrawWheel(int highlight)
    {
        int n = current != null ? current.items.Count : 0;
        WheelRenderer.Draw(wheelTex, n, highlight);
        wheelImage.texture = wheelTex;
        RebuildLabels(highlight);
    }

    void RebuildLabels(int highlight)
    {
        int n = current.items.Count;
        if (segmentLabels.Count != n)
        {
            foreach (Transform ch in labelRoot) Destroy(ch.gameObject);
            segmentLabels.Clear();
            for (int i = 0; i < n; i++)
            {
                var rt = UIKit.Rect("Etiket" + i, labelRoot);
                var t = UIKit.Txt(rt, "", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.AddOutline(t, new Color(0, 0, 0, 0.55f), 1.5f);
                segmentLabels.Add(t);
            }
        }
        if (n == 0) return;

        float seg = 360f / n;
        float radius = wheelDisplay / 2f;
        bool numbers = n > showTextOnWheelUpTo;
        float r0 = numbers ? radius * 0.8f : radius * 0.58f;
        float arc = 2f * Mathf.PI * r0 / n;
        int textMax = n <= 6 ? 32 : n <= 10 ? 26 : 22;

        for (int i = 0; i < n; i++)
        {
            float mid = (i + 0.5f) * seg;
            float rad = mid * Mathf.Deg2Rad;
            var t = segmentLabels[i];
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * r0;
            if (numbers)
            {
                // numara dik durur, üstü dışa bakar
                float h = Mathf.Clamp(arc * 0.9f, 14f, 60f);
                rt.sizeDelta = new Vector2(h * 1.6f, h);
                rt.localEulerAngles = new Vector3(0, 0, -mid);
                t.text = (i + 1).ToString();
                t.BestFit(10, Mathf.Clamp(Mathf.RoundToInt(h * 0.85f), 10, 40));
            }
            else
            {
                // metin merkezden dışa doğru okunur
                rt.sizeDelta = new Vector2(radius * 0.6f, Mathf.Min(90f, arc * 0.9f));
                rt.localEulerAngles = new Vector3(0, 0, 90f - mid);
                t.text = current.items[i].Label;
                t.BestFit(10, textMax);
            }
            t.color = (highlight < 0 || highlight == i) ? Color.white : new Color(1, 1, 1, 0.28f);
        }
    }

    void RebuildList()
    {
        foreach (Transform ch in listContent) Destroy(ch.gameObject);
        rowButtons.Clear();
        int n = current.items.Count;

        if (n == 0)
        {
            var rt = UIKit.Rect("Bos", listContent);
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 120;
            UIKit.Txt(rt, "Henüz seçenek yok.\nYukarıdaki kutudan ekleyin.", 26, new Color(1, 1, 1, 0.5f));
            return;
        }

        for (int i = 0; i < n; i++)
        {
            int index = i;
            var row = UIKit.Rect("Satir" + i, listContent);
            UIKit.Img(row, new Color(1, 1, 1, 0.06f), UIKit.Rounded);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 76;

            var chip = UIKit.Rect("Numara", row).Place(new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(48, 48));
            UIKit.Img(chip, WheelRenderer.SegmentColor(i, n), UIKit.Orb);
            UIKit.AddShadow(UIKit.Txt(UIKit.Rect("N", chip).Fill(), (i + 1).ToString(), 22, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold).BestFit(10, 22), 1.5f, 0.6f);

            var txtRt = UIKit.Rect("Yazi", row).Fill(74, 4, 72, 4);
            UIKit.Txt(txtRt, current.items[i].Label, 23, Color.white, TextAnchor.MiddleLeft).BestFit(13, 23);

            var del = UIKit.Btn(row, "X", new Color32(190, 40, 70, 255), () => RemoveItemAt(index), 24);
            ((RectTransform)del.transform).Place(new Vector2(1, 0.5f), new Vector2(-36, 0), new Vector2(48, 48));
            rowButtons.Add(del);
        }
    }

    // =============================================================
    //  MENÜ
    // =============================================================
    void RebuildMenu()
    {
        foreach (Transform ch in cardGrid) Destroy(ch.gameObject);
        foreach (var tex in cardTextures) if (tex) Destroy(tex);
        cardTextures.Clear();

        foreach (var w in lib.wheels) BuildWheelCard(w);
        BuildNewWheelCard();
    }

    void BuildWheelCard(WheelSet w)
    {
        Color accent = WheelRenderer.PaletteAt(w.colorIndex);
        var card = UIKit.Rect("Kart_" + w.name, cardGrid);
        var bg = UIKit.AddShadow(UIKit.Img(card, Color.Lerp(PanelFill, accent, 0.18f), UIKit.RoundedGrad, true), 8f, 0.45f);
        var btn = card.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
        btn.onClick.AddListener(() => { PlaySound(clickClip, 0.5f); OpenWheel(w); });
        card.gameObject.AddComponent<HoverScale>().hoverScale = 1.04f;

        // üst renk şeridi
        var strip = UIKit.Rect("Serit", card);
        strip.anchorMin = new Vector2(0, 1); strip.anchorMax = new Vector2(1, 1);
        strip.pivot = new Vector2(0.5f, 1); strip.sizeDelta = new Vector2(-40, 6); strip.anchoredPosition = new Vector2(0, -8);
        UIKit.Img(strip, accent, UIKit.Pill);

        // mini çark
        var glow = UIKit.Rect("Isik", card).Place(new Vector2(0, 0.5f), new Vector2(92, -4), new Vector2(200, 200));
        UIKit.Img(glow, new Color(accent.r, accent.g, accent.b, 0.35f), UIKit.Glow);
        var ring = UIKit.Rect("Halka", card).Place(new Vector2(0, 0.5f), new Vector2(92, -4), new Vector2(138, 138));
        UIKit.Img(ring, UIKit.Gold, UIKit.Circle);
        var mini = UIKit.Rect("MiniCark", card).Place(new Vector2(0, 0.5f), new Vector2(92, -4), new Vector2(128, 128));
        var tex = WheelRenderer.NewTexture(128);
        WheelRenderer.Draw(tex, Mathf.Clamp(w.Total, 3, 10), -1, w.colorIndex);
        cardTextures.Add(tex);
        var raw = mini.gameObject.AddComponent<RawImage>();
        raw.texture = tex;
        raw.raycastTarget = false;
        var dot = UIKit.Rect("Merkez", mini).Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
        UIKit.Img(dot, UIKit.Gold, UIKit.Orb);

        // ad
        var nameRt = UIKit.Rect("Ad", card).Fill(176, 96, w.custom ? 70 : 20, 24);
        UIKit.AddShadow(UIKit.Txt(nameRt, w.name, 30, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold).BestFit(16, 30), 2f, 0.4f);

        // bilgi
        var infoRt = UIKit.Rect("Bilgi", card).Fill(176, 56, 20, 118);
        string info = w.Total == 0 ? "Boş çark - seçenek ekle"
            : w.items.Count == 0 ? "Tamamlandı  •  " + w.Total + " konu"
            : w.items.Count + " / " + w.Total + " konu kaldı";
        UIKit.Txt(infoRt, info, 22, new Color(1, 1, 1, 0.72f), TextAnchor.MiddleLeft).BestFit(12, 22);

        // ilerleme çubuğu
        var barBg = UIKit.Rect("Cubuk", card).Fill(176, 30, 28, 163);
        UIKit.Img(barBg, new Color(0, 0, 0, 0.35f), UIKit.Pill);
        float ratio = w.Total == 0 ? 0f : w.items.Count / (float)w.Total;
        if (ratio > 0f)
        {
            var bar = UIKit.Rect("Dolu", barBg);
            bar.anchorMin = Vector2.zero; bar.anchorMax = new Vector2(ratio, 1f);
            bar.offsetMin = Vector2.zero; bar.offsetMax = Vector2.zero;
            UIKit.Img(bar, accent, UIKit.Pill);
        }

        // özel çarkı silme
        if (w.custom)
        {
            var del = UIKit.Btn(card, "X", new Color32(190, 40, 70, 255), () =>
                ShowDialog("Çarkı Sil", "\"" + w.name + "\" çarkı silinsin mi?", false, "Sil", Red, _ =>
                {
                    lib.wheels.Remove(w);
                    lib.Save();
                    RebuildMenu();
                }), 22);
            ((RectTransform)del.transform).Place(new Vector2(1, 1), new Vector2(-38, -40), new Vector2(44, 44));
        }
    }

    void BuildNewWheelCard()
    {
        var card = UIKit.Rect("Kart_Yeni", cardGrid);
        var bg = UIKit.Img(card, new Color(1f, 0.78f, 0.24f, 0.35f), UIKit.RoundedGrad, true);
        var btn = card.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
        btn.onClick.AddListener(() =>
        {
            PlaySound(clickClip, 0.5f);
            ShowDialog("Yeni Çark", "", true, "Oluştur", Green, wheelName =>
            {
                var w = lib.AddCustom(wheelName);
                OpenWheel(w);
            });
        });
        card.gameObject.AddComponent<HoverScale>().hoverScale = 1.04f;

        var inner = UIKit.Rect("Ic", card).Fill(3, 3, 3, 3);
        UIKit.Img(inner, new Color(0.1f, 0.07f, 0.22f, 0.92f), UIKit.Rounded);

        var plus = UIKit.Rect("Arti", card).Place(new Vector2(0.5f, 0.5f), new Vector2(0, 26), new Vector2(84, 84));
        UIKit.Img(plus, UIKit.Gold, UIKit.Orb);
        UIKit.Txt(UIKit.Rect("P", plus).Fill(0, 6, 0, 0), "+", 64, UIKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);

        var lbl = UIKit.Rect("Yazi", card).Fill(10, 18, 10, 150);
        UIKit.Txt(lbl, "Yeni Çark Oluştur", 26, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
    }

    // =============================================================
    //  ARAYÜZ KURULUMU
    // =============================================================
    void BuildUI()
    {
        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        canvasGo.layer = 5;
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        // Expand: her en-boy oranında (telefon, tablet, PC) tüm içerik ekrana sığar
        scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvasGo.AddComponent<GraphicRaycaster>();
        canvasRt = (RectTransform)canvasGo.transform;

        // Arka plan: gradyan + ışık lekeleri + süzülen parçacıklar
        var bg = UIKit.Rect("ArkaPlan", canvasRt).Fill();
        var bgRaw = bg.gameObject.AddComponent<RawImage>();
        bgRaw.texture = UIKit.MakeVerticalGradient(BgTop, BgBottom);
        bgRaw.raycastTarget = false;

        var glowA = UIKit.Rect("IsikA", canvasRt).Place(new Vector2(0.5f, 0.5f),
            portrait ? new Vector2(-260, 560) : new Vector2(-520, 260), new Vector2(1300, 1300));
        UIKit.Img(glowA, new Color(0.65f, 0.25f, 1f, 0.22f), UIKit.Glow);
        var glowB = UIKit.Rect("IsikB", canvasRt).Place(new Vector2(0.5f, 0.5f),
            portrait ? new Vector2(300, -620) : new Vector2(620, -320), new Vector2(1200, 1200));
        UIKit.Img(glowB, new Color(1f, 0.3f, 0.5f, 0.14f), UIKit.Glow);

        var particles = UIKit.Rect("Parcaciklar", canvasRt).Fill();
        particles.gameObject.AddComponent<FloatingParticles>();

        // Ekranlar çentik / alt çubuk dışındaki güvenli alanda durur
        safeRoot = UIKit.Rect("GuvenliAlan", canvasRt).Fill();
        safeRoot.gameObject.AddComponent<SafeArea>();

        BuildMenuScreen();
        BuildGameScreen();
        BuildResultPanel();
        BuildDialog();
    }

    void BuildMenuScreen()
    {
        var screen = UIKit.Rect("MenuEkrani", safeRoot).Fill();
        menuCg = UIKit.Group(screen);

        // dekoratif dev çark
        menuWheelRt = UIKit.Rect("DekorCark", screen).Place(new Vector2(0.5f, 0.5f), new Vector2(0, -60),
            Vector2.one * (portrait ? 1900f : 1500f));
        var deco = menuWheelRt.gameObject.AddComponent<RawImage>();
        var decoTex = WheelRenderer.NewTexture(512);
        WheelRenderer.Draw(decoTex, 16, -1);
        deco.texture = decoTex;
        deco.color = new Color(1, 1, 1, 0.06f);
        deco.raycastTarget = false;

        // başlık
        var titleGlow = UIKit.Rect("BaslikIsik", screen).Place(new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(1100, 300));
        UIKit.Img(titleGlow, new Color(1f, 0.75f, 0.2f, 0.18f), UIKit.Glow);

        var title = UIKit.Rect("Baslik", screen).Place(new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(1200, 120));
        var tt = UIKit.Txt(title, "ZİHİN ÇARKI", 96, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddOutline(tt, new Color(0.45f, 0.2f, 0f, 0.9f), 3f);
        UIKit.AddShadow(tt, 8f, 0.6f);

        var sub = UIKit.Rect("AltBaslik", screen).Place(new Vector2(0.5f, 1), new Vector2(0, -192), new Vector2(1200, 50));
        UIKit.Txt(sub, "TARTIŞMA  •  ZİHİN FIRTINASI", 30, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);

        var choose = UIKit.Rect("Sec", screen).Place(new Vector2(0.5f, 1), new Vector2(0, -262), new Vector2(600, 44));
        UIKit.Img(choose, new Color(1, 1, 1, 0.08f), UIKit.Pill);
        UIKit.Txt(choose, "Bir çark seç", 26, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);

        // kart ızgarası (kaydırılabilir)
        var scrollRt = portrait ? UIKit.Rect("KartListesi", screen).Fill(20, 20, 20, 300)
                                : UIKit.Rect("KartListesi", screen).Fill(60, 80, 60, 300);
        UIKit.Img(scrollRt, new Color(0, 0, 0, 0), null, true); // boş alanda da kaydırılabilsin
        var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 40f;

        var viewport = UIKit.Rect("Viewport", scrollRt).Fill();
        viewport.gameObject.AddComponent<RectMask2D>();

        cardGrid = UIKit.Rect("Kartlar", viewport);
        cardGrid.anchorMin = new Vector2(0, 1);
        cardGrid.anchorMax = new Vector2(1, 1);
        cardGrid.pivot = new Vector2(0.5f, 1);
        cardGrid.anchoredPosition = Vector2.zero;
        cardGrid.sizeDelta = Vector2.zero;
        var grid = cardGrid.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = portrait ? new Vector2(490, 220) : new Vector2(390, 205);
        grid.spacing = new Vector2(26, 26);
        grid.padding = new RectOffset(12, 12, 14, 24);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = portrait ? 2 : 4;
        grid.childAlignment = TextAnchor.UpperCenter;
        cardGrid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = cardGrid;

        if (!portrait && !Application.isMobilePlatform)
        {
            var foot = UIKit.Rect("Ipucu", screen).Place(new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1200, 40));
            UIKit.Txt(foot, "Boşluk: Çevir   •   Esc: Menüye dön", 22, new Color(1, 1, 1, 0.45f));
        }
    }

    void BuildGameScreen()
    {
        var screen = UIKit.Rect("OyunEkrani", safeRoot).Fill();
        gameCg = UIKit.Group(screen);

        // --- üst çubuk ---
        backButton = UIKit.Btn(screen, "<  Menü", Gray, () => { PlaySound(clickClip, 0.5f); BackToMenu(); }, 28);
        if (portrait)
            ((RectTransform)backButton.transform).Place(new Vector2(0, 1), new Vector2(115, -62), new Vector2(190, 70));
        else
            ((RectTransform)backButton.transform).Place(new Vector2(0, 1), new Vector2(130, -60), new Vector2(200, 66));

        var title = portrait
            ? UIKit.Rect("CarkAdi", screen).Place(new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1000, 70))
            : UIKit.Rect("CarkAdi", screen).Place(new Vector2(0.5f, 1), new Vector2(-400, -60), new Vector2(900, 80));
        gameTitle = UIKit.Txt(title, "", 48, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).BestFit(20, 48);
        UIKit.AddOutline(gameTitle, new Color(0.45f, 0.2f, 0f, 0.8f), 2f);
        UIKit.AddShadow(gameTitle, 5f, 0.5f);

        var remain = portrait
            ? UIKit.Rect("Kalan", screen).Place(new Vector2(1, 1), new Vector2(-165, -62), new Vector2(290, 62))
            : UIKit.Rect("Kalan", screen).Place(new Vector2(1, 1), new Vector2(-190, -60), new Vector2(300, 62));
        UIKit.Img(remain, new Color(0, 0, 0, 0.35f), UIKit.Pill);
        remainingText = UIKit.Txt(remain, "", 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

        BuildWheel(screen);
        BuildSidePanel(screen);
    }

    void BuildWheel(RectTransform screen)
    {
        // Tüm çark parçaları tek bir alanın içinde, merkeze göre yerleşir
        var area = portrait
            ? UIKit.Rect("CarkAlani", screen).Place(new Vector2(0.5f, 1), new Vector2(0, -280 - frameDisplay / 2f), Vector2.one * frameDisplay)
            : UIKit.Rect("CarkAlani", screen).Place(new Vector2(0.5f, 0.5f), new Vector2(-400, -25), Vector2.one * frameDisplay);
        Vector2 mid = new Vector2(0.5f, 0.5f);

        var glow = UIKit.Rect("CarkIsik", area).Place(mid, Vector2.zero, Vector2.one * (frameDisplay + 420));
        UIKit.Img(glow, new Color(1f, 0.7f, 0.25f, 0.22f), UIKit.Glow);

        var shadow = UIKit.Rect("CarkGolge", area).Place(mid, new Vector2(0, -18), Vector2.one * (frameDisplay + 10));
        UIKit.Img(shadow, new Color(0, 0, 0, 0.5f), UIKit.Circle);

        wheelRect = UIKit.Rect("Cark", area).Place(mid, Vector2.zero, Vector2.one * wheelDisplay);
        wheelImage = wheelRect.gameObject.AddComponent<RawImage>();
        wheelImage.raycastTarget = false;
        labelRoot = UIKit.Rect("Etiketler", wheelRect).Fill();

        var frame = UIKit.Rect("Cerceve", area).Place(mid, Vector2.zero, Vector2.one * frameDisplay);
        var frameRaw = frame.gameObject.AddComponent<RawImage>();
        frameRaw.texture = WheelRenderer.DrawFrame(512, FrameInner);
        frameRaw.raycastTarget = false;

        // ampuller
        float bulbR = frameDisplay / 2f * (1f + FrameInner) / 2f;
        float bulbSize = frameDisplay * 0.026f;
        const int bulbCount = 24;
        for (int i = 0; i < bulbCount; i++)
        {
            float a = i * Mathf.PI * 2f / bulbCount;
            Vector2 p = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * bulbR;
            var b = UIKit.Rect("Ampul" + i, area).Place(mid, p, Vector2.one * bulbSize);
            bulbs.Add(UIKit.Img(b, BulbOn, UIKit.Orb));
        }

        var empty = UIKit.Rect("BosCark", area).Place(mid, new Vector2(0, frameDisplay * 0.22f), new Vector2(460, 90));
        emptyWheelText = UIKit.Txt(empty, "Aşağıdaki panelden\nseçenek ekleyin", 30, new Color(1, 1, 1, 0.75f),
            TextAnchor.MiddleCenter, FontStyle.Bold);
        if (!portrait) emptyWheelText.text = "Sağdaki panelden\nseçenek ekleyin";

        // gösterge
        pointerRt = UIKit.Rect("Gosterge", area);
        pointerRt.anchorMin = pointerRt.anchorMax = mid;
        pointerRt.pivot = new Vector2(0.5f, 0.75f); // topun etrafında sallanır
        pointerRt.sizeDelta = new Vector2(76, 96);
        pointerRt.anchoredPosition = new Vector2(0, frameDisplay / 2f - 2f);
        var pImg = pointerRt.gameObject.AddComponent<Image>();
        pImg.sprite = UIKit.MakePointer();
        pImg.raycastTarget = false;
        UIKit.AddShadow(pImg, 6f, 0.5f);

        // merkez düğmesi
        var hub = UIKit.Rect("Merkez", area).Place(mid, Vector2.zero, Vector2.one * (frameDisplay * 0.195f));
        var hubImg = UIKit.AddShadow(UIKit.Img(hub, UIKit.Gold, UIKit.Orb, true), 6f, 0.5f);
        hubButton = hub.gameObject.AddComponent<Button>();
        hubButton.targetGraphic = hubImg;
        var hnav = hubButton.navigation; hnav.mode = Navigation.Mode.None; hubButton.navigation = hnav;
        hubButton.onClick.AddListener(TrySpin);
        hub.gameObject.AddComponent<HoverScale>().hoverScale = 1.08f;
        var hubInner = UIKit.Rect("Ic", hub).Fill(12, 12, 12, 12);
        UIKit.Img(hubInner, new Color32(44, 26, 84, 255), UIKit.Orb);
        UIKit.AddShadow(UIKit.Txt(UIKit.Rect("Yazi", hubInner).Fill(), "ÇEVİR", 28, UIKit.Gold,
            TextAnchor.MiddleCenter, FontStyle.Bold), 2f, 0.6f);

        // büyük çevir butonu
        spinButton = UIKit.Btn(screen, "ÇEVİR", UIKit.Gold, TrySpin, out _, 44, UIKit.Ink);
        if (portrait)
            ((RectTransform)spinButton.transform).Place(new Vector2(0.5f, 1), new Vector2(0, -280 - frameDisplay - 80), new Vector2(500, 104));
        else
            ((RectTransform)spinButton.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(-400, -475), new Vector2(420, 92));
    }

    void BuildSidePanel(RectTransform screen)
    {
        var outer = portrait
            ? UIKit.Rect("Panel", screen).Fill(24, 20, 24, 280 + frameDisplay + 160)
            : UIKit.Rect("Panel", screen).Place(new Vector2(0.5f, 0.5f), new Vector2(545, -50), new Vector2(720, 880));
        var panel = UIKit.Panel(outer, PanelFill, PanelBorder);

        var head = UIKit.Rect("PanelBaslik", panel);
        head.anchorMin = new Vector2(0, 1); head.anchorMax = new Vector2(1, 1);
        head.pivot = new Vector2(0.5f, 0.5f); head.sizeDelta = new Vector2(-60, 60); head.anchoredPosition = new Vector2(0, -48);
        headerText = UIKit.Txt(head, "Seçenekler", 36, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);

        // giriş satırı
        var inRt = UIKit.Rect("Giris", panel);
        inRt.anchorMin = new Vector2(0, 1); inRt.anchorMax = new Vector2(1, 1);
        inRt.pivot = new Vector2(0.5f, 0.5f); inRt.sizeDelta = new Vector2(-230, 66); inRt.anchoredPosition = new Vector2(-85, -122);
        input = UIKit.MakeInput(inRt, "Yeni soru / seçenek yaz...");
        input.onEndEdit.AddListener(_ => { if (Submitted(input)) AddItemFromInput(); });

        addButton = UIKit.Btn(panel, "+ Ekle", Green, AddItemFromInput, 30);
        ((RectTransform)addButton.transform).Place(new Vector2(1, 1), new Vector2(-104, -122), new Vector2(150, 66));

        // liste
        var scrollRt = UIKit.Rect("Liste", panel).Fill(28, 118, 28, 172);
        UIKit.Img(scrollRt, new Color(0, 0, 0, 0.22f), UIKit.Rounded, true);
        var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        var viewport = UIKit.Rect("Viewport", scrollRt).Fill(8, 8, 8, 8);
        viewport.gameObject.AddComponent<RectMask2D>();
        listContent = UIKit.Rect("Icerik", viewport);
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

        // alt butonlar (iç genişlik ~654)
        restoreButton = UIKit.Btn(panel, "Geri Getir", Blue, RestoreRemoved, out restoreText, 26);
        ((RectTransform)restoreButton.transform).Place(new Vector2(0, 0), new Vector2(28 + 120, 58), new Vector2(240, 70));

        defaultsButton = UIKit.Btn(panel, "Konuları Yükle", Purple, ResetToDefaults, 26);
        ((RectTransform)defaultsButton.transform).Place(new Vector2(0, 0), new Vector2(28 + 240 + 12 + 115, 58), new Vector2(230, 70));

        clearButton = UIKit.Btn(panel, "Hepsini Sil", Red, ClearAll, 26);
        ((RectTransform)clearButton.transform).Place(new Vector2(1, 0), new Vector2(-28 - 74, 58), new Vector2(148, 70));
    }

    void BuildResultPanel()
    {
        var overlay = UIKit.Rect("SonucPaneli", canvasRt).Fill();
        UIKit.Img(overlay, new Color(0.02f, 0.01f, 0.06f, 0.78f), null, true);
        resultPanel = overlay.gameObject;

        sunburstRt = UIKit.Rect("Huzme", overlay).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (portrait ? 2400f : 1700f));
        var sb = sunburstRt.gameObject.AddComponent<RawImage>();
        sb.texture = UIKit.MakeSunburst(512, 14);
        sb.color = new Color(1f, 0.8f, 0.3f, 0.16f);
        sb.raycastTarget = false;

        resultCard = UIKit.Rect("Kart", overlay).Place(new Vector2(0.5f, 0.5f), Vector2.zero,
            portrait ? new Vector2(1000, 1200) : new Vector2(1240, 700));
        var inner = UIKit.Panel(resultCard, new Color32(34, 24, 70, 255), UIKit.Gold, 5f);

        var chipRt = UIKit.Rect("Kategori", inner).Place(new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(620, 58));
        resultChip = UIKit.AddShadow(UIKit.Img(chipRt, UIKit.Gold, UIKit.Pill), 4f, 0.4f);
        resultChipText = UIKit.Txt(chipRt, "", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).BestFit(12, 26);
        UIKit.AddShadow(resultChipText, 2f, 0.5f);

        var ttl = UIKit.Rect("Baslik", inner).Place(new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(portrait ? 900 : 1120, 70));
        resultTitle = UIKit.Txt(ttl, "", 50, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).BestFit(20, 50);
        UIKit.AddShadow(resultTitle, 3f, 0.5f);

        var res = UIKit.Rect("Sonuc", inner).Fill(60, portrait ? 270 : 140, 60, 195);
        resultText = UIKit.Txt(res, "", 44, Color.white, TextAnchor.MiddleCenter).BestFit(18, 50);
        UIKit.AddShadow(resultText, 2f, 0.4f);

        var p = UIKit.Btn(inner, "", Green, () => { if (onResultPrimary != null) onResultPrimary(); }, out resultPrimaryText, 32);
        if (portrait) ((RectTransform)p.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 175), new Vector2(860, 100));
        else ((RectTransform)p.transform).Place(new Vector2(0.5f, 0), new Vector2(-170, 72), new Vector2(560, 88));
        resultPrimaryImg = (Image)p.targetGraphic;

        var s = UIKit.Btn(inner, "", Gray, () => { if (onResultSecondary != null) onResultSecondary(); }, out resultSecondaryText, 28);
        if (portrait) ((RectTransform)s.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 65), new Vector2(860, 90));
        else ((RectTransform)s.transform).Place(new Vector2(0.5f, 0), new Vector2(300, 72), new Vector2(340, 88));
        resultSecondaryImg = (Image)s.targetGraphic;

        // konfeti kartın önünde
        var confRt = UIKit.Rect("Konfeti", overlay).Place(new Vector2(0.5f, 0.5f), new Vector2(0, -60), Vector2.zero);
        confetti = confRt.gameObject.AddComponent<Confetti>();

        resultPanel.SetActive(false);
    }

    void ShowResultCard(string chip, Color chipColor, string title, string body,
        string primary, Color primaryColor, Action onPrimary,
        string secondary, Color secondaryColor, Action onSecondary)
    {
        resultChip.color = chipColor;
        resultChipText.text = chip;
        resultTitle.text = title;
        resultTitle.gameObject.SetActive(!string.IsNullOrEmpty(title));
        resultText.text = body;
        // başlık yoksa metin yukarı doğru genişler
        resultText.rectTransform.offsetMax = new Vector2(-60, string.IsNullOrEmpty(title) ? -120 : -195);
        resultPrimaryText.text = primary;
        resultPrimaryImg.color = primaryColor;
        resultSecondaryText.text = secondary;
        resultSecondaryImg.color = secondaryColor;
        onResultPrimary = onPrimary;
        onResultSecondary = onSecondary;

        resultPanel.SetActive(true);
        resultPanel.transform.SetAsLastSibling();
        StartCoroutine(PopIn(resultCard));
    }

    void HideResult()
    {
        confetti.Clear();
        resultPanel.SetActive(false);
    }

    void BuildDialog()
    {
        var overlay = UIKit.Rect("Diyalog", canvasRt).Fill();
        UIKit.Img(overlay, new Color(0.02f, 0.01f, 0.06f, 0.7f), null, true);
        dialog = overlay.gameObject;

        dialogCard = UIKit.Rect("Kart", overlay).Place(new Vector2(0.5f, 0.5f), Vector2.zero,
            portrait ? new Vector2(960, 440) : new Vector2(820, 400));
        var inner = UIKit.Panel(dialogCard, new Color32(34, 24, 70, 255), UIKit.Gold, 4f);

        var t = UIKit.Rect("Baslik", inner).Place(new Vector2(0.5f, 1), new Vector2(0, -58), new Vector2(740, 60));
        dialogTitle = UIKit.Txt(t, "", 40, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);

        var m = UIKit.Rect("Mesaj", inner).Fill(50, 130, 50, 100);
        dialogMsg = UIKit.Txt(m, "", 28, Color.white).BestFit(14, 28);

        var inRt = UIKit.Rect("Giris", inner).Place(new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(680, 72));
        dialogInput = UIKit.MakeInput(inRt, "Çark adı...", 30);
        dialogInput.characterLimit = 40;
        dialogInput.onEndEdit.AddListener(_ => { if (Submitted(dialogInput)) DialogYes(); });

        var yes = UIKit.Btn(inner, "Tamam", Green, DialogYes, out dialogYesText, 30);
        ((RectTransform)yes.transform).Place(new Vector2(0.5f, 0), new Vector2(-140, 66), new Vector2(260, 80));
        dialogYesImg = (Image)yes.targetGraphic;

        var no = UIKit.Btn(inner, "Vazgeç", Gray, () => dialog.SetActive(false), 30);
        ((RectTransform)no.transform).Place(new Vector2(0.5f, 0), new Vector2(140, 66), new Vector2(260, 80));

        dialog.SetActive(false);
    }

    void ShowDialog(string title, string message, bool withInput, string yesLabel, Color yesColor, Action<string> onYes)
    {
        dialogTitle.text = title;
        dialogMsg.text = message;
        dialogMsg.gameObject.SetActive(!withInput);
        dialogInput.gameObject.SetActive(withInput);
        dialogInput.text = "";
        dialogWithInput = withInput;
        dialogYesText.text = yesLabel;
        dialogYesImg.color = yesColor;
        dialogAction = onYes;
        dialog.SetActive(true);
        dialog.transform.SetAsLastSibling();
        StartCoroutine(PopIn(dialogCard));
        if (withInput) dialogInput.ActivateInputField();
    }

    void DialogYes()
    {
        if (!dialog.activeSelf) return;
        string v = dialogInput.text.Trim();
        if (dialogWithInput && v.Length == 0) return;
        dialog.SetActive(false);
        PlaySound(clickClip, 0.5f);
        if (dialogAction != null) dialogAction(v);
    }

    // =============================================================
    //  SİSTEM
    // =============================================================
    void EnsureCameraAndEventSystem()
    {
        if (Camera.main == null && FindAny<Camera>() == null)
        {
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgBottom;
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

    enum Key { Enter, Space, Escape }

    /// Yazı kutusu onaylandı mı? PC'de Enter, mobilde klavyedeki "Bitti/Tamam" tuşu.
    static bool Submitted(InputField f)
    {
        if (KeyPressed(Key.Enter)) return true;
        var k = f.touchScreenKeyboard;
        return TouchScreenKeyboard.isSupported && k != null && k.status == TouchScreenKeyboard.Status.Done;
    }

    /// Eski Input Manager ve yeni Input System ile uyumlu tuş kontrolü.
    static bool KeyPressed(Key k)
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            if (k == Key.Enter && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) return true;
            if (k == Key.Space && kb.spaceKey.wasPressedThisFrame) return true;
            if (k == Key.Escape && kb.escapeKey.wasPressedThisFrame) return true;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (k == Key.Enter && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) return true;
        if (k == Key.Space && Input.GetKeyDown(KeyCode.Space)) return true;
        if (k == Key.Escape && Input.GetKeyDown(KeyCode.Escape)) return true;
#endif
        return false;
    }

    // ---------- Ses (prosedürel) ----------
    void SetupAudio()
    {
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        const int rate = 44100;

        tickClip = MakeClip("tik", rate, 0.035f, t => Mathf.Sin(2 * Mathf.PI * 1800 * t) * Mathf.Exp(-t * 120f));
        clickClip = MakeClip("tik2", rate, 0.06f, t => 0.6f * Mathf.Sin(2 * Mathf.PI * 900 * t) * Mathf.Exp(-t * 60f));

        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        const float noteLen = 0.11f;
        winClip = MakeClip("kazan", rate, noteLen * notes.Length + 0.5f, t =>
        {
            float v = 0f;
            for (int n = 0; n < notes.Length; n++)
            {
                float tt = t - n * noteLen;
                if (tt < 0) break;
                v += 0.28f * (Mathf.Sin(2 * Mathf.PI * notes[n] * tt) + 0.3f * Mathf.Sin(4 * Mathf.PI * notes[n] * tt))
                     * Mathf.Exp(-tt * 5f);
            }
            return v;
        });
    }

    static AudioClip MakeClip(string name, int rate, float seconds, Func<float, float> f)
    {
        int n = (int)(rate * seconds);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)rate), -1f, 1f);
        var clip = AudioClip.Create(name, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    void PlaySound(AudioClip clip, float vol)
    {
        if (playSounds && clip != null && audioSrc != null) audioSrc.PlayOneShot(clip, vol);
    }
}
