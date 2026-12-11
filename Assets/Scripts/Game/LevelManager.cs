using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Added at runtime to every level (any scene with a PlayerController) by GameBootstrap. It:
// - gives the player 3 hearts (PlayerHealth) and shows them with the goal and timer (GameHud),
// - places checkpoint flags if the level has none,
// - makes CorrectRuby objects collectable and WrongRuby objects fake rubies,
// - builds the layered, scrolling background,
// - catches a player who falls below the level,
// - sparkles the door when the player has the target rubies (Progress.Levels); the door is always
//   open, fewer rubies just earn fewer stars,
// - times the level, counts secret rubies, shows tutorial hints in level 1,
// - works out stars, best score and best time when the level is finished.
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    public int LevelIndex { get; private set; }
    public int TotalRubies { get; private set; }
    public int Required { get; private set; }
    public int SecretTotal { get; private set; }
    public int SecretsFound { get; private set; }
    public float Elapsed { get; private set; }
    public bool TargetReached => Collected >= Required;

    PlayerController player;
    PlayerHealth health;
    GameObject door;
    SpriteRenderer doorSprite;
    bool targetWasReached;
    float killY;
    bool finished;

    public int Collected => Scoredisplay.instance != null
        ? Mathf.Max(0, Scoredisplay.instance.Score - RunState.LevelStartScore)
        : 0;

    void Awake()
    {
        Instance = this;
        var scene = SceneManager.GetActiveScene().name;
        LevelIndex = Progress.IndexOf(scene);
        RunState.BeginLevel(scene);
        DemoBot.UsedThisLevel = false;

        player = FindAnyObjectByType<PlayerController>();
        health = player.GetComponent<PlayerHealth>();
        if (health == null) health = player.gameObject.AddComponent<PlayerHealth>();

        Level2Extras.Apply(scene);
        var deceivers = SetUpRubies();
        var rubies = FindObjectsByType<rubyscript>(FindObjectsSortMode.None).Where(r => !r.CompareTag("WrongRuby")).ToList();
        TotalRubies = rubies.Sum(r => Mathf.Max(0, r.rubyval));
        SecretTotal = rubies.Count(r => r.secret);
        Required = Mathf.Min(Progress.Required(LevelIndex), TotalRubies);
        killY = LowestSolidY() - 4f;

        door = GameObject.FindGameObjectWithTag("door") ?? GameObject.FindGameObjectWithTag("Vdoor");
        if (door != null)
            doorSprite = door.GetComponent<SpriteRenderer>();

        if (LevelIndex == 0 && PlayerPrefs.GetInt("tutorialDone", 0) == 0 && !DemoBot.RunMode)
            TutorialHints.Create(player, door, deceivers);
    }

    void Start()
    {
        GameHud.Create(health, this);
        if (FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Length == 0)
            PlaceCheckpoints();
        BuildParallax();
        MarkDeadlyPlatforms();
        if (DemoBot.RunMode) DemoBot.Attach(player);
    }

    void Update()
    {
        if (!finished && !health.IsDead) Elapsed += Time.deltaTime;

        // Fell through a gap with no pit floor under it.
        if (!finished && player.transform.position.y < killY)
            health.Hurt(player.transform.position, fell: true);

        UpdateDoor();
    }

    // The door sparkles once the target number of rubies is collected (worth 2 stars).
    void UpdateDoor()
    {
        bool reached = TargetReached;
        if (reached == targetWasReached) return;
        targetWasReached = reached;
        if (reached && door != null && Time.timeSinceLevelLoad > 0.5f)
        {
            Fx.Sparkle(doorSprite != null ? doorSprite.bounds.center : door.transform.position, Fx.RubyRed, 20);
            GameAudio.PlayCheckpoint();
        }
    }

    public void SecretFound() => SecretsFound++;

    // Called by DoorExit when the player reaches the door.
    public void Finish()
    {
        if (finished) return;
        finished = true;
        player.Freeze();
        int collected = Collected;
        int stars = Progress.StarsFor(collected, TotalRubies, Required);
        // A level the bot played (even partly) isn't saved: stars are the player's to earn.
        bool bot = DemoBot.UsedThisLevel;
        var record = bot ? new Progress.Record()
            : Progress.Save(LevelIndex, collected, TotalRubies, stars, Elapsed, SecretsFound, SecretTotal);
        if (LevelIndex == 0 && !bot) { PlayerPrefs.SetInt("tutorialDone", 1); PlayerPrefs.Save(); }
        RunState.LastResult = new RunState.Result
        {
            level = LevelIndex, collected = collected, total = TotalRubies, stars = stars,
            newBest = record.newBestRubies, time = Elapsed, newBestTime = record.newBestTime,
            secrets = SecretsFound, secretTotal = SecretTotal, bot = bot,
        };
    }

    // Returns the obstacles that turned out to be rubies (for the tutorial hints).
    List<GameObject> SetUpRubies()
    {
        var deceivers = new List<GameObject>();
        // The help screen says some obstacles are secretly rubies: anything tagged CorrectRuby gives points.
        foreach (var go in GameObject.FindGameObjectsWithTag("CorrectRuby"))
        {
            if (go.GetComponent<rubyscript>() != null) continue;
            if (!go.name.StartsWith("Ruby"))
            {
                deceivers.Add(go);
                go.AddComponent<HiddenRubyHint>(); // glint + "Hidden ruby!" label near the player
            }
            if (go.GetComponent<Collider2D>() == null) AddPickupCollider(go);
            go.AddComponent<rubyscript>();
        }

        foreach (var go in GameObject.FindGameObjectsWithTag("WrongRuby"))
        {
            var real = go.GetComponent<rubyscript>();
            if (real != null) Destroy(real); // can't be both
            if (go.GetComponent<FakeRuby>() == null) go.AddComponent<FakeRuby>();
        }
        return deceivers;
    }

    // A trigger that covers the middle of the picture. Level 2's ruby spider has a 3D collider (a mistake in the
    // scene): it does nothing in a 2D game, and Unity refuses to add a 2D collider while it is there.
    static void AddPickupCollider(GameObject go)
    {
        foreach (var c in go.GetComponents<Collider>()) DestroyImmediate(c);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        box.size = sr.sprite.bounds.size * 0.7f;
        box.offset = sr.sprite.bounds.center;
    }

    float LowestSolidY()
    {
        float lowest = float.PositiveInfinity;
        foreach (var c in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (c.isTrigger || c.transform.IsChildOf(player.transform)) continue;
            if (Camera.main != null && c.transform.IsChildOf(Camera.main.transform)) continue;
            lowest = Mathf.Min(lowest, c.bounds.min.y);
        }
        return float.IsInfinity(lowest) ? player.transform.position.y - 10f : lowest;
    }

    // Two flags, about a third and two thirds of the way to the door, each on the nearest
    // still platform (tag forJumping, not moving, not deadly).
    void PlaceCheckpoints()
    {
        var platforms = GameObject.FindGameObjectsWithTag("forJumping")
            .Where(p => p.GetComponentInParent<MovingPlatform>() == null)
            .Select(p => p.GetComponent<Collider2D>())
            .Where(c => c != null && !c.isTrigger && c.bounds.size.x >= 2f)
            .ToList();
        if (door == null || platforms.Count == 0) return;

        float startX = platforms.Min(c => c.bounds.min.x);
        float endX = door.transform.position.x;
        var used = new HashSet<Collider2D>();
        foreach (float fraction in new[] { 1f / 3f, 2f / 3f })
        {
            float x = Mathf.Lerp(startX, endX, fraction);
            var best = platforms.Where(c => !used.Contains(c))
                .OrderBy(c => Mathf.Abs(c.bounds.center.x - x)).FirstOrDefault();
            if (best == null) break;
            if (Mathf.Abs(best.bounds.center.x - player.transform.position.x) < 10f) continue; // next to the start
            used.Add(best);
            var flag = new GameObject("Checkpoint (auto)");
            flag.transform.position = new Vector3(best.bounds.center.x, best.bounds.max.y, 0f);
            flag.AddComponent<Checkpoint>();
        }
    }

    // Level 2 has a moving platform that hurts (tag "ground") but uses the same picture as the safe ones.
    // Give it a yellow warning outline.
    void MarkDeadlyPlatforms()
    {
        var platforms = FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None);
        foreach (var platform in platforms)
        {
            var sr = platform.GetComponent<SpriteRenderer>();
            var c = platform.GetComponent<Collider2D>();
            if (!platform.CompareTag("ground") || sr == null || c == null) continue;
            // Level 3's has its own spiky picture.
            if (!platforms.Any(p => p.CompareTag("forJumping") && p.GetComponent<SpriteRenderer>()?.sprite == sr.sprite)) continue;
            var outline = new GameObject("Deadly outline").AddComponent<SpriteRenderer>();
            outline.sprite = ProcArt.White;
            outline.color = new Color(1f, 0.92f, 0.1f);
            outline.sortingLayerID = sr.sortingLayerID;
            outline.sortingOrder = sr.sortingOrder - 1;
            var size = (Vector2)c.bounds.size + Vector2.one * 0.3f;
            var unit = outline.sprite.bounds.size;
            outline.transform.position = c.bounds.center;
            outline.transform.localScale = new Vector3(size.x / unit.x, size.y / unit.y, 1f);
            outline.transform.SetParent(platform.transform, true);
        }
    }

    // Far layer: the level's own background picture, scrolling slowly and repeating.
    // Middle and near layers: dark hills drawn in code, scrolling faster.
    void BuildParallax()
    {
        var cam = Camera.main;
        if (cam == null) return;

        var backgrounds = new List<SpriteRenderer>();
        foreach (Transform child in cam.transform)
        {
            var sr = child.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null && sr.enabled) backgrounds.Add(sr);
        }

        foreach (var bg in backgrounds)
        {
            // Copy the picture into a scrolling layer; hide the original but keep its GameObject
            // (level 1's background also carries a collider).
            ParallaxLayer.Create(cam.transform, "Parallax Far", bg.sprite, bg.color, bg.transform.localPosition,
                bg.transform.localScale, 0.92f, -100, mirror: true);
            bg.enabled = false;
        }

        float bottom = -cam.orthographicSize - 0.2f;
        var theme = FindAnyObjectByType<LevelTheme>();
        if (theme != null && theme.hills != null)
        {
            ParallaxLayer.Create(cam.transform, "Parallax Hills", theme.hills, theme.hillsColor,
                new Vector3(0f, bottom - theme.hills.bounds.min.y, 9f), Vector3.one, 0.6f, -80, mirror: false);
            return;
        }
        ParallaxLayer.Create(cam.transform, "Parallax Hills Back", ProcArt.Hills(1), new Color(0.05f, 0.02f, 0.08f, 0.45f),
            new Vector3(0f, bottom, 9.5f), new Vector3(1.6f, 1.4f, 1f), 0.75f, -90, mirror: false);
        ParallaxLayer.Create(cam.transform, "Parallax Hills Front", ProcArt.Hills(2), new Color(0.02f, 0.01f, 0.03f, 0.7f),
            new Vector3(0f, bottom, 9f), new Vector3(1.2f, 1f, 1f), 0.55f, -80, mirror: false);
    }
}
