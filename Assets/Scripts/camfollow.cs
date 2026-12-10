using UnityEngine;

// Smooth camera: follows the player, looks ahead in the walking direction, stays inside the level
// (doesn't show past the first and last platforms or below the start height), and can shake.
public class camfollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset;

    [Header("Smoothing")]
    public float smoothTime = 0.15f;
    [Tooltip("How far ahead (world units) the camera looks in the walking direction.")]
    public float lookAhead = 2.5f;
    public float lookAheadSmoothTime = 0.5f;

    [Header("Level edges")]
    public bool clampToLevel = true;
    [Tooltip("How far below its starting height the camera may go.")]
    public float maxDropBelowStart = 0.5f;

    static camfollow main;

    Camera cam;
    PlayerController player;
    Vector3 velocity;
    Vector3 basePosition;
    float look, lookVelocity;
    float minX = float.NegativeInfinity, maxX = float.PositiveInfinity, minY = float.NegativeInfinity;
    float shakeAmount, shakeTime, shakeDuration;

    public static void ShakeMain(float amount, float duration)
    {
        if (main != null) main.Shake(amount, duration);
    }

    public static void SnapMain()
    {
        if (main != null) main.Snap();
    }

    public void Shake(float amount, float duration)
    {
        shakeAmount = shakeTime > 0f ? Mathf.Max(shakeAmount, amount) : amount;
        shakeDuration = Mathf.Max(duration, 0.01f);
        shakeTime = shakeDuration;
    }

    void Awake()
    {
        main = this;
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        if (target == null) return;
        player = target.GetComponent<PlayerController>();
        if (clampToLevel) FindLevelEdges();
        Snap();
    }

    // Left/right edges = the outermost solid colliders except the very wide pit floor.
    void FindLevelEdges()
    {
        float left = float.PositiveInfinity, right = float.NegativeInfinity;
        foreach (var c in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (c.isTrigger || c.attachedRigidbody != null && c.attachedRigidbody.transform == target) continue;
            var b = c.bounds;
            if (b.size.x >= 20f) continue; // the pit floor spans the whole level
            left = Mathf.Min(left, b.min.x);
            right = Mathf.Max(right, b.max.x);
        }
        if (left < right)
        {
            minX = left;
            maxX = right;
        }
        minY = target.position.y + offset.y - maxDropBelowStart;
    }

    public void Snap()
    {
        if (target == null) return;
        look = 0f;
        lookVelocity = 0f;
        velocity = Vector3.zero;
        basePosition = Clamp(target.position + offset);
        transform.position = basePosition;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Look ahead only while walking, so standing still doesn't drift the view.
        if (player != null && Mathf.Abs(player.HorizontalInput) > 0.01f)
            look = Mathf.SmoothDamp(look, player.Facing * lookAhead, ref lookVelocity, lookAheadSmoothTime);

        var desired = Clamp(target.position + offset + Vector3.right * look);
        basePosition = Vector3.SmoothDamp(basePosition, desired, ref velocity, smoothTime);

        var shake = Vector3.zero;
        if (shakeTime > 0f)
        {
            shakeTime -= Time.unscaledDeltaTime;
            float strength = Mathf.Clamp01(shakeTime / shakeDuration);
            shake = (Vector3)(Random.insideUnitCircle * shakeAmount * strength);
        }
        transform.position = basePosition + shake;
    }

    Vector3 Clamp(Vector3 p)
    {
        if (!clampToLevel || cam == null || !cam.orthographic) return p;
        float halfWidth = cam.orthographicSize * cam.aspect;
        if (maxX - minX <= halfWidth * 2f) p.x = (minX + maxX) / 2f;
        else p.x = Mathf.Clamp(p.x, minX + halfWidth, maxX - halfWidth);
        p.y = Mathf.Max(p.y, minY);
        return p;
    }
}
