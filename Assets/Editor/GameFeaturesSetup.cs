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
public static class GameFeaturesSetup
{
    const string LevelSelectPath = "Assets/Scenes/LevelSelect.unity";
    const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    const string MenuBackground = "Assets/characters/MenuBg.png";
    static readonly string[] Levels = { "Assets/Scenes/GameScene.unity", "Assets/Scenes/GameScene 1.unity" };
    static readonly string[] FakeRubyNames = { "defectruby" };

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
}
