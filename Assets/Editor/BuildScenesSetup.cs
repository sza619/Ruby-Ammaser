using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor-only: puts every game scene in the build list, in play order.
// Run it from the menu: Ruby Ammaser > Set Build Scenes.
public static class BuildScenesSetup
{
    // OpeningScene must stay first (build index 0). Scripts load the others by name.
    public static readonly string[] ScenesInFlowOrder =
    {
        "Assets/Scenes/OpeningScene.unity",
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/HelpMenu.unity",
        "Assets/Scenes/HelpMenu2.unity",
        "Assets/Scenes/GameScene.unity",          // level 1
        "Assets/Scenes/level 2 text scene.unity",
        "Assets/Scenes/GameScene 1.unity",        // level 2
        "Assets/Scenes/won scene.unity",
        "Assets/Scenes/lost scene.unity",
    };

    [MenuItem("Ruby Ammaser/Set Build Scenes")]
    public static void SetBuildScenes()
    {
        var missing = ScenesInFlowOrder.Where(p => !File.Exists(p)).ToArray();
        if (missing.Length > 0)
        {
            Debug.LogError("Set Build Scenes: missing scene(s): " + string.Join(", ", missing));
            return;
        }

        EditorBuildSettings.scenes = ScenesInFlowOrder
            .Select(p => new EditorBuildSettingsScene(p, true))
            .ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log($"Set Build Scenes: {ScenesInFlowOrder.Length} scenes enabled, OpeningScene first.");
    }
}
