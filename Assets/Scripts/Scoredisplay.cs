using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class Scoredisplay : MonoBehaviour
{
    public int fscore;
    public static Scoredisplay instance;
    public TextMeshProUGUI text;
    int score;

    public int Score => score;

    void Awake()
    {
        instance = this;
        // Level 2 starts with the rubies collected in level 1 (see RunState / tonextlevel).
        RunState.BeginLevel(SceneManager.GetActiveScene().name);
        score = RunState.LevelStartScore;
        fscore = score;
    }

    void Start() => UpdateText();

    public void ChangeScore(int rubyval)
    {
        score = Mathf.Max(0, score + rubyval);
        fscore = score;
        UpdateText();
    }

    public static void CarryScoreToNextLevel()
    {
        RunState.SetNextLevelStartScore(instance != null ? instance.score : 0);
    }

    void UpdateText()
    {
        if (text != null) text.text = "RUBY X " + score;
    }
}
