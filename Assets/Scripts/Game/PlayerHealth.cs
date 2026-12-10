using System.Collections;
using UnityEngine;

// 3 hearts instead of an instant "lost" screen. Added to the player at runtime by LevelManager.
// - Touching a hazard (tag "ground": cacti, spiders, ghosts, spiky platforms) costs a heart and knocks
//   the player back, then they blink and can't be hurt for a moment.
// - Falling into the pit costs a heart and puts the player back at the last checkpoint.
// - No hearts left: the "lost scene".
[RequireComponent(typeof(PlayerController))]
public class PlayerHealth : MonoBehaviour
{
    public int maxHearts = 3;
    public float invulnerableTime = 1.5f;

    public int Hearts { get; private set; }
    public bool IsDead { get; private set; }
    public event System.Action<int> HeartsChanged;

    PlayerController controller;
    SpriteRenderer sr;
    Vector3 respawnPoint;
    float invulnerableUntil;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        sr = GetComponent<SpriteRenderer>();
        Hearts = maxHearts;
        respawnPoint = transform.position;
    }

    public void SetCheckpoint(Vector3 position) => respawnPoint = position;

    // hazard: what hurt us (for the knockback direction). fell: true for the pit / falling off the level.
    public void Hurt(Vector3 hazard, bool fell)
    {
        if (IsDead) return;
        if (!fell && Time.time < invulnerableUntil) return;

        Hearts = Mathf.Max(0, Hearts - 1);
        HeartsChanged?.Invoke(Hearts);
        camfollow.ShakeMain(0.3f, 0.35f);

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
        StopCoroutine(nameof(Blink));
        StartCoroutine(nameof(Blink));

        if (fell)
        {
            controller.Teleport(respawnPoint);
            camfollow.SnapMain();
        }
        else
        {
            float away = transform.position.x >= hazard.x ? 1f : -1f;
            controller.Knockback(new Vector2(away * 6f, 7f));
        }
    }

    IEnumerator LoseAfterDelay()
    {
        yield return new WaitForSeconds(0.6f);
        SceneFlow.Load("lost scene");
    }

    IEnumerator Blink()
    {
        if (sr == null) yield break;
        while (Time.time < invulnerableUntil)
        {
            sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(0.08f);
        }
        sr.enabled = true;
    }
}
