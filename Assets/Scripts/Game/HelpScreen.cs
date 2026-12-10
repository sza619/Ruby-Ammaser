using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The two help pages (scenes "HelpMenu" = how to play, "HelpMenu2" = controls). Builds its UI in code:
// four picture cards, a strip with the star rules or tips, and two big buttons in the bottom corners.
// The example pictures move like the real things: fake rubies wobble and smoke, hidden rubies glint.
// The component and its pictures are placed by the menu Ruby Ammaser > Set Up Help Screens.
public class HelpScreen : MonoBehaviour
{
    public enum Page { Rules, Controls }

    public Page page;
    [Header("Pictures")]
    public Sprite ruby;
    public Sprite cactus, ghost, spider, deadlyPlatform;
    public Sprite leftButton, rightButton, jumpButton;

    static readonly Color PictureArea = new Color(0.42f, 0.28f, 0.6f);
    static readonly Color ButtonBack = new Color(0.09f, 0.06f, 0.13f); // darker than the grey background
    static readonly Color Good = new Color(0.45f, 1f, 0.5f);
    static readonly Color Bad = new Color(1f, 0.5f, 0.45f);
    static readonly Color Smoke = new Color(0.62f, 0.55f, 0.66f);
    static readonly Color Glint = new Color(1f, 0.6f, 0.7f);
    static readonly Color FakeTint = new Color(0.85f, 0.78f, 0.9f); // same as FakeRuby

    const float CardWidth = 222f, CardHeight = 262f, CardY = 62f;

    class Puff { public RectTransform rt; public Image image; public Vector2 area; public float offset, rise; public int cycle = -1; }
    readonly List<Puff> puffs = new List<Puff>();
    RectTransform wobbling;

    void Start()
    {
        UiKit.EnsureEventSystem();
        var safe = UiKit.Canvas("Help UI", 1, transform, fitWhole: true);
        if (page == Page.Rules) BuildRules(safe);
        else BuildControls(safe);
    }

    void BuildRules(RectTransform safe)
    {
        Title(safe, "HOW TO PLAY", "Collect rubies and reach the door!");

        var card = Card(safe, 0, "RUBY", Good, "Pick these up.\n<b>+1 ruby</b>");
        Picture(card, ruby, new Vector2(0f, 28f), new Vector2(76f, 76f));

        card = Card(safe, 1, "FAKE RUBY", Bad, "Wobbles and smokes.\nDon't touch! <b>-1 ruby</b>");
        wobbling = Picture(card, ruby, new Vector2(0f, 24f), new Vector2(76f, 76f), FakeTint);
        AddPuffs(card, new Vector2(0f, 62f), new Vector2(50f, 8f), Smoke, 26f, 3);

        card = Card(safe, 2, "HIDDEN RUBY", Good, "Sparkling cacti and\nspiders. Touch for <b>+1</b>");
        Picture(card, cactus, new Vector2(0f, 14f), new Vector2(100f, 92f));
        UiKit.Text(card, "Hidden ruby!", 17f, new Vector2(0f, 74f), new Vector2(200f, 24f), UiKit.Gold);
        AddPuffs(card, new Vector2(0f, 20f), new Vector2(56f, 70f), Glint, 0f, 5);

        card = Card(safe, 3, "DANGER", Bad, "Ghosts, other cacti and\nspiders, yellow edges:\n<b>-1 heart</b>");
        Picture(card, ghost, new Vector2(-62f, 46f), new Vector2(62f, 62f));
        Picture(card, cactus, new Vector2(0f, 46f), new Vector2(62f, 66f));
        Picture(card, spider, new Vector2(62f, 46f), new Vector2(62f, 62f));
        UiKit.Image(card, "Yellow edge", ProcArt.White, new Vector2(0f, -8f), new Vector2(112f, 27f), new Color(1f, 0.92f, 0.1f));
        Picture(card, deadlyPlatform, new Vector2(0f, -8f), new Vector2(104f, 21f), stretch: true);

        var strip = Strip(safe);
        StarRule(strip, -300f, 1, "Finish the level");
        StarRule(strip, 0f, 2, "Reach the target");
        StarRule(strip, 300f, 3, "Get every ruby");
        string targets = string.Join("     ", Progress.Levels.Select(l => $"{l.title}: {l.required} rubies"));
        UiKit.Text(safe, "<color=#FFD040>Targets</color>     " + targets, 20f, new Vector2(0f, -196f), new Vector2(560f, 30f), Color.white);

        CornerButton(safe, "BACK", 0f, () => SceneFlow.Load("MainMenu"));
        CornerButton(safe, "NEXT", 1f, () => SceneFlow.Load("HelpMenu2"));
    }

    void BuildControls(RectTransform safe)
    {
        Title(safe, "CONTROLS", "Use the buttons on the screen");

        var card = Card(safe, 0, "MOVE", Good, "Hold an arrow to\nwalk left or right");
        Picture(card, leftButton, new Vector2(-44f, 28f), new Vector2(74f, 74f));
        Picture(card, rightButton, new Vector2(44f, 28f), new Vector2(74f, 74f));

        card = Card(safe, 1, "JUMP", Good, "Tap for a small hop,\nhold to jump higher");
        Picture(card, jumpButton, new Vector2(0f, 28f), new Vector2(88f, 88f));

        card = Card(safe, 2, "HEARTS", Bad, "You have 3 per level.\nLose them all and you\nstart the level again");
        for (int i = -1; i <= 1; i++)
            UiKit.Image(card, "Heart", ProcArt.Heart, new Vector2(i * 52f, 28f), new Vector2(46f, 46f), Fx.RubyRed);

        card = Card(safe, 3, "FLAGS", Good, "Touch a flag to save\nyour place. Falling\nbrings you back to it");
        UiKit.Image(card, "Flag", ProcArt.Flag, new Vector2(0f, 28f), new Vector2(44f, 88f), Fx.RubyRed);

        var strip = Strip(safe);
        UiKit.Text(strip, "<color=#FFD040>Tip:</color> land on top of a ghost to pop it!", 22f, Vector2.zero, new Vector2(900f, 40f), Color.white);
        UiKit.Text(safe, "Keyboard: A / D or arrows to move, Space to jump", 18f, new Vector2(0f, -196f), new Vector2(520f, 30f), Color.white);

        CornerButton(safe, "MENU", 0f, () => SceneFlow.Load("MainMenu"));
        CornerButton(safe, "PREVIOUS", 1f, () => SceneFlow.Load("HelpMenu"));
    }

    void Title(RectTransform safe, string title, string subtitle)
    {
        UiKit.Text(safe, title, 38f, new Vector2(0f, 242f), new Vector2(700f, 46f), UiKit.MenuYellow);
        UiKit.Text(safe, subtitle, 21f, new Vector2(0f, 210f), new Vector2(800f, 30f), Color.white);
    }

    RectTransform Card(RectTransform safe, int index, string title, Color titleColor, string text)
    {
        var card = UiKit.Image(safe, title, ProcArt.Rounded, new Vector2((index - 1.5f) * (CardWidth + 12f), CardY),
            new Vector2(CardWidth, CardHeight), UiKit.Panel).rectTransform;
        // Lighter patch behind the pictures, so dark ones (the spider) stand out.
        UiKit.Image(card, "Picture area", ProcArt.Rounded, new Vector2(0f, 28f), new Vector2(CardWidth - 16f, 122f), PictureArea);
        UiKit.Text(card, title, 25f, new Vector2(0f, 107f), new Vector2(CardWidth - 10f, 34f), titleColor);
        UiKit.Text(card, text, 18.5f, new Vector2(0f, -80f), new Vector2(CardWidth - 8f, 90f), Color.white);
        return card;
    }

    static RectTransform Strip(RectTransform safe)
        => UiKit.Image(safe, "Strip", ProcArt.Rounded, new Vector2(0f, -124f), new Vector2(924f, 88f), UiKit.Panel).rectTransform;

    static void StarRule(RectTransform strip, float x, int stars, string text)
    {
        UiKit.Stars(strip, new Vector2(x, 17f), 32f, stars);
        UiKit.Text(strip, text, 20f, new Vector2(x, -21f), new Vector2(290f, 30f), Color.white);
    }

    // Pinned to a bottom corner of the safe area. side: 0 = left, 1 = right.
    static void CornerButton(RectTransform safe, string label, float side, UnityEngine.Events.UnityAction onClick)
    {
        var button = UiKit.MenuButton(safe, label, Vector2.zero, new Vector2(180f, 62f), 25f, onClick);
        button.image.color = ButtonBack;
        var rt = (RectTransform)button.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(side, 0f);
        rt.anchoredPosition = new Vector2(side > 0f ? -18f : 18f, 14f);
    }

    // Shows a sprite so that its drawing (not its empty border) fills the box. Many of the game's pictures are
    // small drawings on a large transparent canvas; the sprite's mesh follows the drawing.
    static RectTransform Picture(Transform parent, Sprite sprite, Vector2 position, Vector2 box, Color? color = null, bool stretch = false)
    {
        var holder = UiKit.Centered(sprite != null ? sprite.name : "Missing picture", parent, position, box);
        if (sprite == null) return holder;
        Vector2 min = sprite.vertices[0], max = min;
        foreach (var v in sprite.vertices) { min = Vector2.Min(min, v); max = Vector2.Max(max, v); }
        var scale = new Vector2(box.x / (max.x - min.x), box.y / (max.y - min.y));
        if (!stretch) scale = Vector2.one * Mathf.Min(scale.x, scale.y);
        var offset = (Vector2)sprite.bounds.center - (min + max) / 2f;
        UiKit.Image(holder, "Picture", sprite, offset * scale, sprite.rect.size / sprite.pixelsPerUnit * scale, color ?? Color.white);
        return holder;
    }

    void AddPuffs(RectTransform card, Vector2 center, Vector2 area, Color color, float rise, int count)
    {
        var holder = UiKit.Centered("Sparkles", card, center, Vector2.zero);
        for (int i = 0; i < count; i++)
        {
            var image = UiKit.Image(holder, "Sparkle", ProcArt.Sparkle, Vector2.zero, new Vector2(20f, 20f), color);
            puffs.Add(new Puff { rt = image.rectTransform, image = image, area = area, offset = i / (float)count, rise = rise });
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !SceneFlow.IsLoading) // Android Back button
            SceneFlow.Load(page == Page.Rules ? "MainMenu" : "HelpMenu");

        float time = Time.unscaledTime;
        if (wobbling != null) wobbling.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 2f) * 8f);
        foreach (var p in puffs)
        {
            float t = time / 1.5f + p.offset;
            int cycle = Mathf.FloorToInt(t);
            t -= cycle;
            if (cycle != p.cycle) // a new sparkle somewhere else
            {
                p.cycle = cycle;
                p.rt.anchoredPosition = new Vector2(Random.Range(-0.5f, 0.5f) * p.area.x, Random.Range(-0.5f, 0.5f) * p.area.y);
            }
            p.rt.anchoredPosition += Vector2.up * p.rise * Time.unscaledDeltaTime / 1.5f;
            float strength = Mathf.Sin(t * Mathf.PI);
            p.rt.localScale = Vector3.one * (0.4f + 0.8f * strength);
            var c = p.image.color;
            c.a = strength;
            p.image.color = c;
        }
    }
}
