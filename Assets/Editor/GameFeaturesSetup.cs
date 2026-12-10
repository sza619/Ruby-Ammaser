using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only: Ruby Ammaser > Set Up Game Features. Safe to run more than once.
// Most of the new features (hearts, checkpoints, effects, music, parallax...) set themselves up at
// runtime; this menu does the few things that must be saved in the project:
// 1. Runs Fix Level Flow (stray walk_000, level exit scripts).
// 2. Creates the LevelSelect scene and puts it in the build list after MainMenu.
// 3. Main menu "Start" button opens LevelSelect instead of starting level 1.
// 4. Tags the "defectruby" objects in both levels WrongRuby, so they become fake rubies.
// 5. Level 2: moves the player's start from beside the door (x ≈ 248, a testing leftover) to the left
//    end like level 1, and makes its 9 untagged rubies real (the help screen says level 2 has 20).
// 6. Marks the highest ruby in each level as a secret ruby (gold). Move it somewhere hidden, or tick
//    "secret" on another ruby instead.
// 7. Menu buttons get a bigger invisible touch area (they are only 30 units tall); the pause menu's
//    buttons are spread out a little to make room.
// 8. App icon and splash logo from Assets/Branding.
public static class GameFeaturesSetup
{
    const string LevelSelectPath = "Assets/Scenes/LevelSelect.unity";
    const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    const string MenuBackground = "Assets/characters/MenuBg.png";
    static readonly string[] Levels = { "Assets/Scenes/GameScene.unity", "Assets/Scenes/GameScene 1.unity" };
    static readonly string[] FakeRubyNames = { "defectruby" };
    const string PausePrefabPath = "Assets/Prefabs/PauseMenu.prefab";
    static readonly string[] MenuScenes =
    {
        "Assets/Scenes/OpeningScene.unity", "Assets/Scenes/MainMenu.unity", "Assets/Scenes/HelpMenu.unity",
        "Assets/Scenes/HelpMenu2.unity", "Assets/Scenes/level 2 text scene.unity", "Assets/Scenes/won scene.unity",
        "Assets/Scenes/lost scene.unity",
    };
    static readonly Vector3 Level2Start = new Vector3(-8.13f, -0.01f, 0f); // same as level 1

    [MenuItem("Ruby Ammaser/Set Up Game Features", true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Ruby Ammaser/Set Up Game Features")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string startScene = SceneManager.GetActiveScene().path;

        LevelFlowSetup.Run();
        CreateLevelSelect();
        BuildScenesSetup.SetBuildScenes();
        RewireMainMenu();
        foreach (var level in Levels) TagFakeRubies(level);
        FixLevel2();
        foreach (var level in Levels) MarkSecretRuby(level);
        SpacePauseMenu();
        foreach (var path in MenuScenes) AddTouchAreas(path);
        SetBranding();

        if (!string.IsNullOrEmpty(startScene) && File.Exists(startScene))
            EditorSceneManager.OpenScene(startScene);
        Debug.Log("Set Up Game Features: done.");
    }

    static void CreateLevelSelect()
    {
        if (File.Exists(LevelSelectPath))
        {
            Debug.Log("Set Up Game Features: LevelSelect scene already exists");
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 4f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.04f, 0.14f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var menu = new GameObject("LevelSelectMenu").AddComponent<LevelSelectMenu>();
        if (AssetImporter.GetAtPath(MenuBackground) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.SaveAndReimport();
        }
        menu.background = AssetDatabase.LoadAssetAtPath<Sprite>(MenuBackground);

        EditorSceneManager.SaveScene(scene, LevelSelectPath);
        Debug.Log("Set Up Game Features: created " + LevelSelectPath);
    }

    static void RewireMainMenu()
    {
        var scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
        int changed = 0;
        foreach (var button in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Button>(true)))
        {
            var onClick = button.onClick;
            for (int i = onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                if (onClick.GetPersistentMethodName(i) != "rb") continue; // restartbutton.rb = start level 1
                UnityEventTools.RemovePersistentListener(onClick, i);
                var target = button.GetComponent<menubuttons>();
                if (target == null) target = button.gameObject.AddComponent<menubuttons>();
                UnityEventTools.AddPersistentListener(onClick, new UnityAction(target.OpenLevelSelect));
                EditorUtility.SetDirty(button);
                changed++;
                Debug.Log($"Set Up Game Features: MainMenu '{button.name}' now opens LevelSelect");
            }
        }
        if (changed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        else Debug.Log("Set Up Game Features: MainMenu already opens LevelSelect");
    }

    static void TagFakeRubies(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var name = Path.GetFileNameWithoutExtension(path);
        int changed = 0;
        foreach (var t in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
        {
            if (!FakeRubyNames.Contains(t.name) || t.CompareTag("WrongRuby")) continue;
            t.gameObject.tag = "WrongRuby";
            EditorUtility.SetDirty(t.gameObject);
            changed++;
            Debug.Log($"Set Up Game Features: {name}: '{t.name}' is now a fake ruby (WrongRuby)");
        }
        if (changed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    static void FixLevel2()
    {
        var path = Levels[1];
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        bool changed = false;
        var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();

        var player = all.Select(t => t.GetComponent<PlayerController>()).FirstOrDefault(p => p != null);
        if (player != null && player.transform.position.x > 200f)
        {
            Undo.RecordObject(player.transform, "Move level 2 start");
            player.transform.position = Level2Start;
            changed = true;
            Debug.Log("Set Up Game Features: GameScene 1: player start moved to the left end (was beside the door)");
        }

        int rubies = 0;
        foreach (var t in all)
        {
            var sr = t.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null || sr.sprite.name != "Ruby") continue;
            if (!t.CompareTag("Untagged") || t.GetComponent<rubyscript>() != null) continue;
            if (FakeRubyNames.Contains(t.name)) continue;
            t.gameObject.tag = "CorrectRuby";
            var colliders = t.GetComponents<Collider2D>();
            if (colliders.Length == 0) t.gameObject.AddComponent<CircleCollider2D>().isTrigger = true;
            foreach (var c in colliders) c.isTrigger = true;
            t.gameObject.AddComponent<rubyscript>();
            EditorUtility.SetDirty(t.gameObject);
            rubies++;
        }
        if (rubies > 0)
        {
            changed = true;
            Debug.Log($"Set Up Game Features: GameScene 1: {rubies} untagged rubies are now real rubies");
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    static void MarkSecretRuby(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var rubies = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<rubyscript>(true))
            .Where(r => !r.CompareTag("WrongRuby")).ToList();
        if (rubies.Count == 0 || rubies.Any(r => r.secret)) return; // none, or already chosen
        var highest = rubies.OrderByDescending(r => r.transform.position.y).First();
        highest.secret = true;
        EditorUtility.SetDirty(highest);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Set Up Game Features: {Path.GetFileNameWithoutExtension(path)}: '{highest.name}' at " +
                  $"{highest.transform.position} is the secret ruby. Move it somewhere hidden, or pick another.", highest);
    }

    static void SpacePauseMenu()
    {
        if (!File.Exists(PausePrefabPath)) return;
        var root = PrefabUtility.LoadPrefabContents(PausePrefabPath);
        bool changed = false;
        foreach (var rt in root.GetComponentsInChildren<RectTransform>(true))
        {
            float? y = rt.name == "resume button" ? 10f : rt.name == "back to menu button" ? -50f : (float?)null;
            if (y == null || Mathf.Approximately(rt.anchoredPosition.y, y.Value)) continue;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y.Value);
            changed = true;
        }
        changed |= AddTouchAreas(root.GetComponentsInChildren<Button>(true));
        if (changed) PrefabUtility.SaveAsPrefabAsset(root, PausePrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("Set Up Game Features: PauseMenu " + (changed ? "buttons spaced out, touch areas added" : "already up to date"));
    }

    static void AddTouchAreas(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var buttons = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Button>(true)).ToArray();
        if (!AddTouchAreas(buttons)) return;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Set Up Game Features: {Path.GetFileNameWithoutExtension(path)}: bigger touch areas on {buttons.Length} button(s)");
    }

    // An invisible child image makes the tappable area at least 220 x 64 reference units (about 8 mm tall
    // on a phone), but never so tall that it reaches a neighbouring button. Taps on it go to the button.
    const float MinTouchWidth = 220f, MaxTouchHeight = 64f;

    static bool AddTouchAreas(Button[] buttons)
    {
        bool changed = false;
        foreach (var button in buttons)
        {
            var rt = (RectTransform)button.transform;
            if (rt.Find("TouchArea") != null) continue;
            var size = rt.rect.size;
            if (size.y >= MaxTouchHeight && size.x >= MinTouchWidth) continue;

            float height = MaxTouchHeight;
            foreach (var other in buttons)
            {
                if (other == button || other.transform.parent != button.transform.parent) continue;
                var o = (RectTransform)other.transform;
                bool sameColumn = Mathf.Abs(o.anchoredPosition.x - rt.anchoredPosition.x) < (o.rect.width + size.x) / 2f + 40f;
                if (sameColumn) height = Mathf.Min(height, Mathf.Abs(o.anchoredPosition.y - rt.anchoredPosition.y) - 6f);
            }
            height = Mathf.Max(height, size.y);

            var go = new GameObject("TouchArea", typeof(RectTransform));
            go.layer = button.gameObject.layer;
            var area = (RectTransform)go.transform;
            area.SetParent(rt, false);
            area.SetAsFirstSibling();
            area.anchorMin = area.anchorMax = new Vector2(0.5f, 0.5f);
            area.sizeDelta = new Vector2(Mathf.Max(size.x, MinTouchWidth), height);
            var image = go.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0f); // invisible but still catches taps
            image.raycastTarget = true;
            changed = true;
        }
        return changed;
    }

    static void SetBranding()
    {
        const string iconPath = "Assets/Branding/AppIcon.png";
        const string logoPath = "Assets/Branding/SplashLogo.png";
        if (AssetImporter.GetAtPath(logoPath) is TextureImporter logoImporter && logoImporter.textureType != TextureImporterType.Sprite)
        {
            logoImporter.textureType = TextureImporterType.Sprite;
            logoImporter.SaveAndReimport();
        }

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
        if (icon != null)
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        var logo = AssetDatabase.LoadAssetAtPath<Sprite>(logoPath);
        if (logo != null)
        {
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.07f, 0.01f, 0.1f);
            PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2f, logo) };
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Set Up Game Features: app icon " + (icon != null ? "set" : "MISSING") +
                  ", splash logo " + (logo != null ? "set" : "MISSING"));
    }
}
