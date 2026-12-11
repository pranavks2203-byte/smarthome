using System.Text;
using UnityEngine;
using UnityEngine.UI;

// Phone-style notification banner that floats in front of the VR camera.
// Call StatusToast.Show("[BASKET EVENT]: Placed X into the basket.") from anywhere.
public class StatusToast : MonoBehaviour
{
    public static StatusToast Instance;
    public float showTime = 3.5f;

    RectTransform holder;
    CanvasGroup group;
    Image iconBg;
    Text iconLetter, titleLabel, bodyLabel;
    float timer, shown;
    static Sprite roundSprite, circleSprite;

    void Awake() { Instance = this; }

    // ---------- sprites ----------
    static Sprite MakeSprite(int size, float radius, bool sliced)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float half = size / 2f, hx = half - radius;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - hx, 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - hx, 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(0.5f - d)));
            }
        tex.Apply();
        Vector4 border = sliced ? new Vector4(radius, radius, radius, radius) : Vector4.zero;
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                             SpriteMeshType.FullRect, border);
    }

    // ---------- UI helpers ----------
    static RectTransform Rect(GameObject go) { return go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>(); }

    static Image MakeImage(Transform parent, string name, Sprite s, Color c, bool sliced)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = s; img.color = c; img.raycastTarget = false;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        return img;
    }

    static Text MakeText(Transform parent, string name, int size, FontStyle style, Color c, TextAnchor align)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size; t.fontStyle = style; t.color = c; t.alignment = align;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = anchor; r.pivot = pivot;
        r.anchoredPosition = pos; r.sizeDelta = size;
    }

    static void Stretch(RectTransform r, Vector2 min, Vector2 max)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = min; r.offsetMax = max;
    }

    void Build()
    {
        Camera cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();
        if (cam == null) return;

        if (roundSprite == null) roundSprite = MakeSprite(128, 48f, true);
        if (circleSprite == null) circleSprite = MakeSprite(128, 64f, false);

        var go = new GameObject("ToastCanvas");
        go.transform.SetParent(cam.transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(700, 170);
        rt.localPosition = new Vector3(0f, 0.30f, 1.2f);
        rt.localScale = Vector3.one * 0.001f;

        // holder: moves + fades as one piece
        var hgo = new GameObject("Holder");
        hgo.transform.SetParent(go.transform, false);
        holder = hgo.AddComponent<RectTransform>();
        Stretch(holder, Vector2.zero, Vector2.zero);
        group = hgo.AddComponent<CanvasGroup>();
        group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;

        // soft shadow
        var shadow = MakeImage(holder, "Shadow", roundSprite, new Color(0, 0, 0, 0.35f), true);
        Stretch(shadow.rectTransform, new Vector2(-8, -18), new Vector2(8, -4));
        // card
        var card = MakeImage(holder, "Card", roundSprite, new Color(0.13f, 0.14f, 0.17f, 0.94f), true);
        Stretch(card.rectTransform, Vector2.zero, Vector2.zero);

        // icon badge
        iconBg = MakeImage(card.transform, "Icon", circleSprite, Color.gray, false);
        Place(iconBg.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(104, 104));
        iconLetter = MakeText(iconBg.transform, "Letter", 58, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        Stretch(iconLetter.rectTransform, Vector2.zero, Vector2.zero);

        // header row
        var app = MakeText(card.transform, "App", 22, FontStyle.Bold, new Color(1, 1, 1, 0.5f), TextAnchor.UpperLeft);
        app.text = "SMART WARDROBE";
        Place(app.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, -18), new Vector2(360, 30));
        var now = MakeText(card.transform, "Now", 22, FontStyle.Normal, new Color(1, 1, 1, 0.5f), TextAnchor.UpperRight);
        now.text = "now";
        Place(now.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -18), new Vector2(120, 30));

        // title + body
        titleLabel = MakeText(card.transform, "Title", 34, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
        Place(titleLabel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, -50), new Vector2(510, 42));
        bodyLabel = MakeText(card.transform, "Body", 27, FontStyle.Normal, new Color(1, 1, 1, 0.82f), TextAnchor.UpperLeft);
        Place(bodyLabel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, -92), new Vector2(510, 66));
    }

    // ---------- public API ----------
    public static void Show(string message)
    {
        if (Instance == null) return;
        if (Instance.group == null) Instance.Build();
        if (Instance.group == null) return;

        // strip emoji (built-in font can't draw them)
        var sb = new StringBuilder();
        foreach (char c in message)
            if (c < 0x2000 && !char.IsSurrogate(c)) sb.Append(c);
        string text = sb.ToString().Trim();

        string tag = "", body = text;
        int close = text.IndexOf(']');
        if (text.StartsWith("[") && close > 0)
        {
            tag = text.Substring(1, close - 1).ToUpper();
            body = text.Substring(close + 1).TrimStart(':', ' ');
        }

        string title = "Smart Wardrobe"; string letter = "i"; Color col = new Color(0.5f, 0.5f, 0.55f);
        if (tag.Contains("WARNING")) { title = "Washing warning"; letter = "!"; col = new Color(1f, 0.35f, 0.3f); }
        else if (tag.Contains("WARDROBE")) { title = "Wardrobe"; letter = "C"; col = new Color(0.27f, 0.52f, 1f); }
        else if (tag.Contains("BASKET")) { title = "Laundry basket"; letter = "B"; col = new Color(1f, 0.62f, 0.15f); }
        else if (tag.Contains("WASHER")) { title = "Washing machine"; letter = "W"; col = new Color(0.15f, 0.78f, 0.75f); }

        Instance.iconBg.color = col;
        Instance.iconLetter.text = letter;
        Instance.titleLabel.text = title;
        Instance.bodyLabel.text = body.Replace("  ", " ").Replace(" .", ".");
        Instance.timer = Instance.showTime;
    }

    [ContextMenu("Test Toast")]
    void TestToast() { Show("[BASKET EVENT]: Placed Olive Shirt into the basket."); }

    void Update()
    {
        if (group == null) return;
        float target = timer > 0f ? 1f : 0f;
        if (timer > 0f) timer -= Time.deltaTime;
        shown = Mathf.MoveTowards(shown, target, Time.deltaTime * 4f);
        float e = 1f - Mathf.Pow(1f - shown, 3f);   // ease-out
        group.alpha = shown;
        holder.anchoredPosition = new Vector2(0f, Mathf.Lerp(90f, 0f, e));
    }
}
