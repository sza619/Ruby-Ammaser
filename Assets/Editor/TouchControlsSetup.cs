using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only: Ruby Ammaser > Set Up Level UI.
// 1. Builds Assets/Prefabs/TouchControls.prefab (Left / Right / Jump / Pause buttons on a 1920x1080 scaled canvas).
// 2. In both level scenes: swaps the old player scripts for PlayerController, removes the missing
//    Jumping.cs component, replaces the old CrossPlatformInput buttons with the prefab.
// 3. Turns level 1's pause menu canvas into Assets/Prefabs/PauseMenu.prefab and adds it to level 2.
// Safe to run more than once.
public static class TouchControlsSetup
{
    const string PrefabFolder = "Assets/Prefabs";
    const string PrefabPath = PrefabFolder + "/TouchControls.prefab";
    const string PausePrefabPath = PrefabFolder + "/PauseMenu.prefab";
    const int PauseMenuSortingOrder = 20; // above TouchControls (10), so the open menu blocks the game buttons

    // Level scene -> jump speed that matches how that level was tuned.
    static readonly (string scene, float jumpSpeed)[] Levels =
    {
        ("Assets/Scenes/GameScene.unity", 10f),   // level 1 (Controls: AddForce 500 ≈ 10)
        ("Assets/Scenes/GameScene 1.unity", 11f), // level 2 (PlayerMovement: impulse 11)
        ("Assets/Scenes/GameScene 2.unity", 11f), // level 3
    };

    static readonly HashSet<string> OldPlayerScripts = new HashSet<string> { "Controls", "PlayerMovement", "animControl" };
    static readonly HashSet<string> OldButtonNames = new HashSet<string> { "LeftButton", "RightButton", "JumpButton" };

    // Greyed out in Play mode: scenes can't be opened or saved then.
    [MenuItem("Ruby Ammaser/Set Up Level UI", true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Ruby Ammaser/Set Up Level UI")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Set Up Level UI",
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

        Debug.Log("Set Up Level UI: done. Both levels use PlayerController + TouchControls.");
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

        // Buttons live under a SafeArea panel so they stay clear of notches and rounded corners.
        var safe = CreateSafeArea(root.transform);

        // Sizes are in 1920x1080 reference pixels (~220 px ≈ 15 mm+ on a typical phone).
        AddButton(safe, "LeftButton", "Assets/characters/left.png", TouchButton.Action.Left,
            new Vector2(0, 0), new Vector2(190, 190), 220);
        AddButton(safe, "RightButton", "Assets/characters/right.png", TouchButton.Action.Right,
            new Vector2(0, 0), new Vector2(450, 190), 220);
        AddButton(safe, "JumpButton", "Assets/characters/jump.png", TouchButton.Action.Jump,
            new Vector2(1, 0), new Vector2(-210, 210), 260);
        AddButton(safe, "PauseButton", "Assets/characters/pause.png", TouchButton.Action.Pause,
            new Vector2(1, 1), new Vector2(-120, -120), 150);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // Full-screen child with a SafeArea component (used here and by MobileScreenSetup).
    public static GameObject CreateSafeArea(Transform parent)
    {
        var go = new GameObject("SafeArea", typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        go.AddComponent<SafeArea>();
        return go;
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

        EnsureSpriteImport(spritePath);
        var image = go.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        image.preserveAspect = true;
        image.raycastTarget = true;
        if (image.sprite == null)
            Debug.LogWarning($"Set Up Level UI: sprite not found at {spritePath}");

        go.AddComponent<TouchButton>().action = action;
    }

    static void EnsureSpriteImport(string path)
    {
        if (AssetImporter.GetAtPath(path) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.SaveAndReimport();
        }
    }

    // ---------- pause menu ----------

    static void SetUpPauseMenu(UnityEngine.SceneManagement.Scene scene, List<string> log)
    {
        var menu = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<pausemenu>(true))
            .FirstOrDefault();

        if (menu != null)
        {
            var canvas = menu.GetComponent<Canvas>();
            if (canvas != null && canvas.sortingOrder != PauseMenuSortingOrder)
            {
                canvas.sortingOrder = PauseMenuSortingOrder;
                EditorUtility.SetDirty(canvas);
                log.Add("pause menu drawn above touch controls");
            }

            // Level 1: make its pause menu the shared prefab (once).
            if (!PrefabUtility.IsPartOfPrefabInstance(menu.gameObject))
            {
                menu.gameObject.name = "PauseMenu";
                PrefabUtility.SaveAsPrefabAssetAndConnect(menu.gameObject, PausePrefabPath, InteractionMode.AutomatedAction);
                log.Add("saved pause menu as " + PausePrefabPath);
            }
            return;
        }

        // Level 2: no pause menu yet, so add the shared one.
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PausePrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("Set Up Level UI: no pause menu to copy yet (level 1 is processed first and provides it).");
            return;
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = "PauseMenu";
        log.Add("added PauseMenu");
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
            Debug.LogError($"Set Up Level UI: no object tagged Player in {scenePath}");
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

        SetUpPauseMenu(scene, log);

        // EventSystem (needed for UI presses)
        if (!scene.GetRootGameObjects().Any(r => r.GetComponentInChildren<EventSystem>(true) != null))
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);
            log.Add("added EventSystem");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Set Up Level UI: {Path.GetFileNameWithoutExtension(scenePath)}: " +
                  (log.Count > 0 ? string.Join(", ", log) : "already up to date"));
    }
}
