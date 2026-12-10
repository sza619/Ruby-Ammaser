using UnityEngine;

// A collectable ruby (tag CorrectRuby). Also added at runtime to "deceiving" obstacles tagged
// CorrectRuby (see LevelManager), which the help screen says reward points.
public class rubyscript : MonoBehaviour
{
    public int rubyval = 1;
    bool collected;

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
        Fx.Sparkle(pos, Fx.RubyRed);
        Fx.FloatingText(pos, "+" + rubyval, new Color(1f, 0.85f, 0.3f));
        GameAudio.PlayPickup();
        Destroy(gameObject);
    }
}
