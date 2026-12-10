using UnityEngine;

// A fake ruby (tag WrongRuby). Added at runtime by LevelManager to every WrongRuby object.
// Looks almost like a real one (a slightly dull colour and a slow wobble), and when touched it
// shatters and takes one ruby away from the score.
public class FakeRuby : MonoBehaviour
{
    public int penalty = 1;
    bool broken;
    SpriteRenderer sr;
    float phase;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color *= new Color(0.85f, 0.78f, 0.9f, 1f); // a little duller than a real ruby
        phase = Random.value * 10f;

        // Make sure the player can pass through it (and touch it).
        var colliders = GetComponents<Collider2D>();
        if (colliders.Length == 0) gameObject.AddComponent<CircleCollider2D>().isTrigger = true;
        else foreach (var c in colliders) c.isTrigger = true;
    }

    void Update()
    {
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2f + phase) * 6f);
    }

    void OnTriggerEnter2D(Collider2D other) => TryBreak(other.gameObject);
    void OnCollisionEnter2D(Collision2D collision) => TryBreak(collision.gameObject);

    void TryBreak(GameObject other)
    {
        if (broken) return;
        if (!other.CompareTag("Player") && !other.CompareTag("groundT")) return;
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
