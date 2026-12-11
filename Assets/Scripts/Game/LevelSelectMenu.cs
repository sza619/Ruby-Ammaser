using UnityEngine;

// The level-select screen (scene "LevelSelect", made by Ruby Ammaser > Set Up Game Features).
// Builds its UI in code: one card per level with its stars and best ruby count; locked levels
// are greyed out. Also has the music/sound sliders, a Back button (= Android Back) and the bot mode switch.
public class LevelSelectMenu : MonoBehaviour
{
    [Tooltip("Full-screen background picture (the main menu's).")]
    public Sprite background;

    void Start()
    {
        UiKit.EnsureEventSystem();
        var safe = UiKit.Canvas("LevelSelect UI", 0, transform, fitWhole: true);

        if (background != null)
        {
            // Background fills the whole screen, outside the safe area.
            var bg = UiKit.Image(safe.parent, "Background", background, Vector2.zero, Vector2.zero, Color.white);
            var rt = bg.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.SetAsFirstSibling();
        }

        UiKit.Text(safe, "SELECT LEVEL", 44f, new Vector2(0f, 200f), new Vector2(600f, 60f), Color.white);

        int count = Progress.Levels.Length;
        for (int i = 0; i < count; i++)
            LevelCard(safe, i, new Vector2((i - (count - 1) / 2f) * 280f, 30f));

        UiKit.VolumeSliders(safe, new Vector2(0f, -150f), 340f);
        // Back: pinned to the bottom-left corner of the safe area, so it is on screen at any aspect ratio.
        var back = (RectTransform)UiKit.Button(safe, "Back", Vector2.zero, new Vector2(140f, 50f), Back).transform;
        back.anchorMin = back.anchorMax = back.pivot = Vector2.zero;
        back.anchoredPosition = new Vector2(20f, 16f);

        // Bot mode: PLAY then lets the goblin play by itself, through to the end of the game.
        var bot = (RectTransform)UiKit.Button(safe, "", Vector2.zero, new Vector2(200f, 50f), ToggleBot).transform;
        bot.anchorMin = bot.anchorMax = bot.pivot = new Vector2(1f, 0f);
        bot.anchoredPosition = new Vector2(-20f, 16f);
        botButton = bot.GetComponent<UnityEngine.UI.Button>();
        ShowBot();
    }

    UnityEngine.UI.Button botButton;

    void ToggleBot()
    {
        DemoBot.RunMode = !DemoBot.RunMode;
        DemoBot.PlayerHasControl = false;
        ShowBot();
    }

    void ShowBot()
    {
        botButton.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = DemoBot.RunMode ? "BOT MODE: ON" : "BOT MODE: OFF";
        botButton.image.color = DemoBot.RunMode ? new Color(0.15f, 0.5f, 0.25f) : UiKit.MenuGrey;
    }

    void LevelCard(Transform parent, int index, Vector2 position)
    {
        var level = Progress.Levels[index];
        bool unlocked = Progress.IsUnlocked(index);

        var card = UiKit.Image(parent, level.title, ProcArt.Rounded, position, new Vector2(240f, 210f), UiKit.Panel).rectTransform;
        UiKit.Text(card, level.title.ToUpper(), 30f, new Vector2(0f, 70f), new Vector2(220f, 40f),
            unlocked ? Color.white : UiKit.Dim);

        if (!unlocked)
        {
            UiKit.Text(card, "LOCKED", 26f, new Vector2(0f, 5f), new Vector2(220f, 40f), UiKit.Dim);
            UiKit.Text(card, $"Finish {Progress.Levels[index - 1].title} first", 16f, new Vector2(0f, -40f),
                new Vector2(220f, 30f), UiKit.Dim);
            return;
        }

        UiKit.Stars(card, new Vector2(0f, 28f), 38f, Progress.GetStars(index));
        int best = Progress.GetBest(index);
        string bestText = best < 0
            ? $"Need {level.required} rubies"
            : $"Best: {best} / {Progress.GetTotal(index)} rubies";
        UiKit.Text(card, bestText, 16f, new Vector2(0f, -8f), new Vector2(220f, 24f), Color.white);
        if (best >= 0)
        {
            string extra = $"Time {Progress.FormatTime(Progress.GetBestTime(index))}";
            if (Progress.GetSecretTotal(index) > 0)
                extra += $"   Secrets {Progress.GetSecrets(index)}/{Progress.GetSecretTotal(index)}";
            UiKit.Text(card, extra, 14f, new Vector2(0f, -30f), new Vector2(220f, 22f), new Color(1f, 1f, 1f, 0.8f));
        }
        UiKit.Button(card, "PLAY", new Vector2(0f, -72f), new Vector2(150f, 48f), () => RunState.StartLevel(level.scene));
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Back(); // Android Back button
    }

    void Back() => SceneFlow.Load("MainMenu");
}
