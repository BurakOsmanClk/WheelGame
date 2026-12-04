using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Fare üstüne gelince büyür, basınca küçülür.
public class HoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float hoverScale = 1.05f;
    public float pressScale = 0.95f;
    bool over, down;
    Selectable sel;

    void Awake() { sel = GetComponent<Selectable>(); }

    void OnDisable()
    {
        over = down = false;
        transform.localScale = Vector3.one;
    }

    public void OnPointerEnter(PointerEventData e) { over = true; }
    public void OnPointerExit(PointerEventData e) { over = false; down = false; }
    public void OnPointerDown(PointerEventData e) { down = true; }
    public void OnPointerUp(PointerEventData e) { down = false; }

    void Update()
    {
        bool ok = sel == null || sel.IsInteractable();
        float target = !ok ? 1f : down ? pressScale : over ? hoverScale : 1f;
        float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        transform.localScale = new Vector3(s, s, 1f);
    }
}

/// UI üzerinde konfeti patlaması.
public class Confetti : MonoBehaviour
{
    class Piece
    {
        public RectTransform rt;
        public Vector2 vel;
        public float rot, rotVel, life, flutter;
    }

    readonly List<Piece> pieces = new List<Piece>();

    public void Burst(int count, Color[] colors)
    {
        for (int i = 0; i < count; i++)
        {
            var rt = UIKit.Rect("Konfeti", transform);
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.color = colors[Random.Range(0, colors.Length)];
            rt.sizeDelta = new Vector2(Random.Range(10f, 18f), Random.Range(16f, 30f));
            rt.anchoredPosition = new Vector2(Random.Range(-120f, 120f), Random.Range(-40f, 60f));
            float ang = Random.Range(20f, 160f) * Mathf.Deg2Rad;
            float spd = Random.Range(700f, 1600f);
            pieces.Add(new Piece
            {
                rt = rt,
                vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spd,
                rot = Random.Range(0f, 360f),
                rotVel = Random.Range(-540f, 540f),
                life = Random.Range(2.8f, 4.2f),
                flutter = Random.Range(4f, 10f)
            });
        }
    }

    public void Clear()
    {
        foreach (var p in pieces) if (p.rt) Destroy(p.rt.gameObject);
        pieces.Clear();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = pieces.Count - 1; i >= 0; i--)
        {
            var p = pieces[i];
            p.life -= dt;
            if (p.life <= 0f || p.rt == null)
            {
                if (p.rt) Destroy(p.rt.gameObject);
                pieces.RemoveAt(i);
                continue;
            }
            p.vel.y -= 1500f * dt;
            p.vel *= 1f - 0.9f * dt;
            p.rt.anchoredPosition += p.vel * dt;
            p.rot += p.rotVel * dt;
            p.rt.localEulerAngles = new Vector3(0, 0, p.rot);
            float sx = Mathf.Abs(Mathf.Sin(Time.unscaledTime * p.flutter + i));
            p.rt.localScale = new Vector3(Mathf.Max(0.15f, sx), 1f, 1f);
        }
    }
}

/// Arka planda yavaşça süzülen ışık noktaları.
public class FloatingParticles : MonoBehaviour
{
    class Dot
    {
        public RectTransform rt;
        public float speed, sway, phase;
    }

    public int count = 45;
    readonly List<Dot> dots = new List<Dot>();
    RectTransform area;

    bool placed;

    void Start()
    {
        area = (RectTransform)transform;
        for (int i = 0; i < count; i++)
        {
            var rt = UIKit.Rect("Isik", transform);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UIKit.Glow;
            img.raycastTarget = false;
            img.color = new Color(1f, Random.Range(0.75f, 1f), Random.Range(0.6f, 1f), Random.Range(0.08f, 0.3f));
            float s = Random.Range(10f, 46f);
            rt.sizeDelta = new Vector2(s, s);
            dots.Add(new Dot
            {
                rt = rt,
                speed = Random.Range(12f, 45f),
                sway = Random.Range(10f, 40f),
                phase = Random.Range(0f, 10f)
            });
        }
    }

    Vector2 RandomPos(bool anyY)
    {
        var r = area.rect;
        float y = anyY ? Random.Range(r.yMin, r.yMax) : r.yMin - 40f;
        return new Vector2(Random.Range(r.xMin, r.xMax), y);
    }

    void Update()
    {
        if (area == null || area.rect.width <= 0f) return;
        if (!placed)
        {
            // ilk karede tuval boyutu hazır olunca noktaları ekrana dağıt
            placed = true;
            foreach (var d0 in dots) d0.rt.anchoredPosition = RandomPos(true);
        }
        float dt = Time.unscaledDeltaTime;
        float top = area.rect.yMax + 40f;
        foreach (var d in dots)
        {
            var p = d.rt.anchoredPosition;
            p.y += d.speed * dt;
            p.x += Mathf.Sin(Time.unscaledTime * 0.5f + d.phase) * d.sway * dt;
            if (p.y > top) p = RandomPos(false);
            d.rt.anchoredPosition = p;
        }
    }
}

/// Telefon çentiği, kamera deliği ve alt çubuk (home indicator) altında içerik kalmasın diye
/// bu objeyi Screen.safeArea'ya sığdırır.
public class SafeArea : MonoBehaviour
{
    RectTransform rt;
    Rect lastArea;
    Vector2Int lastSize;

    void Awake()
    {
        rt = (RectTransform)transform;
        Apply();
    }

    void Update()
    {
        if (Screen.safeArea != lastArea || Screen.width != lastSize.x || Screen.height != lastSize.y)
            Apply();
    }

    void Apply()
    {
        lastArea = Screen.safeArea;
        lastSize = new Vector2Int(Screen.width, Screen.height);
        if (Screen.width <= 0 || Screen.height <= 0) return;

        Vector2 min = lastArea.position;
        Vector2 max = lastArea.position + lastArea.size;
        min.x /= Screen.width; min.y /= Screen.height;
        max.x /= Screen.width; max.y /= Screen.height;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
