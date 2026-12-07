using UnityEngine;

// Runs once at startup, before the first scene loads. No GameObject needed.
public static class GameSettings
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        // Android defaults to 30 fps; ask for 60. (vSync is ignored on mobile, so this is what counts there.)
        Application.targetFrameRate = 60;
    }
}
