using UnityEngine;
using UnityEngine.SceneManagement;

public class pausemenu : MonoBehaviour
{
    public static bool isgamepaused = false;
    public GameObject pausemenuUI;

    void Start()
    {
        // The flag is static, so it would otherwise survive leaving a level while paused.
        isgamepaused = false;
        Time.timeScale = 1f;
        if (pausemenuUI != null)
        {
            // Music / sound sliders under the Resume and Menu buttons.
            UiKit.VolumeSliders(pausemenuUI.transform, new Vector2(0f, -115f), 300f);
            pausemenuUI.SetActive(false);
        }
    }

    void Update()
    {
        // Escape on PC = the Back button on Android. TouchInput = the on-screen pause button.
        if (SceneFlow.IsLoading) return;
        if (Input.GetKeyDown(KeyCode.Escape) || TouchInput.ConsumePausePressed())
        {
            if (isgamepaused)
                Resume();
            else
                Pause();
        }
    }

    // Pause automatically when the app goes to the background (home button, call, etc.).
    void OnApplicationPause(bool paused)
    {
        if (paused && !isgamepaused && !SceneFlow.IsLoading)
            Pause();
    }

    public void Resume()
    {
        pausemenuUI.SetActive(false);
        Time.timeScale = 1f;
        isgamepaused = false;
    }

    public void Pause()
    {
        pausemenuUI.SetActive(true);
        Time.timeScale = 0f;
        isgamepaused = true;
    }

    public void loadmenu()
    {
        SceneFlow.Load("MainMenu"); // fades out while still paused; the next scene starts unpaused
    }
}
