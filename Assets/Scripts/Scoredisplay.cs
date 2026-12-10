using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class Scoredisplay : MonoBehaviour
{
    public int fscore;
    public static Scoredisplay instance;
    public TextMeshProUGUI text;
    int score;
    Image icon;
    float iconHeight;
    float pop;
    Vector3 textScale = Vector3.one;

    public int Score => score;

    void Awake()
    {
        instance = this;
        // Level 2 starts with the rubies collected in level 1 (see RunState / tonextlevel).
        RunState.BeginLevel(SceneManager.GetActiveScene().name);
        score = RunState.LevelStartScore;
        fscore = score;
    }

    void Start()
    {
        if (text != null) textScale = text.rectTransform.localScale;
        AddIcon();
        UpdateText();
    }

    // In a level, show a ruby picture before the number ("[ruby] x 5") instead of "RUBY X 5".
    void AddIcon()
    {
        if (text == null) return;
        // By name: cacti and spiders that hide rubies have a rubyscript too.
        var ruby = FindObjectsByType<rubyscript>(FindObjectsSortMode.None).FirstOrDefault(r => r.name.StartsWith("Ruby"));
        var sr = ruby != null ? ruby.GetComponent<SpriteRenderer>() : null;
        if (sr == null || sr.sprite == null) return;

        var go = new GameObject("RubyIcon", typeof(RectTransform));
        go.layer = text.gameObject.layer;
        go.transform.SetParent(text.transform, false);
        icon = go.AddComponent<Image>();
        icon.sprite = sr.sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        var rt = icon.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        iconHeight = Mathf.Max(text.fontSize * 1.4f, 20f);
        rt.sizeDelta = new Vector2(iconHeight * 2.5f, iconHeight); // the ruby picture is wide with empty sides

        // Same place in every level: top-left, with room for the icon on the left of the number.
        var box = text.rectTransform;
        box.anchorMin = box.anchorMax = new Vector2(0f, 1f);
        box.anchoredPosition = new Vector2(iconHeight * 1.25f + box.rect.width * box.pivot.x, -40f);
    }

    // Sit just left of the visible text, wherever the text is aligned in its box.
    void PlaceIcon()
    {
        if (icon == null) return;
        text.ForceMeshUpdate();
        var b = text.textBounds;
        var r = text.rectTransform.rect;
        icon.rectTransform.anchoredPosition = new Vector2(b.min.x - r.xMin - iconHeight * 0.55f, b.center.y - r.center.y);
    }

    void Update()
    {
        if (text == null) return;
        if (pop > 0f) pop = Mathf.Max(0f, pop - Time.unscaledDeltaTime * 4f);
        text.rectTransform.localScale = textScale * (1f + 0.3f * pop);
    }

    public void ChangeScore(int rubyval)
    {
        score = Mathf.Max(0, score + rubyval);
        fscore = score;
        pop = 1f;
        UpdateText();
    }

    public static void CarryScoreToNextLevel()
    {
        RunState.SetNextLevelStartScore(instance != null ? instance.score : 0);
    }

    void UpdateText()
    {
        if (text == null) return;
        text.text = (icon != null ? "x " : "RUBY X ") + score;
        PlaceIcon();
    }
}
