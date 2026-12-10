using UnityEngine;

// Platform that moves up and down between minY and maxY (world heights).
// It now moves through a kinematic Rigidbody2D (added if missing), so the player rides it smoothly
// (PlayerController matches its speed) instead of being shoved by a teleporting collider.
public class MovingPlatform : MonoBehaviour
{
    public float minY = -3f;
    public float maxY = 4f;
    public float speed = 3.5f;

    public Vector2 Velocity { get; private set; }

    Rigidbody2D rb;
    bool moveUp = true;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    void FixedUpdate()
    {
        float y = rb.position.y;
        if (y > maxY) moveUp = false;
        if (y < minY) moveUp = true;
        Velocity = new Vector2(0f, moveUp ? speed : -speed);
        rb.MovePosition(rb.position + Velocity * Time.fixedDeltaTime);
    }
}
