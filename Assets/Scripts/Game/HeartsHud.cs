using UnityEngine;
using UnityEngine.UI;

// Three hearts at the top centre of the screen. Built by LevelManager.
public class HeartsHud : MonoBehaviour
{
    static readonly Color Full = new Color(1f, 0.25f, 0.35f);
    static readonly Color Empty = new Color(0.15f, 0.1f, 0.15f, 0.6f);

    Image[] hearts;
    float[] punch;

    public static HeartsHud Create(PlayerHealth health)
    {
        var safe = UiKit.Canvas("HeartsHud", 5); // above the level HUD, below the touch buttons (10)
        var hud = safe.gameObject.AddComponent<HeartsHud>();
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
        health.HeartsChanged += hud.Show;
        hud.Show(health.Hearts);
        return hud;
    }

    void Show(int count)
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
    }
}
