using UnityEngine;

// Saved progress (PlayerPrefs): stars, best ruby count, best time and secrets per level, and which
// levels are unlocked. SaveVersion lets a later update convert old saves instead of breaking them.
public static class Progress
{
    public struct Level
    {
        public string scene, title;
        public int required; // rubies needed to open the door (from the help screen)
        public Level(string scene, string title, int required) { this.scene = scene; this.title = title; this.required = required; }
    }

    // In play order. Unlocking: a level opens once the one before it has been finished.
    public static readonly Level[] Levels =
    {
        new Level("GameScene", "Level 1", 7),    // "at least 7 gems" of 10
        new Level("GameScene 1", "Level 2", 15), // "15 gems out of 20"
    };

    const int SaveVersion = 2;
    const string VersionKey = "saveVersion";

    public static int IndexOf(string scene)
    {
        for (int i = 0; i < Levels.Length; i++)
            if (Levels[i].scene == scene) return i;
        return -1;
    }

    public static int Required(int level) => level >= 0 && level < Levels.Length ? Levels[level].required : 0;

    public static int GetStars(int level) => PlayerPrefs.GetInt($"level{level}_stars", 0);
    public static int GetBest(int level) => PlayerPrefs.GetInt($"level{level}_best", -1); // -1 = never finished
    public static int GetTotal(int level) => PlayerPrefs.GetInt($"level{level}_total", 0);
    public static float GetBestTime(int level) => PlayerPrefs.GetFloat($"level{level}_time", 0f); // 0 = none
    public static int GetSecrets(int level) => PlayerPrefs.GetInt($"level{level}_secrets", 0);
    public static int GetSecretTotal(int level) => PlayerPrefs.GetInt($"level{level}_secretTotal", 0);
    public static bool IsUnlocked(int level) => level <= 0 || GetStars(level - 1) > 0;

    // 1 star: the rubies needed to open the door. 3 stars: every ruby. 2 stars: halfway between.
    public static int StarsFor(int collected, int total, int required)
    {
        if (total <= 0 || collected >= total) return 3;
        int two = required + Mathf.CeilToInt((total - required) / 2f);
        return collected >= two ? 2 : 1;
    }

    public struct Record
    {
        public bool newBestRubies, newBestTime;
    }

    // Saves whatever beats the old result.
    public static Record Save(int level, int collected, int total, int stars, float time, int secrets, int secretTotal)
    {
        var r = new Record();
        if (level < 0) return r;
        if (collected > GetBest(level)) { PlayerPrefs.SetInt($"level{level}_best", collected); r.newBestRubies = true; }
        if (stars > GetStars(level)) PlayerPrefs.SetInt($"level{level}_stars", stars);
        float bestTime = GetBestTime(level);
        if (bestTime <= 0f || time < bestTime) { PlayerPrefs.SetFloat($"level{level}_time", time); r.newBestTime = bestTime > 0f; }
        if (secrets > GetSecrets(level)) PlayerPrefs.SetInt($"level{level}_secrets", secrets);
        PlayerPrefs.SetInt($"level{level}_total", total);
        PlayerPrefs.SetInt($"level{level}_secretTotal", secretTotal);
        PlayerPrefs.SetInt(VersionKey, SaveVersion);
        PlayerPrefs.Save();
        return r;
    }

    public static string FormatTime(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return $"{s / 60}:{s % 60:00}";
    }

    // Settings > Reset progress. Keeps the volume and vibration settings.
    public static void ResetAll()
    {
        for (int i = 0; i < Levels.Length; i++)
            foreach (var key in new[] { "stars", "best", "total", "time", "secrets", "secretTotal" })
                PlayerPrefs.DeleteKey($"level{i}_{key}");
        PlayerPrefs.DeleteKey("tutorialDone");
        PlayerPrefs.Save();
    }

    // Converts saves from older versions of the game. Add a step here whenever the save layout changes.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Migrate()
    {
        int version = PlayerPrefs.GetInt(VersionKey, 0);
        if (version == SaveVersion) return;
        if (version < 2)
        {
            // Version 1 (Dec 2026 step 2) stars were 1 = finished, 2 = 60 %, 3 = all. Recalculate them with the
            // ruby quotas so old and new saves mean the same thing.
            for (int i = 0; i < Levels.Length; i++)
            {
                int best = GetBest(i), total = GetTotal(i);
                if (best < 0 || total <= 0) continue;
                PlayerPrefs.SetInt($"level{i}_stars", Mathf.Max(1, StarsFor(best, total, Mathf.Min(Required(i), total))));
            }
        }
        PlayerPrefs.SetInt(VersionKey, SaveVersion);
        PlayerPrefs.Save();
    }
}

// State for the current run (not saved): the score a level starts with, and the last result.
public static class RunState
{
    public struct Result
    {
        public int level, collected, total, stars, secrets, secretTotal;
        public float time;
        public bool newBest, newBestTime;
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
