using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Builds simple UI in code (hearts HUD, volume sliders, level select, results banner).
// Canvases match the game's other canvases: Scale With Screen Size, 960x540, match width.
public static class UiKit
{
    public static readonly Vector2 Reference = new Vector2(960, 540);
    public static readonly Color Panel = new Color(0.08f, 0.04f, 0.12f, 0.85f);
    public static readonly Color ButtonColor = new Color(0.55f, 0.12f, 0.2f, 1f);
    // The main menu's own buttons (START, HELP, EXIT GAME in MainMenu.unity).
    public static readonly Color MenuGrey = new Color(0.2924528f, 0.2924528f, 0.2924528f, 1f);
    public static readonly Color MenuYellow = new Color(0.9170341f, 0.9433962f, 0.17354932f, 1f);
    public static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
    public static readonly Color Dim = new Color(1f, 1f, 1f, 0.25f);

    // Screen-space canvas with a SafeArea child. Returns the SafeArea (put UI under it).
    // fitWhole: scale so the whole 960x540 layout fits on any screen shape (Expand). Use it for full
    // screens laid out from the centre; with match-width they lose their top and bottom on 20:9 phones.
    public static RectTransform Canvas(string name, int sortingOrder, Transform parent = null, bool fitWhole = false)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.transform.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = Reference;
        scaler.screenMatchMode = fitWhole ? CanvasScaler.ScreenMatchMode.Expand : CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;
        go.AddComponent<GraphicRaycaster>();

        var safe = Rect("SafeArea", go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safe.gameObject.AddComponent<SafeArea>();
        return safe;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPosition, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Centered(string name, Transform parent, Vector2 position, Vector2 size)
        => Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);

    public static Image Image(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size, Color color)
    {
        var image = Centered(name, parent, position, size).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        if (sprite != null && sprite.border != Vector4.zero) image.type = UnityEngine.UI.Image.Type.Sliced;
        return image;
    }

    public static TextMeshProUGUI Text(Transform parent, string text, float size, Vector2 position, Vector2 box,
        Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var tmp = Centered("Text", parent, position, box).gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static Button Button(Transform parent, string label, Vector2 position, Vector2 size, UnityAction onClick,
        Color? color = null)
    {
        var image = Image(parent, label + " Button", ProcArt.Rounded, position, size, color ?? ButtonColor);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        if (onClick != null) button.onClick.AddListener(onClick);
        Text(image.transform, label, size.y * 0.45f, Vector2.zero, size, Color.white);
        return button;
    }

    // A button that looks like the main menu's: dark grey with yellow text.
    public static Button MenuButton(Transform parent, string label, Vector2 position, Vector2 size, float fontSize, UnityAction onClick)
    {
        var button = Button(parent, label, position, size, onClick, MenuGrey);
        var text = button.GetComponentInChildren<TextMeshProUGUI>();
        text.color = MenuYellow;
        text.fontSize = fontSize;
        return button;
    }

    // A labelled 0..1 slider. Returns the Slider.
    public static Slider Slider(Transform parent, string label, Vector2 position, float width, float value,
        UnityAction<float> onChanged)
    {
        const float height = 34f;
        var row = Centered(label + " Slider", parent, position, new Vector2(width, height));
        Text(row, label, 18f, new Vector2(-width / 2f + 45f, 0f), new Vector2(90f, height), Color.white,
            TextAlignmentOptions.Left);

        float barWidth = width - 100f;
        var root = Centered("Slider", row, new Vector2(50f, 0f), new Vector2(barWidth, height));
        var slider = root.gameObject.AddComponent<Slider>();

        var background = Image(root, "Background", ProcArt.Rounded, Vector2.zero, new Vector2(barWidth, 12f),
            new Color(1f, 1f, 1f, 0.25f));
        background.raycastTarget = true; // tap anywhere on the bar

        var fillArea = Rect("Fill Area", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero,
            new Vector2(-12f, 12f));
        var fill = Rect("Fill", fillArea, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(12f, 0f));
        var fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.sprite = ProcArt.Rounded;
        fillImage.type = UnityEngine.UI.Image.Type.Sliced;
        fillImage.color = ButtonColor;
        fillImage.raycastTarget = false;

        var handleArea = Rect("Handle Slide Area", root, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-28f, 0f));
        var handle = Rect("Handle", handleArea, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(28f, 0f));
        var handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.sprite = ProcArt.Circle;
        handleImage.color = Color.white;

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = value;
        slider.onValueChanged.AddListener(onChanged);
        return slider;
    }

    // "Music" and "Sound" sliders, saved when changed.
    public static RectTransform VolumeSliders(Transform parent, Vector2 position, float width = 300f)
    {
        var group = Centered("Volume", parent, position, new Vector2(width, 80f));
        Slider(group, "Music", new Vector2(0f, 20f), width, GameAudio.MusicVolume, v =>
        {
            GameAudio.MusicVolume = v;
            GameAudio.SaveVolumes();
        });
        Slider(group, "Sound", new Vector2(0f, -20f), width, GameAudio.SfxVolume, v =>
        {
            GameAudio.SfxVolume = v;
            GameAudio.SaveVolumes();
        });
        return group;
    }

    // Row of 3 stars, `earned` of them gold.
    public static void Stars(Transform parent, Vector2 position, float size, int earned)
    {
        for (int i = 0; i < 3; i++)
            Image(parent, "Star", ProcArt.Star, position + new Vector2((i - 1) * size * 1.1f, 0f),
                new Vector2(size, size), i < earned ? Gold : Dim);
    }
}
