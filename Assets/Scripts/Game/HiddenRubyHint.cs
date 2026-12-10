using TMPro;
using UnityEngine;

// On an obstacle that is secretly a ruby (tag CorrectRuby, e.g. some cacti). Added by LevelManager.
// It glints now and then, and a "Hidden ruby!" label fades in above it when the player comes near,
// so players can tell it apart from the cacti that hurt.
public class HiddenRubyHint : MonoBehaviour
{
    const float ShowDistance = 6f;
    static readonly Color Glint = new Color(1f, 0.35f, 0.45f);

    Transform player;
    Renderer body;
    Collider2D shape;
    TextMeshPro label;
    float nextGlint;

    void Start()
    {
        var pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) player = pc.transform;
        body = GetComponent<Renderer>();
        shape = GetComponent<Collider2D>();

        var go = new GameObject("HiddenRubyHint"); // not parented: the obstacle may be scaled oddly
        go.transform.position = LabelPosition();
        label = go.AddComponent<TextMeshPro>();
        label.text = "Hidden ruby!\n<size=75%>touch to collect</size>";
        label.fontSize = 3f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(1f, 0.85f, 0.3f, 0f);
        label.outlineWidth = 0.2f;
        label.outlineColor = new Color32(0, 0, 0, 220);
        label.sortingOrder = 40;
        label.rectTransform.sizeDelta = new Vector2(6f, 2f);
        nextGlint = Time.time + Random.value;
    }

    void Update()
    {
        if (label == null) return;
        label.transform.position = LabelPosition(); // spiders move
        if (player != null)
        {
            float distance = Mathf.Abs(label.transform.position.x - player.position.x);
            var c = label.color;
            c.a = Mathf.MoveTowards(c.a, distance < ShowDistance ? 1f : 0f, Time.deltaTime * 3f);
            label.color = c;
        }

        if (body != null && Time.time >= nextGlint)
        {
            nextGlint = Time.time + 1.4f + Random.value * 0.8f;
            var b = body.bounds;
            var at = b.center + new Vector3(Random.Range(-0.3f, 0.3f) * b.size.x, Random.Range(0f, 0.4f) * b.size.y);
            Fx.Sparkle(at, Glint, 4);
        }
    }

    // Just above the obstacle, with a gentle bob.
    Vector3 LabelPosition()
    {
        // The collider, not the picture: the pictures have empty space on top, which put the label behind the hearts.
        var top = shape != null ? new Vector3(shape.bounds.center.x, shape.bounds.max.y) : transform.position;
        return top + Vector3.up * (0.15f + 0.06f * Mathf.Sin(Time.time * 2.5f));
    }

    // Collected: rubyscript destroys this GameObject; take the label with it.
    void OnDestroy()
    {
        if (label != null) Destroy(label.gameObject);
    }
}
