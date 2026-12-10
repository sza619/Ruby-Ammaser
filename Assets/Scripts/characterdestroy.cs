using UnityEngine;

// On the player. Touching anything tagged "ground" (the deadly floor and the enemies) hurts the player.
// Used to load the "lost scene" straight away; now PlayerHealth takes a heart (3 hearts per level).
public class characterdestroy : MonoBehaviour
{
    // Colliders at least this wide are the pit floor: falling onto them sends the player to the last checkpoint.
    const float PitMinWidth = 20f;

    PlayerHealth health;
    PlayerController controller;
    Rigidbody2D rb;
    Collider2D body;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        health = GetComponent<PlayerHealth>();
        if (health == null) health = gameObject.AddComponent<PlayerHealth>();
    }

    void OnCollisionEnter2D(Collision2D collision) => Touch(collision.collider);
    void OnCollisionStay2D(Collision2D collision) => Touch(collision.collider); // still touching after the blink ends
    void OnTriggerEnter2D(Collider2D other) => Touch(other);

    void Touch(Collider2D other)
    {
        if (!other.CompareTag("ground")) return;

        // Landing on a ghost from above stomps it instead of hurting.
        var ghost = other.GetComponent<GhostPatrol>();
        if (ghost != null && !health.IsDead && IsAbove(other))
        {
            ghost.Stomp();
            controller.Bounce(controller.jumpSpeed * 0.8f);
            camfollow.ShakeMain(0.1f, 0.15f);
            Haptics.Pulse(30);
            SFXscript.PlaySound("spidersound");
            return;
        }

        bool pit = other.bounds.size.x >= PitMinWidth;
        health.Hurt(other.bounds.center, fell: pit);
    }

    // Our feet are near the top of the other collider and we are not going up.
    bool IsAbove(Collider2D other)
    {
        if (body == null || rb == null) return false;
        return rb.linearVelocity.y <= 0.5f && body.bounds.min.y >= other.bounds.center.y;
    }
}
