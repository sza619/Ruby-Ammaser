using UnityEngine;

// A collectable ruby (tag CorrectRuby). Also added at runtime to "deceiving" obstacles tagged
// CorrectRuby (see LevelManager), which the help screen says reward points.
public class rubyscript : MonoBehaviour
{
    public int rubyval = 1;
    [Tooltip("A secret ruby: gold, hidden somewhere hard to reach, counted separately (Secrets 1/1).")]
    public bool secret;
    bool collected;

    void Start()
    {
        if (!secret) return;
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = new Color(1f, 0.85f, 0.35f); // gold
    }

    void OnTriggerEnter2D(Collider2D other) => TryCollect(other.gameObject);
    void OnCollisionEnter2D(Collision2D collision) => TryCollect(collision.gameObject);

    void TryCollect(GameObject other)
    {
        if (collected) return;
        if (!other.CompareTag("Player") && !other.CompareTag("groundT")) return;
        collected = true;

        if (Scoredisplay.instance != null) Scoredisplay.instance.ChangeScore(rubyval);
        var r = GetComponent<Renderer>();
        var pos = r != null ? r.bounds.center : transform.position;
        Fx.Sparkle(pos, secret ? new Color(1f, 0.85f, 0.35f) : Fx.RubyRed, secret ? 24 : 12);
        Fx.FloatingText(pos, secret ? "SECRET!" : "+" + rubyval, new Color(1f, 0.85f, 0.3f));
        GameAudio.PlayPickup();
        Haptics.Pulse(12);
        if (secret && LevelManager.Instance != null) LevelManager.Instance.SecretFound();
        Destroy(gameObject);
    }
}
