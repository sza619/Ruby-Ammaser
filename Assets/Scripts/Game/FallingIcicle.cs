using UnityEngine;

// Level 3 trap. Hangs harmlessly until the player comes near, shakes as a warning, falls, shatters on the
// ground and grows back. It only hurts while falling (tag "ground", see characterdestroy).
public class FallingIcicle : MonoBehaviour
{
    [Tooltip("Starts shaking when the player is this close sideways (world units).")]
    public float triggerDistance = 4.5f;
    public float shakeTime = 0.45f;
    public float fallAcceleration = 25f;
    public float regrowDelay = 2.5f;

    static readonly Color Ice = new Color(0.7f, 0.92f, 1f);

    // For the bot (DemoBot): where it can hurt (the column under it), and for how long it is surely harmless.
    public Bounds DangerZone { get; private set; }
    public float SafeFor => state == State.Gone ? regrowDelay - timer + 0.5f : state == State.Growing ? 0.5f - timer : 0f;

    enum State { Hanging, Shaking, Falling, Gone, Growing }
    State state;
    float timer, fallSpeed, floorY, halfHeight;
    Vector3 home, homeScale;
    Transform player;
    SpriteRenderer sr;
    Collider2D hurtbox;

    void Start()
    {
        home = transform.position;
        homeScale = transform.localScale;
        sr = GetComponent<SpriteRenderer>();
        halfHeight = sr.bounds.extents.y;
        hurtbox = GetComponent<Collider2D>();
        hurtbox.isTrigger = true;
        hurtbox.enabled = false;
        var pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) player = pc.transform;

        floorY = home.y - 20f;
        foreach (var hit in Physics2D.RaycastAll(home, Vector2.down, 20f))
        {
            if (hit.collider.isTrigger || PlayerController.IsPlayer(hit.collider)) continue;
            floorY = hit.point.y;
            break;
        }
        float width = sr.bounds.size.x * 0.6f, top = home.y + halfHeight;
        DangerZone = new Bounds(new Vector3(home.x, (top + floorY) / 2f), new Vector3(width, top - floorY));
    }

    void FixedUpdate()
    {
        timer += Time.fixedDeltaTime;
        switch (state)
        {
            case State.Hanging:
                if (player != null && Mathf.Abs(player.position.x - home.x) < triggerDistance && player.position.y < home.y) Enter(State.Shaking);
                break;
            case State.Shaking:
                transform.position = home + Vector3.right * Mathf.Sin(timer * 70f) * 0.07f;
                if (timer < shakeTime) break;
                transform.position = home;
                fallSpeed = 0f;
                hurtbox.enabled = true;
                Enter(State.Falling);
                break;
            case State.Falling:
                fallSpeed += fallAcceleration * Time.fixedDeltaTime;
                transform.position += Vector3.down * fallSpeed * Time.fixedDeltaTime;
                if (transform.position.y - halfHeight > floorY) break;
                Fx.Sparkle(new Vector3(home.x, floorY + 0.3f), Ice, 12);
                hurtbox.enabled = false;
                sr.enabled = false;
                Enter(State.Gone);
                break;
            case State.Gone:
                if (timer < regrowDelay) break;
                transform.position = home;
                transform.localScale = Vector3.zero;
                sr.enabled = true;
                Enter(State.Growing);
                break;
            case State.Growing:
                // Grows down from its flat top.
                float k = Mathf.Clamp01(timer / 0.5f);
                transform.localScale = homeScale * k;
                transform.position = home + Vector3.up * halfHeight * (1f - k);
                if (k >= 1f) Enter(State.Hanging);
                break;
        }
    }

    void Enter(State next)
    {
        state = next;
        timer = 0f;
    }
}
