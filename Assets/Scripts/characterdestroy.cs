using UnityEngine;

// On the player. Touching anything tagged "ground" (the deadly floor and the enemies) hurts the player.
// Used to load the "lost scene" straight away; now PlayerHealth takes a heart (3 hearts per level).
public class characterdestroy : MonoBehaviour
{
    // Colliders at least this wide are the pit floor: falling onto them sends the player to the last checkpoint.
    const float PitMinWidth = 20f;

    PlayerHealth health;

    void Awake()
    {
        health = GetComponent<PlayerHealth>();
        if (health == null) health = gameObject.AddComponent<PlayerHealth>();
    }

    void OnCollisionEnter2D(Collision2D collision) => Touch(collision.collider);
    void OnCollisionStay2D(Collision2D collision) => Touch(collision.collider); // still touching after the blink ends
    void OnTriggerEnter2D(Collider2D other) => Touch(other);

    void Touch(Collider2D other)
    {
        if (!other.CompareTag("ground")) return;
        bool pit = other.bounds.size.x >= PitMinWidth;
        health.Hurt(other.bounds.center, fell: pit);
    }
}
