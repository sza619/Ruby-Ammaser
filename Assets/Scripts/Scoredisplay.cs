using UnityEngine;
using TMPro;

public class Scoredisplay : MonoBehaviour
{
    public int fscore;
    public static Scoredisplay instance;
    public TextMeshProUGUI text;
    int score;

    // Score handed from level 1 to level 2. Used once by the next level's Scoredisplay, then cleared,
    // so starting level 1 again (new game or restart) begins at 0.
    static int carriedScore;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        score = carriedScore;
        carriedScore = 0;
        fscore = score;
        UpdateText();
    }

    public void ChangeScore(int rubyval)
    {
        score += rubyval;
        fscore = score;
        UpdateText();
    }

    public static void CarryScoreToNextLevel()
    {
        carriedScore = instance != null ? instance.score : 0;
    }

    void UpdateText()
    {
        if (text != null) text.text = "RUBY X " + score;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => carriedScore = 0;
}
