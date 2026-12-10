using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only: Ruby Ammaser > Build Level 3. Makes "GameScene 2" (level 3, Frozen Cavern) and its intro
// screen "level 3 text scene" from the level 2 scenes and the layout below, and adds both to the build list.
// The result is a normal scene: edit it by hand afterwards. Running this again REPLACES it (it asks first).
//
// In the layout x is the world position and h is the height above the ground (world y = GroundTop + h).
// 25 rubies: 19 plain + 1 secret + 5 hidden in obstacles. The target (18) is in Progress.Levels.
public static class Level3Setup
{
    const string Level2 = "Assets/Scenes/GameScene 1.unity", Level3 = "Assets/Scenes/GameScene 2.unity";
    const string Intro2 = "Assets/Scenes/level 2 text scene.unity", Intro3 = "Assets/Scenes/level 3 text scene.unity";
    const string Art = "Assets/characters/level3/";
    const float GroundTop = -4f;
    const int ExpectedRubies = 25;

    // Pixels per world unit: how big each picture is in the level.
    static readonly (string file, float ppu)[] Pictures =
    {
        ("bg-3", 79.4f), ("ice_hills", 80f), ("ice_platform_long", 160f), ("ice_platform_small", 160f),
        ("ice_end_left", 160f), ("ice_end_right", 160f), ("ice_moving", 248f), ("ice_deadly", 248f),
        ("ice_crystal", 282f), ("ice_bat", 400f), ("ice_bat_2", 400f), ("ice_spider", 340f),
        ("ice_door", 175f), ("icicle", 385f), ("ice_thread", 8f),
    };

    static Transform part;                        // parent of the objects being made
    static GameObject rubyTemplate, fakeTemplate; // from level 2

    [MenuItem("Ruby Ammaser/Build Level 3", true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Ruby Ammaser/Build Level 3")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!Application.isBatchMode)
        {
            if (File.Exists(Level3) && !EditorUtility.DisplayDialog("Build Level 3",
                    "Level 3 already exists. Build it again from the layout? Changes made by hand in GameScene 2 will be lost.",
                    "Replace it", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        }
        string startScene = SceneManager.GetActiveScene().path;

        foreach (var p in Pictures) Import(p.file, p.ppu);
        BuildIntro();
        BuildLevel();
        BuildScenesSetup.SetBuildScenes();

        if (!string.IsNullOrEmpty(startScene) && File.Exists(startScene)) EditorSceneManager.OpenScene(startScene);
        Debug.Log("Build Level 3: done.");
    }

    // ---------------------------------------------------------------- the layout

    static void Layout()
    {
        Part("Part 1 - Cave entrance");
        Ground(-24f, 30f);
        Ruby(-22f, 1f, secret: true); // off-screen, to the left of the start
        Ruby(4f, 1f);
        Bat(5f, 11f, 1.5f, 1.8f); // the first one: lots of room to stomp it
        Ruby(11f, 4f);
        Icicle(17f); Ruby(17f, 1f);
        Crystal(24f, 0.85f); Ruby(24f, 5f);
        Flag(28f);

        // No bats here: the player is almost 3 units tall, so a bat over a gap blocks every jump.
        Part("Part 2 - Broken bridge");
        Stone(36f, 0f);
        Stone(43.5f, 1f, cracking: true); Ruby(43.5f, 2.2f);
        Fake(47.3f, 4.2f);
        Stone(51f, 0.5f); Ruby(51f, 6.2f);
        Stone(58.5f, 1.5f, cracking: true);
        Ruby(62.2f, 4f);
        Stone(66f, 0.5f);
        Stone(73.5f, 1f, cracking: true); Ruby(73.5f, 2.4f);

        Part("Part 3 - Crystal hall");
        Ground(79f, 150f);
        Flag(81.5f);
        Fake(86f, 1f);
        Crystal(90f, 0.8f); Ruby(90f, 5f);
        HiddenCrystal(96f, 0.8f);
        Spider(101f, 1.3f, 6f, 2.5f);
        Fake(106f, 1f);
        Crystal(109f, 0.9f);
        HiddenCrystal(113f, 0.9f);
        Ruby(118f, 1f);
        Icicle(122f);
        Spider(126f, 1.8f, 4.2f, 1.6f, hiddenRuby: true);
        Crystal(131f, 0.8f); Crystal(133.2f, 0.95f); Ruby(132.1f, 5.8f);
        Fake(137f, 1f);
        Ruby(140.5f, 1f);
        Bat(141f, 146.5f, 1.5f, 1.8f);
        HiddenCrystal(144f, 0.75f);
        Flag(148f);

        Part("Part 4 - The shaft");
        Mover(155f, -1f, 2.5f, 2.5f, 0f);
        DeadlyMover(160.5f, -2.3f, 3.5f, 2f, 3f); // a full jump clears it
        Mover(166f, -1f, 3f, 2.5f, 1.5f); Ruby(166f, 5.5f);
        Stone(173f, 1f); Ruby(173f, 2.2f);
        Mover(180f, -1f, 3f, 2.5f, 0f); Ruby(180f, 6f);
        DeadlyMover(185.5f, -2.3f, 3.5f, 2f, -1f);
        Mover(191f, -1f, 2.5f, 2.5f, 2f); Ruby(194.5f, 4f);
        Mover(198f, -1f, 3f, 3f, 0f);

        Part("Part 5 - Final run");
        Ground(203f, 269f);
        Flag(206f);
        Icicle(211f); Ruby(212.5f, 1f); Icicle(214f);
        Crystal(219f, 0.8f);
        Bat(223.5f, 232f, 1.5f, 2.5f);
        Fake(227f, 1f);
        HiddenCrystal(234f, 0.85f);
        Crystal(238f, 0.85f); Ruby(238f, 5f);
        Spider(245.5f, 1.3f, 6f, 3f);
        Fake(248.5f, 3f);
        Ruby(251.5f, 1f);
        Icicle(254.5f);
        Fake(258f, 1f);
    }

    const float DoorX = 264f;

    // ---------------------------------------------------------------- scenes

    static void BuildIntro()
    {
        AssetDatabase.DeleteAsset(Intro3);
        AssetDatabase.CopyAsset(Intro2, Intro3);
        var scene = EditorSceneManager.OpenScene(Intro3, OpenSceneMode.Single);
        foreach (var text in All<TMP_Text>(scene)) if (text.text.Trim() == "LEVEL 2") text.text = "LEVEL 3";
        foreach (var image in All<Image>(scene).Where(i => i.name == "Panel"))
        {
            image.sprite = Pic("bg-3");
            image.type = Image.Type.Simple;
            image.color = new Color(0.5f, 0.55f, 0.65f);
        }
        foreach (var go in All<togamescene1>(scene)) go.levelScene = "GameScene 2";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void BuildLevel()
    {
        AssetDatabase.DeleteAsset(Level3);
        AssetDatabase.CopyAsset(Level2, Level3);
        var scene = EditorSceneManager.OpenScene(Level3, OpenSceneMode.Single);

        var roots = scene.GetRootGameObjects();
        var player = roots.First(r => r.GetComponent<PlayerController>() != null);
        var pit = roots.First(r => r.name == "movingplatformbig (1)");
        var door = roots.First(r => r.CompareTag("Vdoor"));
        rubyTemplate = roots.First(r => r.name == "Ruby (7)");
        fakeTemplate = roots.First(r => r.name == "defectruby");
        var old = roots.Where(r => r != player && r != pit && r != door && r.GetComponentInChildren<Canvas>(true) == null
            && r.GetComponent<Camera>() == null && r.name != "ScoreManager" && r.name != "SoundManager" && r.name != "EventSystem").ToList();

        // Camera background
        var cam = roots.First(r => r.GetComponent<Camera>() != null);
        var bg = cam.GetComponentsInChildren<SpriteRenderer>(true).First();
        bg.name = "bg-3";
        bg.sprite = Pic("bg-3");
        bg.color = new Color(0.65f, 0.68f, 0.76f);
        bg.transform.localScale = Vector3.one;
        bg.transform.localPosition = new Vector3(0f, 0f, bg.transform.localPosition.z);

        player.transform.position = new Vector3(-8.13f, GroundTop + 1.6f, 0f);
        pit.name = "Pit floor";
        pit.GetComponent<SpriteRenderer>().color = new Color(0.45f, 0.65f, 0.85f);

        var doorSr = door.GetComponent<SpriteRenderer>();
        doorSr.sprite = Pic("ice_door");
        door.transform.localScale = Vector3.one;
        door.transform.position = new Vector3(DoorX, GroundTop + doorSr.sprite.bounds.extents.y - 0.1f, 0f);
        var doorBox = door.GetComponent<BoxCollider2D>();
        doorBox.isTrigger = true;
        doorBox.size = new Vector2(1.4f, 2.6f);
        doorBox.offset = new Vector2(0f, -0.6f);

        var theme = new GameObject("LevelTheme").AddComponent<LevelTheme>();
        theme.hills = Pic("ice_hills");
        theme.hillsColor = new Color(0.4f, 0.48f, 0.62f);

        Layout();
        foreach (var go in old) Object.DestroyImmediate(go);

        int rubies = GameObject.FindGameObjectsWithTag("CorrectRuby").Length;
        if (rubies != ExpectedRubies) Debug.LogError($"Build Level 3: {rubies} rubies, expected {ExpectedRubies}");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Build Level 3: {rubies} rubies, {GameObject.FindGameObjectsWithTag("WrongRuby").Length} fakes");
    }

    // ---------------------------------------------------------------- pieces

    static void Part(string name) => part = new GameObject(name).transform;

    static void Ground(float left, float right)
    {
        var middle = Pic("ice_platform_long");
        var leftEnd = Pic("ice_end_left");
        var rightEnd = Pic("ice_end_right");
        float endL = leftEnd.bounds.size.x, endR = rightEnd.bounds.size.x;
        const float snow = 17f / 160f; // the walking line is a little below the top of the picture
        float y = GroundTop + snow - middle.bounds.extents.y;

        var go = Make("Ground", middle, (left + endL + right - endR) / 2f, y, 2);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(right - endR - left - endL, middle.bounds.size.y);
        go.tag = "forJumping";
        var box = go.AddComponent<BoxCollider2D>();
        box.autoTiling = false;
        box.size = new Vector2(right - left, 1.5f);
        box.offset = new Vector2((left + right) / 2f - go.transform.position.x, GroundTop - 0.75f - y);

        // A hair of overlap, so no gap shows between the pieces.
        Make("Ground end left", leftEnd, left + endL / 2f + 0.01f, GroundTop + snow - leftEnd.bounds.extents.y, 2).transform.SetParent(go.transform, true);
        Make("Ground end right", rightEnd, right - endR / 2f - 0.01f, GroundTop + snow - rightEnd.bounds.extents.y, 2).transform.SetParent(go.transform, true);
    }

    static void Stone(float x, float h, bool cracking = false)
    {
        const float width = 3.2f;
        var go = Platform(cracking ? "Cracking stone" : "Stone", "ice_platform_small", x, h, width, 16f / 350f);
        if (cracking) go.AddComponent<CrackingStone>();
    }

    static void Mover(float x, float low, float high, float speed, float start)
    {
        var go = Platform("Moving platform", "ice_moving", x, start, 4.2f, 0.06f);
        Move(go, start, low, high, speed);
    }

    static void DeadlyMover(float x, float low, float high, float speed, float start)
    {
        var go = Platform("Spiked platform", "ice_deadly", x, start, 3f, 0.1f);
        go.tag = "ground"; // hurts
        var box = go.GetComponent<BoxCollider2D>();
        var size = go.GetComponent<SpriteRenderer>().sprite.bounds.size;
        box.size = new Vector2(size.x * 0.88f, size.y * 0.8f);
        box.offset = Vector2.zero;
        Move(go, start, low, high, speed);
    }

    // The heights are for the platform's top, MovingPlatform wants its transform.
    static void Move(GameObject go, float start, float low, float high, float speed)
    {
        float toTransform = go.transform.position.y - start;
        var m = go.AddComponent<MovingPlatform>();
        m.minY = low + toTransform;
        m.maxY = high + toTransform;
        m.speed = speed;
    }

    // topInset: how far the walking line is below the top of the picture, as a share of its height.
    static GameObject Platform(string name, string picture, float x, float h, float width, float topInset)
    {
        var sprite = Pic(picture);
        float scale = width / sprite.bounds.size.x;
        var size = sprite.bounds.size;
        float top = size.y * (0.5f - topInset); // walking line above the centre, before scaling
        var go = Make(name, sprite, x, GroundTop + h - top * scale, 2);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        go.tag = "forJumping";
        var box = go.AddComponent<BoxCollider2D>();
        float thick = size.y * 0.55f;
        box.size = new Vector2(size.x * 0.96f, thick);
        box.offset = new Vector2(0f, top - thick / 2f);
        return go;
    }

    static void Ruby(float x, float h, bool secret = false)
    {
        var go = Object.Instantiate(rubyTemplate, part);
        go.name = secret ? "Ruby secret" : "Ruby";
        go.transform.position = new Vector3(x, GroundTop + h, 0f);
        go.GetComponent<SpriteRenderer>().sortingOrder = 3;
        go.GetComponent<rubyscript>().secret = secret;
    }

    static void Fake(float x, float h)
    {
        var go = Object.Instantiate(fakeTemplate, part);
        go.name = "defectruby";
        go.transform.position = new Vector3(x, GroundTop + h, 0f);
        go.transform.localScale = rubyTemplate.transform.localScale;
        go.GetComponent<SpriteRenderer>().sortingOrder = 3;
        go.GetComponent<Collider2D>().isTrigger = true;
    }

    static GameObject Crystal(float x, float scale)
    {
        var sprite = Pic("ice_crystal");
        var go = Make("Crystal", sprite, x, GroundTop + sprite.bounds.extents.y * scale - 0.12f, 1);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        go.tag = "ground"; // hurts
        var c = go.AddComponent<CapsuleCollider2D>();
        c.size = new Vector2(sprite.bounds.size.x * 0.6f, sprite.bounds.size.y * 0.85f);
        c.offset = new Vector2(0f, -sprite.bounds.size.y * 0.05f);
        return go;
    }

    static void HiddenCrystal(float x, float scale)
    {
        var go = Crystal(x, scale);
        go.name = "Crystal hidden"; // LevelManager makes CorrectRuby obstacles collectable and adds the label
        go.tag = "CorrectRuby";
        go.GetComponent<Collider2D>().isTrigger = true;
    }

    static void Spider(float x, float low, float high, float speed, bool hiddenRuby = false)
    {
        var sprite = Pic("ice_spider");
        var go = Make(hiddenRuby ? "Spider hidden" : "Spider", sprite, x, GroundTop + high - 0.5f, 3);
        go.tag = hiddenRuby ? "CorrectRuby" : "ground";
        var c = go.AddComponent<CapsuleCollider2D>();
        c.isTrigger = true;
        c.size = new Vector2(sprite.bounds.size.x * 0.65f, sprite.bounds.size.y * 0.7f);
        var m = go.AddComponent<SpiderMovement>();
        m.minY = GroundTop + low;
        m.maxY = GroundTop + high;
        m.speed = speed;

        var thread = Make("Thread", Pic("ice_thread"), x, go.transform.position.y + 5.5f, 2);
        thread.GetComponent<SpriteRenderer>().color = new Color(0.8f, 0.93f, 1f, 0.6f);
        thread.transform.localScale = new Vector3(0.05f, 10f, 1f);
        thread.transform.SetParent(go.transform, true);
    }

    // Keep bats low and over solid ground, so the player can stomp them.
    static void Bat(float minX, float maxX, float h, float speed)
    {
        const float scale = 0.8f;
        var sprite = Pic("ice_bat");
        var go = Make("Bat", sprite, (minX + maxX) / 2f, GroundTop + h, 3);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        go.tag = "ground"; // hurts, but can be stomped
        var c = go.AddComponent<CapsuleCollider2D>();
        c.isTrigger = true;
        c.direction = CapsuleDirection2D.Horizontal;
        c.size = new Vector2(sprite.bounds.size.x * 0.6f, sprite.bounds.size.y * 0.6f);
        var bat = go.AddComponent<BatPatrol>();
        bat.minX = minX;
        bat.maxX = maxX;
        bat.speed = speed;
        bat.bobHeight = 0.2f;
        bat.wingsUp = sprite;
        bat.wingsDown = Pic("ice_bat_2");
    }

    static void Icicle(float x)
    {
        const float top = 5.4f;
        var sprite = Pic("icicle");
        var go = Make("Icicle", sprite, x, GroundTop + top - sprite.bounds.extents.y, 3);
        go.tag = "ground"; // hurts, but only while falling (FallingIcicle turns the collider on)
        var c = go.AddComponent<CapsuleCollider2D>();
        c.isTrigger = true;
        c.size = new Vector2(sprite.bounds.size.x * 0.55f, sprite.bounds.size.y * 0.85f);
        go.AddComponent<FallingIcicle>();

        // The rock it hangs from: only a picture, the player can jump through it.
        var rock = Pic("ice_platform_small");
        var ledge = Make("Icicle ledge", rock, x, GroundTop + top + rock.bounds.extents.y * 0.6f - 0.15f, 0);
        ledge.transform.localScale = new Vector3(0.75f, 0.6f, 1f);
        ledge.GetComponent<SpriteRenderer>().flipY = true;
        ledge.GetComponent<SpriteRenderer>().color = new Color(0.4f, 0.48f, 0.62f);
    }

    static void Flag(float x)
    {
        var go = new GameObject("Checkpoint");
        go.transform.SetParent(part, false);
        go.transform.position = new Vector3(x, GroundTop, 0f);
        go.AddComponent<Checkpoint>();
    }

    static GameObject Make(string name, Sprite sprite, float x, float y, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(part, false);
        go.transform.position = new Vector3(x, y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return go;
    }

    // ---------------------------------------------------------------- helpers

    static T[] All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

    static Sprite Pic(string file)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + file + ".png");
        if (sprite == null) throw new FileNotFoundException("Build Level 3: missing picture " + Art + file + ".png");
        return sprite;
    }

    static void Import(string file, float ppu)
    {
        string path = Art + file + ".png";
        if (!(AssetImporter.GetAtPath(path) is TextureImporter ti))
            throw new FileNotFoundException("Build Level 3: missing picture " + path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = ppu;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect; // the ground repeats, which needs whole rectangles
        ti.SetTextureSettings(s);

        // Same Android settings as Ruby Ammaser > Android: Optimize Size.
        var android = ti.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.maxTextureSize = file == "bg-3" ? 2048 : 1024;
        android.format = TextureImporterFormat.ASTC_6x6;
        android.textureCompression = TextureImporterCompression.Compressed;
        ti.SetPlatformTextureSettings(android);
        ti.SaveAndReimport();
    }
}
