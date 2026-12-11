using UnityEngine;
using UnityEngine.SceneManagement;

// Sets up the game-wide helpers before the first scene loads, and adds the per-scene helpers
// when a scene loads. Nothing needs to be placed in the scenes for this to work.
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        GameAudio.Create();
        ScreenFader.Create();
        FpsCounter.CreateIfDevelopment();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // A level is any scene with the player in it.
        if (Object.FindAnyObjectByType<PlayerController>() != null && Object.FindAnyObjectByType<LevelManager>() == null)
            new GameObject("LevelManager").AddComponent<LevelManager>();

        if (scene.name == "MainMenu")
        {
            SettingsPanel.AddButton();
            DemoBot.RunMode = false; // bot mode lasts one run
            DemoBot.PlayerHasControl = false;
        }

        // "Level complete" banner on the screens shown after a level.
        if (scene.name == "level 2 text scene" || scene.name == "level 3 text scene" || scene.name == "won scene")
            ResultsBanner.ShowIfAny();
    }
}
