using UnityEngine;

// A fake ruby (tag WrongRuby). Added at runtime by LevelManager to every WrongRuby object.
// Looks almost like a real one, with tells for a careful player: a slightly dull colour, a wobble and
// small wisps of dark smoke now and then. When touched it shatters and takes one ruby away.
public class FakeRuby : MonoBehaviour
{
    public int penalty = 1;
    bool broken;
    static readonly Color Smoke = new Color(0.25f, 0.15f, 0.3f);

    SpriteRenderer sr;
    float phase;
    float nextSmoke;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color *= new Color(0.85f, 0.78f, 0.9f, 1f); // a little duller than a real ruby
        phase = Random.value * 10f;
        nextSmoke = Time.time + Random.value;

        // Make sure the player can pass through it (and touch it).
        var colliders = GetComponents<Collider2D>();
        if (colliders.Length == 0) gameObject.AddComponent<CircleCollider2D>().isTrigger = true;
        else foreach (var c in colliders) c.isTrigger = true;
    }

    void Update()
    {
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2f + phase) * 8f);
        if (sr != null && Time.time >= nextSmoke)
        {
            nextSmoke = Time.time + 1.1f + Random.value * 0.6f;
            Fx.Sparkle(sr.bounds.center + Vector3.up * sr.bounds.extents.y * 0.6f, Smoke, 3);
        }
    }

    void OnTriggerEnter2D(Collider2D other) => TryBreak(other);
    void OnCollisionEnter2D(Collision2D collision) => TryBreak(collision.collider);

    void TryBreak(Collider2D other)
    {
        if (broken) return;
        if (!PlayerController.IsPlayer(other)) return;
        broken = true;

        if (Scoredisplay.instance != null) Scoredisplay.instance.ChangeScore(-penalty);
        var pos = sr != null ? sr.bounds.center : transform.position;
        Fx.Sparkle(pos, new Color(0.45f, 0.4f, 0.5f), 10);
        Fx.FloatingText(pos, "-" + penalty, new Color(0.75f, 0.7f, 0.8f));
        GameAudio.PlayFake();
        camfollow.ShakeMain(0.12f, 0.2f);
        Destroy(gameObject);
    }
}
