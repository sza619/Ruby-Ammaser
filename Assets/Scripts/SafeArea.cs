using UnityEngine;

// Fits this RectTransform to Screen.safeArea, so UI inside it stays clear of notches, punch-hole
// cameras and rounded corners. Put it on a full-screen child of a screen-space Canvas and place
// the UI under it. Backgrounds that should fill the whole screen go outside it.
// Runs only in Play mode / on device (preview notches with Window > General > Device Simulator).
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    RectTransform rectTransform;
    Rect lastSafeArea;
    Vector2Int lastScreenSize;

    void Awake()
    {
        rectTransform = (RectTransform)transform;
        Apply();
    }

    void Update()
    {
        // Rotating between landscape left/right moves the notch to the other side.
        if (Screen.safeArea != lastSafeArea || Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
            Apply();
    }

    void Apply()
    {
        lastSafeArea = Screen.safeArea;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        if (Screen.width <= 0 || Screen.height <= 0) return;

        Vector2 min = lastSafeArea.position;
        Vector2 max = lastSafeArea.position + lastSafeArea.size;
        min.x /= Screen.width;  min.y /= Screen.height;
        max.x /= Screen.width;  max.y /= Screen.height;

        rectTransform.anchorMin = min;
        rectTransform.anchorMax = max;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
