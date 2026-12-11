using UnityEngine;
using UnityEngine.UI;

// Small helper for building clean, rounded, phone-style UI at runtime.
public static class UIKit
{
    static Sprite round, circle;
    static Font font;

    public static Font Font { get { if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return font; } }
    public static Sprite Round { get { if (round == null) round = MakeSprite(128, 48f, true); return round; } }
    public static Sprite Circle { get { if (circle == null) circle = MakeSprite(128, 64f, false); return circle; } }

    static Sprite MakeSprite(int size, float radius, bool sliced)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear;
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
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    public static RectTransform Rect(GameObject go)
    {
        var r = go.GetComponent<RectTransform>();
        return r != null ? r : go.AddComponent<RectTransform>();
    }

    public static Image Img(Transform parent, string name, Sprite s, Color c, bool sliced)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = s; img.color = c;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        return img;
    }

    public static Text Txt(Transform parent, string name, string text, int size, FontStyle style, Color c, TextAnchor align)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = Font; t.text = text; t.fontSize = size; t.fontStyle = style; t.color = c; t.alignment = align;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    public static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = anchor; r.pivot = pivot;
        r.anchoredPosition = pos; r.sizeDelta = size;
    }

    public static void Stretch(RectTransform r, Vector2 min, Vector2 max)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = min; r.offsetMax = max;
    }

    // A rounded, tinted button with a centred label.
    public static Button MakeButton(Transform parent, string name, Sprite sprite, bool sliced,
                                    Color normal, Color hover, Color pressed,
                                    string label, int fontSize, Color labelColor)
    {
        var img = Img(parent, name, sprite, Color.white, sliced);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = normal; cb.highlightedColor = hover; cb.pressedColor = pressed;
        cb.selectedColor = normal; cb.colorMultiplier = 1f; cb.fadeDuration = 0.08f;
        b.colors = cb;
        if (!string.IsNullOrEmpty(label))
        {
            var t = Txt(img.transform, "Label", label, fontSize, FontStyle.Bold, labelColor, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, Vector2.zero, Vector2.zero);
        }
        return b;
    }

    public static Color NamedColor(string name)
    {
        switch ((name ?? "").Trim().ToLower())
        {
            case "white": return new Color(0.95f, 0.95f, 0.95f);
            case "light": return new Color(0.9f, 0.92f, 0.95f);
            case "black": return new Color(0.1f, 0.1f, 0.12f);
            case "dark": return new Color(0.2f, 0.22f, 0.27f);
            case "blue": return new Color(0.25f, 0.45f, 0.9f);
            case "red": return new Color(0.9f, 0.27f, 0.27f);
            case "green": return new Color(0.28f, 0.7f, 0.4f);
            case "olive": return new Color(0.5f, 0.55f, 0.28f);
            case "beige": return new Color(0.86f, 0.79f, 0.63f);
            case "grey": case "gray": return new Color(0.55f, 0.57f, 0.6f);
            case "yellow": return new Color(0.95f, 0.8f, 0.25f);
            case "pink": return new Color(0.95f, 0.55f, 0.7f);
            case "brown": return new Color(0.5f, 0.35f, 0.25f);
            default: return new Color(0.5f, 0.52f, 0.56f);
        }
    }
}
