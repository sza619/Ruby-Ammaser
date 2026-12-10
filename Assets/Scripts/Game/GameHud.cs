using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Level HUD at the top centre: three hearts, and under them the ruby goal and the timer
// ("3 / 7 rubies   0:42"). Built by LevelManager.
public class GameHud : MonoBehaviour
{
    static readonly Color Full = new Color(1f, 0.25f, 0.35f);
    static readonly Color Empty = new Color(0.15f, 0.1f, 0.15f, 0.6f);

    Image[] hearts;
    float[] punch;
    TextMeshProUGUI info;
    LevelManager level;
    int lastCollected = -1;
    int lastSecond = -1;

    public static GameHud Create(PlayerHealth health, LevelManager level)
    {
        var safe = UiKit.Canvas("GameHud", 5); // above the level HUD, below the touch buttons (10)
        var hud = safe.gameObject.AddComponent<GameHud>();
        hud.level = level;
        hud.hearts = new Image[health.maxHearts];
        hud.punch = new float[health.maxHearts];
        for (int i = 0; i < health.maxHearts; i++)
        {
            float x = (i - (health.maxHearts - 1) / 2f) * 40f;
            var image = UiKit.Image(safe, "Heart", ProcArt.Heart, Vector2.zero, new Vector2(34f, 34f), Full);
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, -28f);
            hud.hearts[i] = image;
        }

        hud.info = UiKit.Text(safe, "", 16f, Vector2.zero, new Vector2(420f, 24f), Color.white);
        var irt = hud.info.rectTransform;
        irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 1f);
        irt.anchoredPosition = new Vector2(0f, -60f);
        hud.info.outlineWidth = 0.25f;
        hud.info.outlineColor = new Color32(0, 0, 0, 200);

        health.HeartsChanged += hud.ShowHearts;
        hud.ShowHearts(health.Hearts);
        return hud;
    }

    void ShowHearts(int count)
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            bool full = i < count;
            if (!full && hearts[i].color == Full) punch[i] = 1f; // just lost this one
            hearts[i].color = full ? Full : Empty;
        }
    }

    void Update()
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            if (punch[i] <= 0f) continue;
            punch[i] = Mathf.Max(0f, punch[i] - Time.unscaledDeltaTime * 3f);
            hearts[i].rectTransform.localScale = Vector3.one * (1f + 0.5f * punch[i]);
        }

        int collected = level.Collected;
        int second = Mathf.FloorToInt(level.Elapsed);
        if (collected == lastCollected && second == lastSecond) return;
        lastCollected = collected;
        lastSecond = second;

        string goal = collected >= level.TotalRubies
            ? $"<color=#FFD040>All rubies!</color>  {collected} / {level.TotalRubies}"
            : level.TargetReached
                ? $"<color=#FFD040>Target reached!</color>  {collected} / {level.TotalRubies}"
                : $"{collected} / {level.Required} rubies";
        info.text = $"{goal}    {Progress.FormatTime(level.Elapsed)}";
    }
}
