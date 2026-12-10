using TMPro;
using UnityEngine;

// One-shot visual effects made from plain SpriteRenderers (no particle assets needed).
public static class Fx
{
    public static readonly Color RubyRed = new Color(1f, 0.25f, 0.35f);
    const int SortingOrder = 50;

    // Ruby pickup: a burst of sparkles.
    public static void Sparkle(Vector3 position, Color color, int count = 12)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (i + Random.value * 0.5f) / count * Mathf.PI * 2f;
            var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(2f, 4f);
            var c = Color.Lerp(color, Color.white, Random.value * 0.6f);
            Spawn(ProcArt.Sparkle, position, velocity, -2f, Random.Range(0.35f, 0.6f), Random.Range(0.25f, 0.45f), c);
        }
    }

    // Landing: small grey puffs that drift sideways along the floor.
    public static void Dust(Vector3 feet, int count = 8)
    {
        for (int i = 0; i < count; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            var velocity = new Vector2(side * Random.Range(1f, 2.5f), Random.Range(0.2f, 0.8f));
            var c = new Color(0.85f, 0.8f, 0.75f, 0.8f);
            Spawn(ProcArt.Circle, feet + new Vector3(side * 0.1f, 0.05f), velocity, 0f,
                Random.Range(0.3f, 0.45f), Random.Range(0.2f, 0.35f), c, grow: 1.8f);
        }
    }

    // Floating text such as "+1" that rises and fades.
    public static void FloatingText(Vector3 position, string text, Color color)
    {
        var go = new GameObject("FloatingText");
        go.transform.position = position + Vector3.up * 0.4f;
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = new Color32(0, 0, 0, 200);
        tmp.sortingOrder = SortingOrder + 1;
        tmp.rectTransform.sizeDelta = new Vector2(4f, 1.5f);
        go.AddComponent<FxFloatingText>();
    }

    static void Spawn(Sprite sprite, Vector3 position, Vector2 velocity, float gravity, float life, float size,
        Color color, float grow = 0.3f)
    {
        var go = new GameObject("Fx");
        go.transform.position = new Vector3(position.x, position.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = SortingOrder;
        var p = go.AddComponent<FxParticle>();
        p.Init(velocity, gravity, life, size, grow);
    }
}

public class FxParticle : MonoBehaviour
{
    Vector2 velocity;
    float gravity, life, age, size, grow, spin;
    SpriteRenderer sr;
    Color baseColor;

    public void Init(Vector2 velocity, float gravity, float life, float size, float grow)
    {
        this.velocity = velocity;
        this.gravity = gravity;
        this.life = life;
        this.size = size;
        this.grow = grow;
        spin = Random.Range(-360f, 360f);
        sr = GetComponent<SpriteRenderer>();
        baseColor = sr.color;
        transform.localScale = Vector3.one * size;
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / life;
        if (t >= 1f) { Destroy(gameObject); return; }

        velocity.y += gravity * Time.deltaTime;
        velocity *= 1f - 3f * Time.deltaTime; // drag
        transform.position += (Vector3)(velocity * Time.deltaTime);
        transform.Rotate(0f, 0f, spin * Time.deltaTime);
        transform.localScale = Vector3.one * size * Mathf.Lerp(1f, grow, t);
        var c = baseColor;
        c.a *= 1f - t * t;
        sr.color = c;
    }
}

public class FxFloatingText : MonoBehaviour
{
    const float Life = 0.8f;
    float age;
    TextMeshPro tmp;
    Color baseColor;

    void Start()
    {
        tmp = GetComponent<TextMeshPro>();
        baseColor = tmp.color;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= Life) { Destroy(gameObject); return; }
        float t = age / Life;
        transform.position += Vector3.up * (1.5f * (1f - t)) * Time.deltaTime;
        transform.localScale = Vector3.one * (t < 0.15f ? Mathf.Lerp(0.6f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, (t - 0.15f) * 4f));
        var c = baseColor;
        c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        tmp.color = c;
    }
}
