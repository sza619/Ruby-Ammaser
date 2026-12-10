using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editor-only: Ruby Ammaser > Set Up Help Screens. Safe to run more than once.
// Puts a HelpScreen (with its pictures) in both help scenes and removes the old text and tiny buttons.
// The background picture stays as it was.
public static class HelpScreenSetup
{
    const string Art = "Assets/characters/";

    [MenuItem("Ruby Ammaser/Set Up Help Screens", true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Ruby Ammaser/Set Up Help Screens")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string startScene = SceneManager.GetActiveScene().path;
        SetUp("Assets/Scenes/HelpMenu.unity", HelpScreen.Page.Rules);
        SetUp("Assets/Scenes/HelpMenu2.unity", HelpScreen.Page.Controls);
        if (!string.IsNullOrEmpty(startScene)) EditorSceneManager.OpenScene(startScene);
        Debug.Log("Set Up Help Screens: done.");
    }

    static void SetUp(string path, HelpScreen.Page page)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        foreach (var old in roots.SelectMany(r => r.GetComponentsInChildren<SafeArea>(true)).ToList())
            Object.DestroyImmediate(old.gameObject);

        var help = roots.Select(r => r.GetComponentInChildren<HelpScreen>(true)).FirstOrDefault(h => h != null);
        if (help == null) help = new GameObject("HelpScreen").AddComponent<HelpScreen>();
        help.page = page;
        help.ruby = Load("Ruby.png");
        help.cactus = Load("cactus.png");
        help.ghost = Load("Ghost.png");
        help.spider = Load("spider2.png");
        help.deadlyPlatform = Load("movingplatformsmall.png");
        help.leftButton = Load("left.png");
        help.rightButton = Load("right.png");
        help.jumpButton = Load("jump.png");
        EditorUtility.SetDirty(help);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static Sprite Load(string file)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + file);
        if (sprite == null) Debug.LogError("Set Up Help Screens: no sprite at " + Art + file);
        return sprite;
    }
}
