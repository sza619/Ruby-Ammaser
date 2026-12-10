using UnityEngine;
using UnityEngine.SceneManagement;

// Loads a scene at most once per scene: a door touched twice in one frame (or a tap plus a button
// click) no longer starts two loads. The guard clears itself when the next scene has loaded.
public static class SceneFlow
{
    static bool loading;

    public static bool IsLoading => loading;

    public static void Load(string sceneName)
    {
        if (loading) return;
        loading = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        loading = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => loading = false;
}
