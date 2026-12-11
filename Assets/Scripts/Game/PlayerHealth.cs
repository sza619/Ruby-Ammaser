using System.Collections;
using UnityEngine;

// 3 hearts instead of an instant "lost" screen. Added to the player at runtime (characterdestroy / LevelManager).
// - Touching a hazard (tag "ground": cacti, spiders, ghosts, spiky platforms) costs a heart and knocks
//   the player back, then they blink and can't be hurt for a moment.
// - Falling into the pit costs a heart, the screen fades and the player is back at the last checkpoint.
// - No hearts left: a short pause, then the "lost scene".
[RequireComponent(typeof(PlayerController))]
public class PlayerHealth : MonoBehaviour
{
    public int maxHearts = 3;
    public float invulnerableTime = 1.5f;

    public int Hearts { get; private set; }
    public bool IsDead { get; private set; }
    public event System.Action<int> HeartsChanged;

    PlayerController controller;
    PlayerVisual visual;
    Vector3 respawnPoint;
    float invulnerableUntil;
    bool respawning;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        Hearts = maxHearts;
        respawnPoint = transform.position;
    }

    void Start() => visual = PlayerVisual.Attach(controller);

    // feet: where the player's feet go on respawn (the checkpoint flag stands on the platform).
    // The player's pivot is in its middle, so lift it by the distance from the pivot to its lowest collider;
    // respawning lower than that put the player half inside the platform.
    public void SetCheckpoint(Vector3 feet)
    {
        float lowest = float.PositiveInfinity;
        foreach (var c in GetComponentsInChildren<Collider2D>())
            if (c.enabled && !c.isTrigger) lowest = Mathf.Min(lowest, c.bounds.min.y);
        float lift = float.IsInfinity(lowest) ? 1.6f : transform.position.y - lowest;
        respawnPoint = feet + Vector3.up * (lift + 0.05f);
    }

    // hazard: what hurt us (for the knockback direction). fell: true for the pit / falling off the level.
    public void Hurt(Vector3 hazard, bool fell)
    {
        if (IsDead || respawning) return;
        if (!fell && Time.time < invulnerableUntil) return;

        Hearts = Mathf.Max(DemoBot.Driving ? 1 : 0, Hearts - 1); // the bot never loses the demo
        HeartsChanged?.Invoke(Hearts);
        camfollow.ShakeMain(0.3f, 0.35f);
        Haptics.Pulse(60);

        if (Hearts == 0)
        {
            IsDead = true;
            SFXscript.PlaySound("playerdeath");
            controller.Freeze();
            StartCoroutine(LoseAfterDelay());
            return;
        }

        GameAudio.PlayHurt();
        invulnerableUntil = Time.time + invulnerableTime;

        if (fell)
        {
            respawning = true;
            controller.Freeze();
            ScreenFader.FadeThrough(() =>
            {
                controller.Teleport(respawnPoint);
                camfollow.SnapMain();
            }, () =>
            {
                respawning = false;
                controller.Unfreeze();
                invulnerableUntil = Time.time + invulnerableTime;
                StopCoroutine(nameof(Blink));
                StartCoroutine(nameof(Blink));
            });
        }
        else
        {
            float away = transform.position.x >= hazard.x ? 1f : -1f;
            controller.Knockback(new Vector2(away * 6f, 7f));
            StopCoroutine(nameof(Blink));
            StartCoroutine(nameof(Blink));
        }
    }

    IEnumerator LoseAfterDelay()
    {
        yield return new WaitForSeconds(0.9f);
        SceneFlow.Load("lost scene");
    }

    IEnumerator Blink()
    {
        bool on = true;
        while (Time.time < invulnerableUntil)
        {
            on = !on;
            if (visual != null) visual.SetVisible(on);
            yield return new WaitForSeconds(0.08f);
        }
        if (visual != null) visual.SetVisible(true);
    }
}
