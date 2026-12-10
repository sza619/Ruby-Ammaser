using UnityEngine;

// Shared by Ghost1Move, Ghost2Move and BatPatrol: floats left and right between minX and maxX (world),
// turning its sprite to face where it's going. Ghosts can be stomped (see characterdestroy).
public abstract class GhostPatrol : MonoBehaviour
{
    public float minX;
    public float maxX;
    public float speed;
    [Tooltip("Tick if the ghost picture faces right.")]
    public bool artFacesRight = true;

    [Tooltip("How far it floats up and down.")]
    public float bobHeight = 0.12f;

    bool moveRight = true;
    SpriteRenderer sr;
    float bobPhase;
    float baseY;

    protected abstract void Defaults(out float minX, out float maxX, out float speed);

    void Reset() => Defaults(out minX, out maxX, out speed);

    void Awake()
    {
        // Scenes saved before these fields existed have them at 0: use the old hard-coded values.
        if (minX == 0f && maxX == 0f) Defaults(out minX, out maxX, out speed);
        sr = GetComponent<SpriteRenderer>();
        bobPhase = Random.value * 6f;
        baseY = transform.position.y;
    }

    void FixedUpdate()
    {
        var p = transform.position;
        if (p.x > maxX) moveRight = false;
        if (p.x < minX) moveRight = true;
        p.x += (moveRight ? speed : -speed) * Time.deltaTime;
        p.y = baseY + Mathf.Sin(Time.time * 2.5f + bobPhase) * bobHeight; // gentle float
        transform.position = p;
        if (sr != null) sr.flipX = moveRight != artFacesRight;
    }

    // Stomped from above: poof.
    public void Stomp()
    {
        var pos = sr != null ? sr.bounds.center : transform.position;
        Fx.Sparkle(pos, new Color(0.9f, 0.9f, 1f), 14);
        Fx.FloatingText(pos, "POOF", Color.white);
        Destroy(gameObject);
    }
}
