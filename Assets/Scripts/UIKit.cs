using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Code-built UI helpers (legacy uGUI Text, no TextMeshPro import needed). Coordinates are centre-anchored in a 1280x720 canvas.</summary>
public static class UIKit
{
    static Font font;
    public static Font Font
    {
        get
        {
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 16);
            }
            return font;
        }
    }

    public static readonly Color Gold = new Color(0.96f, 0.78f, 0.36f, 1f);
    public static readonly Color Cream = new Color(0.95f, 0.93f, 0.86f, 1f);
    public static readonly Color PanelDark = new Color(0.05f, 0.06f, 0.09f, 0.95f);
    public static readonly Color Cyan = new Color(0.35f, 0.85f, 0.95f, 1f);
    public static readonly Color Good = new Color(0.4f, 0.95f, 0.55f, 1f);
    public static readonly Color Bad = new Color(1f, 0.38f, 0.35f, 1f);

    public static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    public static void Stretch(RectTransform r, float l, float b, float rt, float t)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rt, -t);
    }

    static void Center(RectTransform r, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size; r.anchoredPosition = pos;
    }

    public static RectTransform Panel(Transform parent, string name, Vector2 pos, Vector2 size, Color color, bool fade = true, bool border = true)
    {
        var rt = NewRect(name, parent);
        Center(rt, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        if (border)
        {
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.55f);
            o.effectDistance = new Vector2(2, -2);
        }
        if (fade) { rt.gameObject.AddComponent<CanvasGroup>(); rt.gameObject.AddComponent<PanelFader>(); }
        return rt;
    }

    public static Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor, Vector2 pos, Vector2 box, FontStyle style = FontStyle.Normal)
    {
        var rt = NewRect("Text", parent);
        Center(rt, pos, box);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font; t.text = text; t.fontSize = size; t.color = color; t.alignment = anchor; t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
        t.raycastTarget = false; t.supportRichText = true; t.lineSpacing = 1.1f;
        return t;
    }

    public static Button MakeButton(Transform parent, string label, Vector2 pos, Vector2 size, UnityAction onClick, int fontSize = 28, Color? tint = null)
    {
        var rt = NewRect("Button_" + label, parent);
        Center(rt, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = Color.white;
        var o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.6f); o.effectDistance = new Vector2(1.5f, -1.5f);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        Color baseC = tint ?? new Color(0.14f, 0.16f, 0.23f, 0.97f);
        var cb = b.colors;
        cb.normalColor = baseC; cb.highlightedColor = Color.Lerp(baseC, Gold, 0.5f); cb.pressedColor = Gold;
        cb.selectedColor = baseC; cb.disabledColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        cb.colorMultiplier = 1f; cb.fadeDuration = 0.08f;
        b.colors = cb;
        Label(rt, label, fontSize, Cream, TextAnchor.MiddleCenter, Vector2.zero, size, FontStyle.Bold);
        b.onClick.AddListener(() =>
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.Audio != null) gm.Audio.Click();
        });
        if (onClick != null) b.onClick.AddListener(onClick);
        return b;
    }

    public static Slider MakeSlider(Transform parent, Vector2 pos, Vector2 size, float min, float max, float value, UnityAction<float> onChanged)
    {
        var rt = NewRect("Slider", parent);
        Center(rt, pos, size);
        var s = rt.gameObject.AddComponent<Slider>();

        var bg = NewRect("Background", rt); Stretch(bg, 0, size.y * 0.35f, 0, size.y * 0.35f);
        bg.gameObject.AddComponent<Image>().color = new Color(0.2f, 0.22f, 0.3f, 1f);

        var fillArea = NewRect("Fill Area", rt); Stretch(fillArea, 6, size.y * 0.35f, 6, size.y * 0.35f);
        var fill = NewRect("Fill", fillArea); fill.sizeDelta = new Vector2(10, 0);
        fill.gameObject.AddComponent<Image>().color = Gold;

        var handleArea = NewRect("Handle Slide Area", rt); Stretch(handleArea, 14, 0, 14, 0);
        var handle = NewRect("Handle", handleArea); handle.sizeDelta = new Vector2(26, 0);
        var hi = handle.gameObject.AddComponent<Image>(); hi.color = Cream;

        s.fillRect = fill; s.handleRect = handle; s.targetGraphic = hi;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = min; s.maxValue = max; s.value = value;
        if (onChanged != null) s.onValueChanged.AddListener(onChanged);
        return s;
    }
}
