using UnityEngine;

// "Level 2" intro screen: continues to level 2 on a tap/click anywhere, or by itself after a few seconds.
// The existing button still calls tonextlevel(); SceneFlow makes sure the scene loads only once.
public class togamescene1 : MonoBehaviour
{
    public float autoContinueSeconds = 3f;
    float startTime;

    void Start()
    {
        startTime = Time.unscaledTime;
    }

    void Update()
    {
        bool tapped = Input.GetMouseButtonDown(0); // also true for a touch on phones
        for (int i = 0; i < Input.touchCount && !tapped; i++)
            tapped = Input.GetTouch(i).phase == TouchPhase.Began;

        // Ignore taps in the first moment so a touch that ended level 1 doesn't skip the screen.
        float shown = Time.unscaledTime - startTime;
        if ((tapped && shown > 0.3f) || shown >= autoContinueSeconds)
            tonextlevel();
    }

    public void tonextlevel()
    {
        SceneFlow.Load("GameScene 1");
    }
}
