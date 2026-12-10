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
        "Assets/Scenes/LevelSelect.unity",        // made by Ruby Ammaser > Set Up Game Features
        "Assets/Scenes/HelpMenu.unity",
        "Assets/Scenes/HelpMenu2.unity",
        "Assets/Scenes/GameScene.unity",          // level 1
        "Assets/Scenes/level 2 text scene.unity",
        "Assets/Scenes/GameScene 1.unity",        // level 2
        "Assets/Scenes/level 3 text scene.unity", // made by Ruby Ammaser > Build Level 3
        "Assets/Scenes/GameScene 2.unity",        // level 3
        "Assets/Scenes/won scene.unity",
        "Assets/Scenes/lost scene.unity",
    };

    [MenuItem("Ruby Ammaser/Set Build Scenes")]
    public static void SetBuildScenes()
    {
        var missing = ScenesInFlowOrder.Where(p => !File.Exists(p)).ToArray();
        if (missing.Length == 1 && missing[0].EndsWith("LevelSelect.unity"))
        {
            Debug.LogError("Set Build Scenes: LevelSelect.unity is missing. Run Ruby Ammaser > Set Up Game Features first.");
            return;
        }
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
