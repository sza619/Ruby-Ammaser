using UnityEngine;

// Saved progress (PlayerPrefs): stars and best ruby count per level, and which levels are unlocked.
public static class Progress
{
    public struct Level
    {
        public string scene, title;
        public Level(string scene, string title) { this.scene = scene; this.title = title; }
    }

    // In play order. Unlocking: a level opens once the one before it has been finished.
    public static readonly Level[] Levels =
    {
        new Level("GameScene", "Level 1"),
        new Level("GameScene 1", "Level 2"),
    };

    public static int IndexOf(string scene)
    {
        for (int i = 0; i < Levels.Length; i++)
            if (Levels[i].scene == scene) return i;
        return -1;
    }

    public static int GetStars(int level) => PlayerPrefs.GetInt($"level{level}_stars", 0);
    public static int GetBest(int level) => PlayerPrefs.GetInt($"level{level}_best", -1); // -1 = never finished
    public static int GetTotal(int level) => PlayerPrefs.GetInt($"level{level}_total", 0);
    public static bool IsUnlocked(int level) => level <= 0 || GetStars(level - 1) > 0;

    // Stars for finishing a level: 1 for finishing, 2 for at least 60 % of its rubies, 3 for all of them.
    public static int StarsFor(int collected, int total)
    {
        if (total <= 0 || collected >= total) return 3;
        return collected >= Mathf.CeilToInt(total * 0.6f) ? 2 : 1;
    }

    // Saves the result if it beats the old one. Returns true for a new best ruby count.
    public static bool Record(int level, int collected, int total, int stars)
    {
        if (level < 0) return false;
        bool newBest = collected > GetBest(level);
        if (newBest) PlayerPrefs.SetInt($"level{level}_best", collected);
        if (stars > GetStars(level)) PlayerPrefs.SetInt($"level{level}_stars", stars);
        PlayerPrefs.SetInt($"level{level}_total", total);
        PlayerPrefs.Save();
        return newBest;
    }
}

// State for the current run (not saved): the score a level starts with, and the last result.
public static class RunState
{
    public struct Result
    {
        public int level, collected, total, stars;
        public bool newBest;
    }

    static int? pendingStartScore;

    // Score the current level started with. Kept when the level is retried after losing.
    public static int LevelStartScore { get; private set; }

    // The level the player last played (for "Restart" on the lost screen).
    public static string LastLevelScene { get; set; }

    public static Result? LastResult { get; set; }

    // Called when leaving a level through its door (score carries on) or starting from the menu (0).
    public static void SetNextLevelStartScore(int score) => pendingStartScore = score;

    // Called when a level scene starts. Safe to call more than once per load.
    public static void BeginLevel(string scene)
    {
        if (pendingStartScore.HasValue)
        {
            LevelStartScore = pendingStartScore.Value;
            pendingStartScore = null;
        }
        if (Progress.IndexOf(scene) >= 0) LastLevelScene = scene;
    }

    // Starts a level fresh from a menu, with a score of 0.
    public static void StartLevel(string scene)
    {
        SetNextLevelStartScore(0);
        SceneFlow.Load(scene);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        pendingStartScore = null;
        LevelStartScore = 0;
        LastLevelScene = null;
        LastResult = null;
    }
}
