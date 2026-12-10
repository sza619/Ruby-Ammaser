using UnityEngine;
using UnityEngine.SceneManagement;

// Every scene change goes through here: it fades the screen out and in, and loads a scene at most
// once (a door touched twice in one frame, or a tap plus a button click, no longer starts two loads).
// The guard clears itself when the next scene has loaded.
public static class SceneFlow
{
    static bool loading;

    public static bool IsLoading => loading;

    public static void Load(string sceneName)
    {
        if (loading) return;
        loading = true;
        if (ScreenFader.Exists) ScreenFader.FadeAndLoad(sceneName);
        else SceneManager.LoadScene(sceneName);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        loading = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        loading = false;
        Time.timeScale = 1f; // never start a scene paused
    }
}
