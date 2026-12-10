using System.Collections.Generic;
using UnityEngine;

// Small sprites drawn in code (sparkles, dust, hearts, stars, checkpoint flags, background hills),
// so the new effects need no extra art files. Each sprite is made once and cached.
public static class ProcArt
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Circle => Get("circle", 32, 32, (x, y) =>
    {
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f)) * 2f;
        return new Color(1, 1, 1, Mathf.Clamp01((1f - d) * 3f));
    });

    // Soft 4-point sparkle.
    public static Sprite Sparkle => Get("sparkle", 32, 32, (x, y) =>
    {
        float dx = Mathf.Abs(x - 0.5f) * 2f, dy = Mathf.Abs(y - 0.5f) * 2f;
        float star = Mathf.Clamp01(1f - (Mathf.Sqrt(dx) + Mathf.Sqrt(dy)));
        float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2.5f);
        return new Color(1, 1, 1, Mathf.Clamp01(star * 2.5f + core));
    });

    public static Sprite Heart => Get("heart", 64, 64, (x, y) =>
    {
        float px = (x - 0.5f) * 2.6f, py = (y - 0.45f) * 2.6f;
        float a = px * px + py * py - 1f;
        float v = a * a * a - px * px * py * py * py;
        return new Color(1, 1, 1, v <= 0f ? 1f : 0f);
    });

    // 5-point star for the ratings.
    public static Sprite Star => Get("star", 64, 64, (x, y) =>
    {
        Vector2 p = new Vector2(x - 0.5f, y - 0.5f) * 2f;
        float angle = Mathf.Atan2(p.y, p.x) - Mathf.PI / 2f;
        float sector = Mathf.PI * 2f / 5f;
        float t = Mathf.Abs(Mathf.Repeat(angle + sector / 2f, sector) - sector / 2f) / (sector / 2f);
        float radius = Mathf.Lerp(0.95f, 0.42f, t);
        return new Color(1, 1, 1, Mathf.Clamp01((radius - p.magnitude) * 30f));
    });

    // Plain white square (UI panels, slider parts).
    public static Sprite White => Get("white", 4, 4, (x, y) => Color.white);

    // Rounded white rectangle for buttons and panels (9-sliced).
    public static Sprite Rounded
    {
        get
        {
            if (cache.TryGetValue("rounded", out var s) && s != null) return s;
            const int size = 32; const float r = 10f;
            var tex = NewTexture(size, size);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, size - r), cy = Mathf.Clamp(y + 0.5f, r, size - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(r - d + 0.5f));
            }
            tex.SetPixels(px); tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            cache["rounded"] = s;
            return s;
        }
    }

    // Checkpoint flag: white pole + white pennant (tinted by the SpriteRenderer). Pivot at the pole's foot.
    public static Sprite Flag => Get("flag", 32, 64, (x, y) =>
    {
        bool pole = x > 0.12f && x < 0.22f;
        bool cloth = x >= 0.22f && y > 0.6f && y < 0.95f && (x - 0.22f) < (1f - Mathf.Abs(y - 0.775f) / 0.175f) * 0.75f;
        return new Color(1, 1, 1, pole || cloth ? 1f : 0f);
    }, new Vector2(0.17f, 0f), 32f);

    // A seamless strip of rolling hills (white, tinted by the SpriteRenderer). Pivot bottom-centre.
    // Dark jagged crack lines, 1 x 1 unit (CrackingStone).
    public static Sprite Cracks => Get("cracks", 128, 128, (u, v) =>
    {
        Vector2[][] lines =
        {
            new[] { new Vector2(0.42f, 0.98f), new Vector2(0.5f, 0.76f), new Vector2(0.4f, 0.56f), new Vector2(0.53f, 0.34f), new Vector2(0.46f, 0.06f) },
            new[] { new Vector2(0.5f, 0.76f), new Vector2(0.7f, 0.64f), new Vector2(0.8f, 0.42f), new Vector2(0.95f, 0.34f) },
            new[] { new Vector2(0.4f, 0.56f), new Vector2(0.22f, 0.5f), new Vector2(0.06f, 0.3f) },
        };
        var p = new Vector2(u, v);
        float nearest = 1f;
        foreach (var line in lines)
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 a = line[i], ab = line[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                nearest = Mathf.Min(nearest, Vector2.Distance(p, a + ab * t));
            }
        return new Color(0.02f, 0.05f, 0.1f, Mathf.Clamp01((0.02f - nearest) * 100f));
    }, null, 128f);

    public static Sprite Hills(int seed)
    {
        return Get("hills" + seed, 512, 128, (x, y) =>
        {
            float h = 0.45f
                + 0.18f * Mathf.Sin((x * 2f + seed * 0.37f) * Mathf.PI * 2f)
                + 0.10f * Mathf.Sin((x * 5f + seed * 0.71f) * Mathf.PI * 2f)
                + 0.05f * Mathf.Sin((x * 11f + seed * 0.13f) * Mathf.PI * 2f);
            return new Color(1, 1, 1, Mathf.Clamp01((h - y) * 128f));
        }, new Vector2(0.5f, 0f), 64f);
    }

    delegate Color Painter(float u, float v);

    static Sprite Get(string key, int w, int h, Painter paint, Vector2? pivot = null, float ppu = 32f)
    {
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        var tex = NewTexture(w, h);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            px[y * w + x] = paint((x + 0.5f) / w, (y + 0.5f) / h);
        tex.SetPixels(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot ?? new Vector2(0.5f, 0.5f), ppu);
        s.name = key;
        cache[key] = s;
        return s;
    }

    static Texture2D NewTexture(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false)
    {
        filterMode = FilterMode.Bilinear,
        wrapMode = TextureWrapMode.Clamp,
    };
}
