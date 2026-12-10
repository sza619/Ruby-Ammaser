using UnityEngine;

// Frames per second in the bottom-left corner, only in Development Builds (Build Settings >
// Development Build). Handy for checking 60 fps on a cheap phone. Added by GameBootstrap.
public class FpsCounter : MonoBehaviour
{
    float smoothed = 60f;
    GUIStyle style;

    public static void CreateIfDevelopment()
    {
        if (!Debug.isDebugBuild || Application.isEditor) return;
        var go = new GameObject("FpsCounter");
        DontDestroyOnLoad(go);
        go.AddComponent<FpsCounter>();
    }

    void Update()
    {
        if (Time.unscaledDeltaTime > 0f)
            smoothed = Mathf.Lerp(smoothed, 1f / Time.unscaledDeltaTime, 0.05f);
    }

    void OnGUI()
    {
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 40) };
        style.normal.textColor = smoothed >= 55f ? Color.green : smoothed >= 30f ? Color.yellow : Color.red;
        GUI.Label(new Rect(10, Screen.height - style.fontSize * 2f, 300, style.fontSize * 1.6f),
            $"{smoothed:0} fps", style);
    }
}
