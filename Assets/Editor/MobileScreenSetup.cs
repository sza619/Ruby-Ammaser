using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only: Ruby Ammaser > Set Up Mobile Screen. Safe to run more than once.
// 1. Orientation: landscape left/right only.
// 2. Level UI: re-runs Set Up Level UI (touch controls now sit inside a SafeArea).
// 3. Every scene canvas + the PauseMenu prefab: Scale With Screen Size.
// 4. Every scene canvas: UI moved under a SafeArea child; full-screen backgrounds stay outside it.
public static class MobileScreenSetup
{
    // The original menus/HUD were laid out for ~960x540 with Constant Pixel Size. Using that as the
    // reference keeps them looking as designed and scales them with the screen. Matching on width
    // keeps side-anchored items (e.g. Help screen buttons at x = ±387) on-screen on 4:3 tablets.
    static readonly Vector2 LegacyReference = new Vector2(960, 540);
    const float LegacyMatch = 0f;

    const string PausePrefabPath = "Assets/Prefabs/PauseMenu.prefab";

    [MenuItem("Ruby Ammaser/Set Up Mobile Screen", true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Ruby Ammaser/Set Up Mobile Screen")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Set Up Mobile Screen",
                "Stop Play mode first (press the Play button again), then run this menu item.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string startScene = SceneManager.GetActiveScene().path;

        SetOrientation();
        TouchControlsSetup.Run();   // rebuilds TouchControls (with SafeArea) and updates both levels
        SetUpPausePrefab();

        foreach (var path in BuildScenesSetup.ScenesInFlowOrder)
            if (File.Exists(path)) SetUpScene(path); // LevelSelect exists only after Set Up Game Features

        if (!string.IsNullOrEmpty(startScene) && File.Exists(startScene))
            EditorSceneManager.OpenScene(startScene);

        Debug.Log("Set Up Mobile Screen: done.");
    }

    static void SetOrientation()
    {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        AssetDatabase.SaveAssets();
        Debug.Log("Set Up Mobile Screen: orientation = landscape left/right only.");
    }

    static void SetUpPausePrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PausePrefabPath) == null) return;
        var root = PrefabUtility.LoadPrefabContents(PausePrefabPath);
        bool changed = ApplyScaler(root);
        if (changed) PrefabUtility.SaveAsPrefabAsset(root, PausePrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("Set Up Mobile Screen: PauseMenu prefab " + (changed ? "now scales with the screen" : "already up to date"));
    }

    static void SetUpScene(string scenePath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var log = new List<string>();

        var canvases = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Canvas>(true))
            .Where(c => c.transform.parent == null || c.transform.parent.GetComponentInParent<Canvas>(true) == null) // root canvases
            .Where(c => c.renderMode != RenderMode.WorldSpace)
            .Where(c => !PrefabUtility.IsPartOfPrefabInstance(c.gameObject)) // TouchControls / PauseMenu are set in their prefabs
            .ToList();

        foreach (var canvas in canvases)
        {
            if (ApplyScaler(canvas.gameObject)) log.Add($"{canvas.name}: scales with screen");
            int moved = WrapInSafeArea(canvas);
            if (moved > 0) log.Add($"{canvas.name}: {moved} item(s) moved into SafeArea");
        }

        if (log.Count > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log($"Set Up Mobile Screen: {Path.GetFileNameWithoutExtension(scenePath)}: " +
                  (log.Count > 0 ? string.Join(", ", log) : "already up to date"));
    }

    // Returns true if anything changed.
    static bool ApplyScaler(GameObject canvasObject)
    {
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvasObject.AddComponent<CanvasScaler>();

        if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
            && scaler.referenceResolution == LegacyReference
            && scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight
            && Mathf.Approximately(scaler.matchWidthOrHeight, LegacyMatch))
            return false;

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = LegacyReference;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = LegacyMatch;
        EditorUtility.SetDirty(scaler);
        return true;
    }

    // Moves the canvas's UI under a SafeArea child. Full-screen (stretched) items such as
    // backgrounds stay outside so they still fill the screen. Returns how many items moved.
    static int WrapInSafeArea(Canvas canvas)
    {
        var t = canvas.transform;
        if (Enumerable.Range(0, t.childCount).Any(i => t.GetChild(i).GetComponent<SafeArea>() != null))
            return 0; // already done

        var toMove = new List<Transform>();
        for (int i = 0; i < t.childCount; i++)
        {
            var child = t.GetChild(i) as RectTransform;
            if (child == null) continue;
            bool fullScreen = child.anchorMin == Vector2.zero && child.anchorMax == Vector2.one;
            if (!fullScreen) toMove.Add(child);
        }
        if (toMove.Count == 0) return 0;

        int insertAt = toMove[0].GetSiblingIndex();
        var safe = TouchControlsSetup.CreateSafeArea(t);
        safe.transform.SetSiblingIndex(insertAt);
        foreach (var child in toMove)
            child.SetParent(safe.transform, false); // SafeArea fills the canvas in the editor, so layout is unchanged
        return toMove.Count;
    }
}
