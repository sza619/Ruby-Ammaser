using UnityEngine;
using UnityEngine.EventSystems;

// Put on a UI Image. Pressing it holds the action until the finger (or mouse) is lifted
// or slides off the button. Needs an EventSystem in the scene.
public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public enum Action { Left, Right, Jump, Pause }

    public Action action;

    bool pressed;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pressed) return;
        pressed = true;
        TouchInput.Press(action);
    }

    public void OnPointerUp(PointerEventData eventData) => Release();

    public void OnPointerExit(PointerEventData eventData) => Release();

    void OnDisable() => Release();

    // The game pauses with Time.timeScale = 0; drop held buttons when the app goes to the background.
    void OnApplicationPause(bool paused)
    {
        if (paused) Release();
    }

    void Release()
    {
        if (!pressed) return;
        pressed = false;
        TouchInput.Release(action);
    }
}
