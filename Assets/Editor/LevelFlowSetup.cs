using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editor-only: Ruby Ammaser > Fix Level Flow. Safe to run more than once.
// 1. Removes the stray "walk_000" object from both levels (an old player copy with a Rigidbody2D but no
//    collider, so it fell forever; in level 1 it held the only tonextlevel script).
// 2. Makes sure each level's player (tag "Player") has its exit script: tonextlevel in level 1,
//    tovictory in level 2.
public static class LevelFlowSetup
{
    const string Level1 = "Assets/Scenes/GameScene.unity";
    const string Level2 = "Assets/Scenes/GameScene 1.unity";

    [MenuItem("Ruby Ammaser/Fix Level Flow", true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Ruby Ammaser/Fix Level Flow")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string startScene = SceneManager.GetActiveScene().path;

        FixScene(Level1, typeof(tonextlevel));
        FixScene(Level2, typeof(tovictory));

        if (!string.IsNullOrEmpty(startScene) && File.Exists(startScene))
            EditorSceneManager.OpenScene(startScene);
        Debug.Log("Fix Level Flow: done.");
    }

    static void FixScene(string path, System.Type exitScript)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        string name = Path.GetFileNameWithoutExtension(path);
        bool changed = false;

        foreach (var stray in scene.GetRootGameObjects().Where(g => g.name == "walk_000").ToList())
        {
            Object.DestroyImmediate(stray);
            Debug.Log($"Fix Level Flow: {name}: removed stray walk_000");
            changed = true;
        }

        var players = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<PlayerController>(true))
            .Select(p => p.gameObject)
            .ToList();
        if (players.Count != 1)
            Debug.LogError($"Fix Level Flow: {name}: expected 1 player (PlayerController), found {players.Count}");

        foreach (var player in players)
        {
            if (player.GetComponent(exitScript) != null) continue;
            player.AddComponent(exitScript);
            Debug.Log($"Fix Level Flow: {name}: added {exitScript.Name} to {player.name}");
            changed = true;
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        else Debug.Log($"Fix Level Flow: {name}: already up to date");
    }
}
