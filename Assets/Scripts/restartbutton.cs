using UnityEngine;
using UnityEngine.SceneManagement;

public class restartbutton : MonoBehaviour
{
    // Lost screen: try the level you lost again (with the score you started it with).
    // Anywhere else (the old main menu Start button): a new game from level 1.
    public void rb()
    {
        if (SceneManager.GetActiveScene().name == "lost scene" && !string.IsNullOrEmpty(RunState.LastLevelScene))
            SceneFlow.Load(RunState.LastLevelScene);
        else
            RunState.StartLevel(Progress.Levels[0].scene);
    }
}
