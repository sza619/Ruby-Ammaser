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
// - keeps the door locked until the player has the rubies the level needs (Progress.Levels),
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
    public bool DoorOpen => Collected >= Required;

    PlayerController player;
    PlayerHealth health;
    GameObject door;
    SpriteRenderer doorSprite;
    Color doorColor;
    bool doorWasOpen;
    float lockedMessageUntil;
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

        player = FindAnyObjectByType<PlayerController>();
        health = player.GetComponent<PlayerHealth>();
        if (health == null) health = player.gameObject.AddComponent<PlayerHealth>();

        var deceivers = SetUpRubies();
        var rubies = FindObjectsByType<rubyscript>(FindObjectsSortMode.None).Where(r => !r.CompareTag("WrongRuby")).ToList();
        TotalRubies = rubies.Sum(r => Mathf.Max(0, r.rubyval));
        SecretTotal = rubies.Count(r => r.secret);
        Required = Mathf.Min(Progress.Required(LevelIndex), TotalRubies);
        killY = LowestSolidY() - 4f;

        door = GameObject.FindGameObjectWithTag("door") ?? GameObject.FindGameObjectWithTag("Vdoor");
        if (door != null)
        {
            doorSprite = door.GetComponent<SpriteRenderer>();
            if (doorSprite != null) doorColor = doorSprite.color;
        }

        if (LevelIndex == 0 && PlayerPrefs.GetInt("tutorialDone", 0) == 0)
            TutorialHints.Create(player, door, deceivers);
    }

    void Start()
    {
        GameHud.Create(health, this);
        if (FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Length == 0)
            PlaceCheckpoints();
        BuildParallax();
        doorWasOpen = !DoorOpen; // force the first door update
    }

    void Update()
    {
        if (!finished && !health.IsDead) Elapsed += Time.deltaTime;

        // Fell through a gap with no pit floor under it.
        if (!finished && player.transform.position.y < killY)
            health.Hurt(player.transform.position, fell: true);

        UpdateDoor();
    }

    // Locked door is dark; it lights up with a sparkle once enough rubies are collected.
    void UpdateDoor()
    {
        bool open = DoorOpen;
        if (open == doorWasOpen) return;
        doorWasOpen = open;
        if (doorSprite != null) doorSprite.color = open ? doorColor : doorColor * new Color(0.45f, 0.45f, 0.5f, 1f);
        if (open && door != null && Time.timeSinceLevelLoad > 0.5f)
        {
            Fx.Sparkle(doorSprite != null ? doorSprite.bounds.center : door.transform.position, Fx.RubyRed, 20);
            GameAudio.PlayCheckpoint();
        }
    }

    public void ShowDoorLocked(Vector3 at)
    {
        if (Time.time < lockedMessageUntil) return;
        lockedMessageUntil = Time.time + 1.5f;
        int missing = Required - Collected;
        Fx.FloatingText(at + Vector3.up * 1.5f, $"Need {missing} more {(missing == 1 ? "ruby" : "rubies")}!", Color.white);
        Haptics.Pulse(20);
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
        var record = Progress.Save(LevelIndex, collected, TotalRubies, stars, Elapsed, SecretsFound, SecretTotal);
        if (LevelIndex == 0) { PlayerPrefs.SetInt("tutorialDone", 1); PlayerPrefs.Save(); }
        RunState.LastResult = new RunState.Result
        {
            level = LevelIndex, collected = collected, total = TotalRubies, stars = stars,
            newBest = record.newBestRubies, time = Elapsed, newBestTime = record.newBestTime,
            secrets = SecretsFound, secretTotal = SecretTotal,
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
            if (!go.name.StartsWith("Ruby")) deceivers.Add(go);
            if (go.GetComponent<Collider2D>() == null) go.AddComponent<CircleCollider2D>().isTrigger = true;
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
        ParallaxLayer.Create(cam.transform, "Parallax Hills Back", ProcArt.Hills(1), new Color(0.05f, 0.02f, 0.08f, 0.45f),
            new Vector3(0f, bottom, 9.5f), new Vector3(1.6f, 1.4f, 1f), 0.75f, -90, mirror: false);
        ParallaxLayer.Create(cam.transform, "Parallax Hills Front", ProcArt.Hills(2), new Color(0.02f, 0.01f, 0.03f, 0.7f),
            new Vector3(0f, bottom, 9f), new Vector3(1.2f, 1f, 1f), 0.55f, -80, mirror: false);
    }
}
