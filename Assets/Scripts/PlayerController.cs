using UnityEngine;

// The one player controller for both levels. Replaces Controls, PlayerMovement and animControl.
// Input (keyboard + on-screen buttons) is read in Update, physics is applied in FixedUpdate.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    [Tooltip("Upward speed set on jump. Level 1 used 10, level 2 used 11.")]
    public float jumpSpeed = 11f;

    [Header("Jump forgiveness")]
    [Tooltip("Jump still works this long after walking off a ledge.")]
    public float coyoteTime = 0.1f;
    [Tooltip("A jump pressed this long before landing still happens.")]
    public float jumpBufferTime = 0.1f;
    [Tooltip("Releasing jump while still rising multiplies the upward speed by this (shorter hop).")]
    [Range(0.1f, 1f)] public float jumpCutMultiplier = 0.5f;

    [Header("Landing dust")]
    [Tooltip("Falling at least this fast when landing makes a dust puff.")]
    public float dustMinFallSpeed = 4f;

    Rigidbody2D rb;
    Animator anim;
    SpriteRenderer sr;
    Collider2D body;
    ContactFilter2D groundFilter;

    float horizontal;
    bool jumpHeld;
    bool jumpRising;
    float lastGroundedTime = -1f;
    float lastJumpPressedTime = -1f;
    float jumpLockUntil;
    float controlLockUntil;
    float previousVy;
    bool frozen;

    bool hasIsWalking, hasIsJumping, hasIsFalling;
    readonly ContactPoint2D[] contacts = new ContactPoint2D[8];

    // For PlayerVisual (squash and stretch).
    public event System.Action Jumped;
    public event System.Action<float> Landed; // fall speed

    public bool IsGrounded { get; private set; }

    // +1 facing right, -1 facing left. Used by the camera's look-ahead.
    public float Facing { get; private set; } = 1f;

    public float HorizontalInput => horizontal;

    // Bottom centre of the player's collider (where dust appears).
    public Vector3 Feet => body != null ? new Vector3(body.bounds.center.x, body.bounds.min.y) : transform.position;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        body = GetComponent<Collider2D>();

        // Physics runs 50 times a second, the screen up to 179 (PC) or 60 (phone). Without interpolation the
        // player only moves on physics steps while the camera glides every frame, so the goblin stutters and
        // looks blurry while walking.
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // No friction: otherwise jumping into the side of a platform and holding the direction glues the
        // player to it. Walking and stopping don't need friction, the speed is set every step.
        var slippery = new PhysicsMaterial2D("Player") { friction = 0f, bounciness = 0f };
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.sharedMaterial = slippery;

        // "Grounded" = touching a solid collider below us (contact normal pointing up, 45°-135°).
        // Works for every platform without tags or layers; triggers such as rubies don't count.
        groundFilter = new ContactFilter2D { useTriggers = false };
        groundFilter.SetNormalAngle(45f, 135f);

        if (anim != null)
        {
            foreach (var p in anim.parameters)
            {
                if (p.type != AnimatorControllerParameterType.Bool) continue;
                if (p.name == "isWalking") hasIsWalking = true;
                if (p.name == "isJumping") hasIsJumping = true;
                if (p.name == "isFalling") hasIsFalling = true;
            }
        }
    }

    void Update()
    {
        // Paused (Time.timeScale = 0) or frozen: ignore input so nothing is queued for later.
        if (Time.timeScale == 0f || frozen)
        {
            horizontal = 0f;
            jumpHeld = false;
            TouchInput.ConsumeJumpPressed();
            if (frozen) UpdateAnimator();
            return;
        }

        // Keyboard (arrows / A-D / Space) and touch buttons together.
        horizontal = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + TouchInput.Horizontal, -1f, 1f);

        bool jumpPressed = TouchInput.ConsumeJumpPressed();
        if (Input.GetButtonDown("Jump") || jumpPressed)
            lastJumpPressedTime = Time.time;
        jumpHeld = Input.GetButton("Jump") || TouchInput.JumpHeld || jumpPressed;

        if (horizontal > 0.01f) Face(right: true);
        else if (horizontal < -0.01f) Face(right: false);

        UpdateAnimator();
    }

    void FixedUpdate()
    {
        bool wasGrounded = IsGrounded;
        IsGrounded = Time.time >= jumpLockUntil && rb.IsTouching(groundFilter);
        if (IsGrounded) lastGroundedTime = Time.time;

        // Landing: dust puff if we came down fast enough.
        if (IsGrounded && !wasGrounded)
        {
            if (previousVy <= -dustMinFallSpeed) Fx.Dust(Feet);
            Landed?.Invoke(-previousVy);
        }

        var velocity = rb.linearVelocity;
        if (Time.time >= controlLockUntil)
            velocity.x = horizontal * moveSpeed;

        var platform = IsGrounded ? GroundPlatform() : null;
        bool jumpBuffered = Time.time - lastJumpPressedTime <= jumpBufferTime;
        bool canJump = Time.time - lastGroundedTime <= coyoteTime;
        if (!frozen && jumpBuffered && canJump)
        {
            velocity.y = jumpSpeed;
            lastJumpPressedTime = -1f;
            lastGroundedTime = -1f;
            jumpLockUntil = Time.time + 0.1f; // don't count as grounded while leaving the floor
            IsGrounded = false;
            jumpRising = true;
            SFXscript.PlaySound("jumpsound");
            Jumped?.Invoke();
        }
        else if (platform != null)
        {
            // Ride moving platforms smoothly instead of bouncing on them as they go down.
            velocity.y = platform.Velocity.y;
            velocity.x += platform.Velocity.x;
        }
        else if (jumpRising)
        {
            // Variable height: letting go early cuts the jump short.
            if (velocity.y <= 0f) jumpRising = false;
            else if (!jumpHeld)
            {
                velocity.y *= jumpCutMultiplier;
                jumpRising = false;
            }
        }

        rb.linearVelocity = velocity;
        previousVy = velocity.y;
    }

    // Pushed back when hurt. Horizontal control returns after lockTime seconds.
    public void Knockback(Vector2 velocity, float lockTime = 0.3f)
    {
        rb.linearVelocity = velocity;
        jumpRising = false;
        controlLockUntil = Time.time + lockTime;
        lastGroundedTime = -1f;
    }

    // The moving platform we are standing on, if any.
    MovingPlatform GroundPlatform()
    {
        int n = rb.GetContacts(groundFilter, contacts);
        for (int i = 0; i < n; i++)
        {
            var platform = contacts[i].collider.GetComponentInParent<MovingPlatform>();
            if (platform != null) return platform;
        }
        return null;
    }

    // Bounce up (after stomping a ghost).
    public void Bounce(float upSpeed)
    {
        var v = rb.linearVelocity;
        v.y = upSpeed;
        rb.linearVelocity = v;
        jumpRising = true; // holding jump keeps the full bounce, letting go cuts it
        lastGroundedTime = -1f;
        Jumped?.Invoke();
    }

    // Moves the player (respawn at a checkpoint).
    public void Teleport(Vector3 position)
    {
        rb.position = position;
        transform.position = position;
        rb.linearVelocity = Vector2.zero;
        jumpRising = false;
        previousVy = 0f;
    }

    // Stops all input (level finished, out of hearts, respawning).
    public void Freeze()
    {
        frozen = true;
        horizontal = 0f;
        controlLockUntil = float.MaxValue;
        rb.linearVelocity = new Vector2(0f, Mathf.Min(rb.linearVelocity.y, 0f));
    }

    public void Unfreeze()
    {
        frozen = false;
        controlLockUntil = 0f;
        lastJumpPressedTime = -1f;
    }

    void Face(bool right)
    {
        Facing = right ? 1f : -1f;
        if (sr != null) sr.flipX = !right;
    }

    void UpdateAnimator()
    {
        if (anim == null) return;
        float vy = rb.linearVelocity.y;
        if (hasIsWalking) anim.SetBool("isWalking", IsGrounded && Mathf.Abs(horizontal) > 0.01f);
        if (hasIsJumping) anim.SetBool("isJumping", !IsGrounded && vy > 0.1f);
        if (hasIsFalling) anim.SetBool("isFalling", !IsGrounded && vy < -0.1f);
    }

    // Rubies remove themselves (rubyscript). This used to destroy any CorrectRuby touching the player,
    // including the untagged groundcheck (feet) collider in level 1, so rubies picked up feet first
    // vanished without scoring.

    // True for the player's body and any of its child colliders (groundcheck).
    public static bool IsPlayer(Collider2D c)
    {
        if (c == null) return false;
        if (c.CompareTag("Player") || c.CompareTag("groundT")) return true;
        var rb = c.attachedRigidbody;
        return rb != null && rb.GetComponent<PlayerController>() != null;
    }
}
