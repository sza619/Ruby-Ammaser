using UnityEngine;

// A flag that saves where the player comes back after falling into the pit.
// LevelManager places them automatically if a level has none; you can also place your own
// (add this component to an empty GameObject standing on a platform).
public class Checkpoint : MonoBehaviour
{
    static readonly Color Inactive = new Color(0.6f, 0.6f, 0.65f);
    static readonly Color Active = new Color(1f, 0.25f, 0.35f);

    bool reached;
    SpriteRenderer flag;

    void Awake()
    {
        var visual = new GameObject("Flag");
        visual.transform.SetParent(transform, false);
        visual.transform.localScale = Vector3.one * 0.75f; // 1.5 units tall
        flag = visual.AddComponent<SpriteRenderer>();
        flag.sprite = ProcArt.Flag;
        flag.color = Inactive;
        flag.sortingOrder = 3;

        var box = gameObject.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1f, 3f);
        box.offset = new Vector2(0f, 1.5f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (reached) return;
        var health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        reached = true;
        health.SetCheckpoint(transform.position + Vector3.up * 1f);
        flag.color = Active;
        Fx.Sparkle(transform.position + Vector3.up * 1.6f, Active, 10);
        GameAudio.PlayCheckpoint();
    }
}
