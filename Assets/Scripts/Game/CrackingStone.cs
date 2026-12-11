using UnityEngine;

// Level 3 trap. A small platform with cracks: it shakes when the player stands on it, then falls,
// and comes back a little later.
public class CrackingStone : MonoBehaviour
{
    [Tooltip("Seconds between landing on it and falling.")]
    public float holdTime = 0.9f;
    public float returnDelay = 2.5f;

    static readonly Color Dust = new Color(0.75f, 0.9f, 1f);

    // For the bot (DemoBot): where it stands when solid, and from/until when it is solid (seconds from now).
    public Bounds HomeBounds { get; private set; }
    public float SolidFrom => state == State.Falling ? returnDelay - timer + 0.4f : state == State.Returning ? 0.4f - timer : 0f;
    public float SolidUntil => state == State.Shaking ? holdTime - timer : float.PositiveInfinity;

    enum State { Solid, Shaking, Falling, Returning }
    State state;
    float timer, fallSpeed;
    Vector3 home;
    SpriteRenderer[] views;
    Collider2D body;

    void Start()
    {
        home = transform.position;
        body = GetComponent<Collider2D>();
        HomeBounds = body.bounds;

        var sr = GetComponent<SpriteRenderer>();
        var cracks = new GameObject("Cracks").AddComponent<SpriteRenderer>();
        cracks.sprite = ProcArt.Cracks;
        cracks.sortingLayerID = sr.sortingLayerID;
        cracks.sortingOrder = sr.sortingOrder + 1;
        cracks.transform.position = sr.bounds.center + Vector3.up * sr.bounds.extents.y * 0.2f;
        cracks.transform.localScale = new Vector3(sr.bounds.size.x * 0.62f, sr.bounds.size.y * 0.75f, 1f);
        cracks.transform.SetParent(transform, true);
        views = new[] { sr, cracks };
    }

    void OnCollisionEnter2D(Collision2D c) => Step(c);
    void OnCollisionStay2D(Collision2D c) => Step(c);

    void Step(Collision2D c)
    {
        if (state != State.Solid || !PlayerController.IsPlayer(c.collider)) return;
        if (c.collider.bounds.min.y < body.bounds.max.y - 0.2f) return; // bumped from the side or below
        Enter(State.Shaking);
        Fx.Dust(new Vector3(home.x, body.bounds.max.y));
    }

    void FixedUpdate()
    {
        timer += Time.fixedDeltaTime;
        switch (state)
        {
            case State.Shaking:
                // Only the pictures shake, so the player isn't jostled.
                SetAlpha(0.75f + 0.25f * Mathf.Sin(timer * 45f));
                if (timer < holdTime) break;
                body.enabled = false;
                fallSpeed = 0f;
                SetAlpha(1f);
                Fx.Sparkle(home, Dust, 8);
                Enter(State.Falling);
                break;
            case State.Falling:
                fallSpeed += 15f * Time.fixedDeltaTime;
                transform.position += Vector3.down * fallSpeed * Time.fixedDeltaTime;
                SetAlpha(1f - timer / 0.8f);
                if (timer < returnDelay) break;
                transform.position = home;
                Enter(State.Returning);
                break;
            case State.Returning:
                SetAlpha(timer / 0.4f);
                if (timer < 0.4f) break;
                body.enabled = true;
                Enter(State.Solid);
                break;
        }
    }

    void SetAlpha(float alpha)
    {
        foreach (var v in views)
        {
            var c = v.color;
            c.a = Mathf.Clamp01(alpha);
            v.color = c;
        }
    }

    void Enter(State next)
    {
        state = next;
        timer = 0f;
    }
}
