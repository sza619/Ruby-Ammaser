using TMPro;
using UnityEngine;

// Settings, opened from the gear button that GameBootstrap adds to the main menu:
// music and sound volume, vibration on/off, and reset progress (tap twice to confirm).
// Android Back closes it.
public class SettingsPanel : MonoBehaviour
{
    // Colours of the main menu's buttons in MainMenu.unity.
    static readonly Color MenuGrey = new Color(0.2924528f, 0.2924528f, 0.2924528f, 1f);
    static readonly Color MenuYellow = new Color(0.9170341f, 0.9433962f, 0.17354932f, 1f);

    GameObject panel;
    TextMeshProUGUI vibrationLabel, resetLabel;
    bool confirmReset;

    // Adds the "Settings" button to the current scene (top-right corner).
    public static void AddButton()
    {
        UiKit.EnsureEventSystem();
        var safe = UiKit.Canvas("Settings", 15);
        var settings = safe.gameObject.AddComponent<SettingsPanel>();
        // Same look as the main menu's own buttons (START, HELP, EXIT GAME): dark grey, yellow capitals.
        var button = UiKit.Button(safe, "SETTINGS", Vector2.zero, new Vector2(130f, 44f), settings.Open, MenuGrey);
        var label = button.GetComponentInChildren<TextMeshProUGUI>();
        label.color = MenuYellow;
        label.fontSize = 20f;
        var rt = (RectTransform)button.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-80f, -36f);
        settings.Build(safe);
    }

    void Build(RectTransform safe)
    {
        // Dim the screen behind the panel; tapping the dimmed area does nothing (blocks the menu).
        var dim = UiKit.Rect("Dim", safe.parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var dimImage = dim.gameObject.AddComponent<UnityEngine.UI.Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.6f);
        panel = dim.gameObject;

        var box = UiKit.Image(dim, "Panel", ProcArt.Rounded, Vector2.zero, new Vector2(420f, 330f), UiKit.Panel).rectTransform;
        UiKit.Text(box, "SETTINGS", 32f, new Vector2(0f, 130f), new Vector2(380f, 44f), Color.white);
        UiKit.VolumeSliders(box, new Vector2(0f, 60f), 340f);

        var vib = UiKit.Button(box, "", new Vector2(0f, -15f), new Vector2(260f, 46f), ToggleVibration);
        vibrationLabel = vib.GetComponentInChildren<TextMeshProUGUI>();
        var reset = UiKit.Button(box, "", new Vector2(0f, -70f), new Vector2(260f, 46f), ResetProgress,
            new Color(0.3f, 0.3f, 0.35f));
        resetLabel = reset.GetComponentInChildren<TextMeshProUGUI>();
        UiKit.Button(box, "Close", new Vector2(0f, -128f), new Vector2(160f, 46f), Close);

        Refresh();
        panel.SetActive(false);
    }

    void Open()
    {
        confirmReset = false;
        Refresh();
        panel.SetActive(true);
    }

    void Close() => panel.SetActive(false);

    void ToggleVibration()
    {
        Haptics.Enabled = !Haptics.Enabled;
        Haptics.Pulse(40);
        Refresh();
    }

    void ResetProgress()
    {
        if (!confirmReset)
        {
            confirmReset = true; // first tap asks
        }
        else
        {
            Progress.ResetAll();
            confirmReset = false;
            resetLabel.text = "Progress reset";
            return;
        }
        Refresh();
    }

    void Refresh()
    {
        vibrationLabel.text = "Vibration: " + (Haptics.Enabled ? "On" : "Off");
        resetLabel.text = confirmReset ? "Tap again to reset" : "Reset progress";
    }

    void Update()
    {
        if (panel.activeSelf && Input.GetKeyDown(KeyCode.Escape)) Close();
    }
}
