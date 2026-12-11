using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Put this on the bin's trigger zone (ZoneHamper). It captures garments dropped in,
// keeps their data, shows a floating button above the bin, and opens a panel listing
// everything inside with a "Take out" button per garment.
public class LaundryBin : MonoBehaviour
{
    public static LaundryBin Instance;

    public int rowsPerPage = 4;
    public float buttonHeightAboveBin = 0.55f;

    readonly List<Garment> stored = new List<Garment>();
    readonly Dictionary<Garment, float> blockUntil = new Dictionary<Garment, float>();

    Collider zone;
    Transform cam;
    Vector3 binTop;

    // button
    RectTransform buttonRoot;
    Text btnCount, btnSub;

    // panel
    RectTransform panelRoot;
    CanvasGroup panelGroup;
    RectTransform listRoot;
    Text headerCount, pageLabel, emptyTitle, emptySub;
    Button prevBtn, nextBtn;
    int page;
    bool panelOpen;
    float panelShown;

    static readonly Color Card = new Color(0.11f, 0.12f, 0.15f, 0.95f);
    static readonly Color RowCol = new Color(0.17f, 0.18f, 0.22f, 1f);
    static readonly Color Accent = new Color(0.27f, 0.52f, 1f, 1f);
    static readonly Color Orange = new Color(1f, 0.62f, 0.15f, 1f);
    static readonly Color Muted = new Color(1f, 1f, 1f, 0.55f);

    void Awake()
    {
        Instance = this;
        zone = GetComponent<Collider>();
        EnsureEventSystem();
    }

    void Start()
    {
        Bounds b = zone != null ? zone.bounds : new Bounds(transform.position, Vector3.one);
        if (transform.parent != null)
        {
            var rs = transform.parent.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            }
        }
        binTop = new Vector3(b.center.x, b.max.y, b.center.z);
        BuildButton();
        BuildPanel();
        Refresh();
    }

    static void EnsureEventSystem()
    {
        var es = FindFirstObjectByType<EventSystem>();
        if (es == null) es = new GameObject("EventSystem").AddComponent<EventSystem>();
        if (es.GetComponent<XRUIInputModule>() == null)
        {
            foreach (var m in es.GetComponents<BaseInputModule>()) Destroy(m);
            es.gameObject.AddComponent<XRUIInputModule>();
        }
    }

    Transform Cam()
    {
        if (cam == null)
        {
            Camera c = Camera.main;
            if (c == null) c = FindFirstObjectByType<Camera>();
            if (c != null) cam = c.transform;
        }
        return cam;
    }

    static Canvas MakeCanvas(string name, Vector2 size, out RectTransform rt)
    {
        var go = new GameObject(name);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        go.AddComponent<GraphicRaycaster>();
        go.AddComponent<TrackedDeviceGraphicRaycaster>();
        rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.localScale = Vector3.one * 0.001f;
        canvas.worldCamera = Camera.main;
        return canvas;
    }

    // ---------------------------------------------------------------- capture / release
    public void Store(Garment g)
    {
        if (g == null || stored.Contains(g)) return;
        float until;
        if (blockUntil.TryGetValue(g, out until) && Time.time < until) return;

        var grab = g.GetComponent<XRGrabInteractable>();
        if (grab != null && grab.isSelected && grab.interactionManager != null)
            grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);

        g.currentStatus = "Basket";
        stored.Add(g);
        g.gameObject.SetActive(false);
        Refresh();
    }

    public void Release(Garment g)
    {
        if (g == null) return;
        stored.Remove(g);

        Bounds zb = zone != null ? zone.bounds : new Bounds(binTop, Vector3.one);
        Vector3 pos = new Vector3(zb.center.x, zb.max.y + 0.3f, zb.center.z);
        var c = Cam();
        if (c != null)
        {
            Vector3 toCam = c.position - pos; toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.01f) pos += toCam.normalized * 0.35f;
        }
        g.transform.position = pos;
        g.currentStatus = "Wearing";
        blockUntil[g] = Time.time + 2f;
        g.gameObject.SetActive(true);

        string msg = "[BASKET EVENT]: Took " + g.garmentName + " out of the basket. Status -> WEARING";
        Debug.Log(msg);
        StatusToast.Show(msg);
        Refresh();
    }

    // ---------------------------------------------------------------- floating button
    void BuildButton()
    {
        RectTransform rt;
        var canvas = MakeCanvas("BinButton", new Vector2(440, 130), out rt);
        buttonRoot = rt;
        rt.position = binTop + Vector3.up * buttonHeightAboveBin;

        var shadow = UIKit.Img(rt, "Shadow", UIKit.Round, new Color(0, 0, 0, 0.35f), true);
        UIKit.Stretch(shadow.rectTransform, new Vector2(-8, -16), new Vector2(8, -4));

        var btn = UIKit.MakeButton(rt, "Card", UIKit.Round, true,
            Card, new Color(0.2f, 0.22f, 0.28f, 0.97f), new Color(0.08f, 0.09f, 0.11f, 1f), "", 20, Color.white);
        UIKit.Stretch(btn.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero);
        btn.onClick.AddListener(TogglePanel);

        var badge = UIKit.Img(btn.transform, "Badge", UIKit.Circle, Orange, false);
        badge.raycastTarget = false;
        UIKit.Place(badge.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(82, 82));
        btnCount = UIKit.Txt(badge.transform, "Count", "0", 46, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        UIKit.Stretch(btnCount.rectTransform, Vector2.zero, Vector2.zero);

        var title = UIKit.Txt(btn.transform, "Title", "Laundry basket", 32, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
        UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(128, -26), new Vector2(290, 42));
        btnSub = UIKit.Txt(btn.transform, "Sub", "Select to open", 25, FontStyle.Normal, Muted, TextAnchor.UpperLeft);
        UIKit.Place(btnSub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(128, -70), new Vector2(290, 36));
    }

    // ---------------------------------------------------------------- panel
    void BuildPanel()
    {
        RectTransform rt;
        var canvas = MakeCanvas("BinPanel", new Vector2(780, 760), out rt);
        panelRoot = rt;
        panelGroup = rt.gameObject.AddComponent<CanvasGroup>();
        panelGroup.alpha = 0f;

        var shadow = UIKit.Img(rt, "Shadow", UIKit.Round, new Color(0, 0, 0, 0.4f), true);
        UIKit.Stretch(shadow.rectTransform, new Vector2(-10, -22), new Vector2(10, -4));
        var card = UIKit.Img(rt, "Card", UIKit.Round, Card, true);
        UIKit.Stretch(card.rectTransform, Vector2.zero, Vector2.zero);

        // header
        var title = UIKit.Txt(card.transform, "Title", "Laundry basket", 46, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
        UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -28), new Vector2(420, 58));
        var sub = UIKit.Txt(card.transform, "Sub", "Select Take out to bring a garment back", 24, FontStyle.Normal, Muted, TextAnchor.UpperLeft);
        UIKit.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -86), new Vector2(560, 34));

        var pill = UIKit.Img(card.transform, "CountPill", UIKit.Round, new Color(Orange.r, Orange.g, Orange.b, 0.2f), true);
        UIKit.Place(pill.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-120, -34), new Vector2(150, 52));
        headerCount = UIKit.Txt(pill.transform, "Count", "0 items", 26, FontStyle.Bold, Orange, TextAnchor.MiddleCenter);
        UIKit.Stretch(headerCount.rectTransform, Vector2.zero, Vector2.zero);

        var close = UIKit.MakeButton(card.transform, "Close", UIKit.Circle, false,
            new Color(1, 1, 1, 0.12f), new Color(1, 1, 1, 0.25f), new Color(1, 1, 1, 0.08f), "x", 36, Color.white);
        UIKit.Place(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -34), new Vector2(56, 56));
        close.onClick.AddListener(ClosePanel);

        // list
        var listGO = new GameObject("List");
        listGO.transform.SetParent(card.transform, false);
        listRoot = listGO.AddComponent<RectTransform>();
        UIKit.Place(listRoot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -136), new Vector2(720, rowsPerPage * 136));

        // empty state
        emptyTitle = UIKit.Txt(card.transform, "EmptyTitle", "Nothing in the basket", 36, FontStyle.Bold, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter);
        UIKit.Place(emptyTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(660, 50));
        emptySub = UIKit.Txt(card.transform, "EmptySub", "Drop a garment into the bin and it shows up here", 25, FontStyle.Normal, Muted, TextAnchor.MiddleCenter);
        UIKit.Place(emptySub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -28), new Vector2(660, 40));

        // footer (pager)
        prevBtn = UIKit.MakeButton(card.transform, "Prev", UIKit.Round, true,
            new Color(1, 1, 1, 0.1f), new Color(1, 1, 1, 0.22f), new Color(1, 1, 1, 0.06f), "Prev", 26, Color.white);
        UIKit.Place(prevBtn.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 26), new Vector2(130, 56));
        prevBtn.onClick.AddListener(() => { page--; Refresh(); });

        nextBtn = UIKit.MakeButton(card.transform, "Next", UIKit.Round, true,
            new Color(1, 1, 1, 0.1f), new Color(1, 1, 1, 0.22f), new Color(1, 1, 1, 0.06f), "Next", 26, Color.white);
        UIKit.Place(nextBtn.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 26), new Vector2(130, 56));
        nextBtn.onClick.AddListener(() => { page++; Refresh(); });

        pageLabel = UIKit.Txt(card.transform, "Page", "1 / 1", 26, FontStyle.Normal, Muted, TextAnchor.MiddleCenter);
        UIKit.Place(pageLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(200, 56));

        rt.gameObject.SetActive(false);
    }

    void BuildRow(Garment g, int index)
    {
        var row = UIKit.Img(listRoot, "Row", UIKit.Round, RowCol, true);
        row.raycastTarget = false;
        UIKit.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -index * 136), new Vector2(720, 124));

        var sw = UIKit.Img(row.transform, "Swatch", UIKit.Circle, UIKit.NamedColor(g.color), false);
        sw.raycastTarget = false;
        UIKit.Place(sw.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(66, 66));

        var name = UIKit.Txt(row.transform, "Name", string.IsNullOrEmpty(g.garmentName) ? g.name : g.garmentName,
            32, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
        UIKit.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(112, -20), new Vector2(430, 42));

        string det = g.garmentID + "   " + g.material + "   " + g.washTemp + "°C";
        var info = UIKit.Txt(row.transform, "Info", det, 25, FontStyle.Normal, Muted, TextAnchor.UpperLeft);
        UIKit.Place(info.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(112, -66), new Vector2(430, 36));

        var take = UIKit.MakeButton(row.transform, "TakeOut", UIKit.Round, true,
            Accent, new Color(0.4f, 0.62f, 1f), new Color(0.18f, 0.38f, 0.8f), "Take out", 28, Color.white);
        UIKit.Place(take.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(170, 64));
        var captured = g;
        take.onClick.AddListener(() => Release(captured));
    }

    void Refresh()
    {
        if (btnCount != null) btnCount.text = stored.Count.ToString();
        if (btnSub != null) btnSub.text = stored.Count == 0 ? "Empty" : (panelOpen ? "Select to close" : "Select to open");
        if (listRoot == null) return;

        int pages = Mathf.Max(1, Mathf.CeilToInt(stored.Count / (float)rowsPerPage));
        page = Mathf.Clamp(page, 0, pages - 1);

        for (int i = listRoot.childCount - 1; i >= 0; i--) Destroy(listRoot.GetChild(i).gameObject);
        int start = page * rowsPerPage;
        for (int i = 0; i < rowsPerPage && start + i < stored.Count; i++) BuildRow(stored[start + i], i);

        headerCount.text = stored.Count + (stored.Count == 1 ? " item" : " items");
        pageLabel.text = (page + 1) + " / " + pages;
        bool empty = stored.Count == 0;
        emptyTitle.gameObject.SetActive(empty);
        emptySub.gameObject.SetActive(empty);
        prevBtn.gameObject.SetActive(pages > 1 && page > 0);
        nextBtn.gameObject.SetActive(pages > 1 && page < pages - 1);
        pageLabel.gameObject.SetActive(pages > 1);
    }

    [ContextMenu("Test: store every garment and open panel")]
    void TestFillAndOpen()
    {
        foreach (var g in FindObjectsByType<Garment>(FindObjectsSortMode.None)) Store(g);
        OpenPanel();
    }

    void TogglePanel() { if (panelOpen) ClosePanel(); else OpenPanel(); }

    void OpenPanel()
    {
        var c = Cam();
        if (c != null)
        {
            Vector3 fwd = c.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            panelRoot.position = c.position + fwd * 0.95f + Vector3.up * -0.05f;
            panelRoot.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        }
        panelOpen = true;
        panelRoot.gameObject.SetActive(true);
        Refresh();
    }

    void ClosePanel() { panelOpen = false; Refresh(); }

    void Update()
    {
        var c = Cam();
        if (buttonRoot != null && c != null)
        {
            Vector3 d = buttonRoot.position - c.position; d.y = 0f;
            if (d.sqrMagnitude > 0.001f) buttonRoot.rotation = Quaternion.LookRotation(d, Vector3.up);
        }
        if (panelRoot != null)
        {
            panelShown = Mathf.MoveTowards(panelShown, panelOpen ? 1f : 0f, Time.deltaTime * 6f);
            float e = 1f - Mathf.Pow(1f - panelShown, 3f);
            panelGroup.alpha = panelShown;
            panelRoot.localScale = Vector3.one * 0.001f * Mathf.Lerp(0.88f, 1f, e);
            if (!panelOpen && panelShown <= 0f && panelRoot.gameObject.activeSelf) panelRoot.gameObject.SetActive(false);
        }
    }
}
