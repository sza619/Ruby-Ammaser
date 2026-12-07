using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only: Ruby Ammaser > Set Up Touch Controls.
// 1. Builds Assets/Prefabs/TouchControls.prefab (Left / Right / Jump buttons on a 1920x1080 scaled canvas).
// 2. In both level scenes: swaps the old player scripts for PlayerController, removes the missing
//    Jumping.cs component, replaces the old CrossPlatformInput buttons with the prefab.
// Safe to run more than once.
public static class TouchControlsSetup
{
    const string PrefabFolder = "Assets/Prefabs";
    const string PrefabPath = PrefabFolder + "/TouchControls.prefab";

    // Level scene -> jump speed that matches how that level was tuned.
    static readonly (string scene, float jumpSpeed)[] Levels =
    {
        ("Assets/Scenes/GameScene.unity", 10f),   // level 1 (Controls: AddForce 500 ≈ 10)
        ("Assets/Scenes/GameScene 1.unity", 11f), // level 2 (PlayerMovement: impulse 11)
    };

    static readonly HashSet<string> OldPlayerScripts = new HashSet<string> { "Controls", "PlayerMovement", "animControl" };
    static readonly HashSet<string> OldButtonNames = new HashSet<string> { "LeftButton", "RightButton", "JumpButton" };

    // Greyed out in Play mode: scenes can't be opened or saved then.
    [MenuItem("Ruby Ammaser/Set Up Touch Controls", true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Ruby Ammaser/Set Up Touch Controls")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Set Up Touch Controls",
                "Stop Play mode first (press the Play button again), then run this menu item.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string startScene = SceneManager.GetActiveScene().path;
        var prefab = BuildPrefab();

        foreach (var (scenePath, jumpSpeed) in Levels)
            SetUpScene(scenePath, jumpSpeed, prefab);

        if (!string.IsNullOrEmpty(startScene) && File.Exists(startScene))
            EditorSceneManager.OpenScene(startScene);

        Debug.Log("Set Up Touch Controls: done. Both levels use PlayerController + TouchControls.");
    }

    // ---------- prefab ----------

    static GameObject BuildPrefab()
    {
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        var root = new GameObject("TouchControls", typeof(RectTransform));
        root.layer = LayerMask.NameToLayer("UI");

        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10; // above the HUD

        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        root.AddComponent<GraphicRaycaster>();

        // Sizes are in 1920x1080 reference pixels (~220 px ≈ 15 mm+ on a typical phone).
        AddButton(root, "LeftButton", "Assets/characters/left.png", TouchButton.Action.Left,
            new Vector2(0, 0), new Vector2(190, 190), 220);
        AddButton(root, "RightButton", "Assets/characters/right.png", TouchButton.Action.Right,
            new Vector2(0, 0), new Vector2(450, 190), 220);
        AddButton(root, "JumpButton", "Assets/characters/jump.png", TouchButton.Action.Jump,
            new Vector2(1, 0), new Vector2(-210, 210), 260);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void AddButton(GameObject parent, string name, string spritePath, TouchButton.Action action,
        Vector2 anchor, Vector2 position, float size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.layer;
        go.transform.SetParent(parent.transform, false);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(size, size);

        var image = go.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        image.preserveAspect = true;
        image.raycastTarget = true;
        if (image.sprite == null)
            Debug.LogWarning($"Set Up Touch Controls: sprite not found at {spritePath}");

        go.AddComponent<TouchButton>().action = action;
    }

    // ---------- scenes ----------

    static void SetUpScene(string scenePath, float jumpSpeed, GameObject prefab)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var all = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .Select(t => t.gameObject)
            .ToList();
        var log = new List<string>();

        // Player
        var player = all.FirstOrDefault(g => g.CompareTag("Player"));
        if (player == null)
        {
            Debug.LogError($"Set Up Touch Controls: no object tagged Player in {scenePath}");
            return;
        }

        foreach (var mb in player.GetComponents<MonoBehaviour>())
        {
            if (mb != null && OldPlayerScripts.Contains(mb.GetType().Name))
            {
                log.Add("removed " + mb.GetType().Name);
                Object.DestroyImmediate(mb);
            }
        }

        foreach (var t in player.GetComponentsInChildren<Transform>(true))
        {
            int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            if (removed > 0) log.Add($"removed {removed} missing script(s) on {t.name}");
        }

        var controller = player.GetComponent<PlayerController>();
        if (controller == null)
        {
            controller = player.AddComponent<PlayerController>();
            log.Add("added PlayerController");
        }
        controller.moveSpeed = 5f;
        controller.jumpSpeed = jumpSpeed;
        EditorUtility.SetDirty(controller);

        // Old CrossPlatformInput buttons (level 1). Remove their canvas if it holds nothing else.
        var oldButtons = all.Where(g => g != null && OldButtonNames.Contains(g.name)
                                        && g.GetComponentInParent<TouchButton>(true) == null
                                        && g.GetComponent<TouchButton>() == null).ToList();
        var parents = oldButtons.Select(b => b.transform.parent).Where(p => p != null).Distinct().ToList();
        foreach (var b in oldButtons)
        {
            log.Add("removed old " + b.name);
            Object.DestroyImmediate(b);
        }
        foreach (var p in parents)
        {
            if (p != null && p.childCount == 0 && p.GetComponent<Canvas>() != null)
            {
                log.Add("removed empty canvas " + p.name);
                Object.DestroyImmediate(p.gameObject);
            }
        }

        // New touch controls
        bool hasControls = scene.GetRootGameObjects().Any(r =>
            PrefabUtility.GetCorrespondingObjectFromSource(r) == prefab);
        if (!hasControls)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = "TouchControls";
            log.Add("added TouchControls");
        }

        // EventSystem (needed for UI presses)
        if (!scene.GetRootGameObjects().Any(r => r.GetComponentInChildren<EventSystem>(true) != null))
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);
            log.Add("added EventSystem");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Set Up Touch Controls: {Path.GetFileNameWithoutExtension(scenePath)}: " +
                  (log.Count > 0 ? string.Join(", ", log) : "already up to date"));
    }
}
