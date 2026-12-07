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

    Rigidbody2D rb;
    Animator anim;
    SpriteRenderer sr;
    ContactFilter2D groundFilter;

    float horizontal;
    float lastGroundedTime = -1f;
    float lastJumpPressedTime = -1f;
    float jumpLockUntil;

    bool hasIsWalking, hasIsJumping, hasIsFalling;

    public bool IsGrounded { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();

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
        // Paused (Time.timeScale = 0): ignore input so nothing is queued for when the game resumes.
        if (Time.timeScale == 0f)
        {
            horizontal = 0f;
            TouchInput.ConsumeJumpPressed();
            return;
        }

        // Keyboard (arrows / A-D / Space) and touch buttons together.
        horizontal = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + TouchInput.Horizontal, -1f, 1f);

        bool jumpPressed = TouchInput.ConsumeJumpPressed();
        if (Input.GetButtonDown("Jump") || jumpPressed)
            lastJumpPressedTime = Time.time;

        if (horizontal > 0.01f) Face(right: true);
        else if (horizontal < -0.01f) Face(right: false);

        UpdateAnimator();
    }

    void FixedUpdate()
    {
        IsGrounded = Time.time >= jumpLockUntil && rb.IsTouching(groundFilter);
        if (IsGrounded) lastGroundedTime = Time.time;

        var velocity = rb.linearVelocity;
        velocity.x = horizontal * moveSpeed;

        bool jumpBuffered = Time.time - lastJumpPressedTime <= jumpBufferTime;
        bool canJump = Time.time - lastGroundedTime <= coyoteTime;
        if (jumpBuffered && canJump)
        {
            velocity.y = jumpSpeed;
            lastJumpPressedTime = -1f;
            lastGroundedTime = -1f;
            jumpLockUntil = Time.time + 0.1f; // don't count as grounded while leaving the floor
            IsGrounded = false;
            SFXscript.PlaySound("jumpsound");
        }

        rb.linearVelocity = velocity;
    }

    void Face(bool right)
    {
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

    // Kept from PlayerMovement: picking up a correct ruby removes it.
    // (rubyscript on the ruby adds the score.)
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("CorrectRuby"))
            Destroy(other.gameObject);
    }
}
