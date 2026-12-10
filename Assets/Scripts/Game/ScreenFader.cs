using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Black fade between scenes. Created once at startup by GameBootstrap. Used by SceneFlow.Load.
public class ScreenFader : MonoBehaviour
{
    const float FadeOutTime = 0.25f;
    const float FadeInTime = 0.3f;

    static ScreenFader instance;
    CanvasGroup group;

    public static bool Exists => instance != null;

    public static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("ScreenFader", typeof(RectTransform));
        DontDestroyOnLoad(go);

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // above everything
        go.AddComponent<GraphicRaycaster>();

        var image = new GameObject("Black", typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(go.transform, false);
        image.color = Color.black;
        var rt = image.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        instance = go.AddComponent<ScreenFader>();
        instance.group = go.AddComponent<CanvasGroup>();
        instance.group.alpha = 0f;
        instance.group.blocksRaycasts = false;
    }

    public static void FadeAndLoad(string sceneName) => instance.StartCoroutine(instance.FadeOutAndLoad(sceneName));

    // Quick fade to black, run `middle` (e.g. move the player), fade back. Used for checkpoint respawns.
    public static void FadeThrough(System.Action middle, System.Action done = null)
    {
        if (instance == null) { middle(); done?.Invoke(); return; }
        instance.StartCoroutine(instance.Through(middle, done));
    }

    IEnumerator Through(System.Action middle, System.Action done)
    {
        yield return Fade(1f, 0.2f);
        middle();
        yield return new WaitForSecondsRealtime(0.05f);
        yield return Fade(0f, 0.25f);
        done?.Invoke();
    }

    void Awake() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    IEnumerator FadeOutAndLoad(string sceneName)
    {
        group.blocksRaycasts = true; // no more taps on the old scene
        yield return Fade(1f, FadeOutTime);
        SceneManager.LoadScene(sceneName);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopAllCoroutines();
        if (group.alpha > 0f) StartCoroutine(FadeIn());
        else group.blocksRaycasts = false;
    }

    IEnumerator FadeIn()
    {
        yield return Fade(0f, FadeInTime);
        group.blocksRaycasts = false;
    }

    IEnumerator Fade(float target, float duration)
    {
        float start = group.alpha;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime) // works while paused too
        {
            group.alpha = Mathf.Lerp(start, target, t / duration);
            yield return null;
        }
        group.alpha = target;
    }
}
