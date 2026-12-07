using UnityEngine;
using UnityEngine.SceneManagement;

// Shared state for the on-screen buttons. TouchButton writes it, PlayerController reads it.
// Works the same in the editor (mouse clicks) and on a phone (touches), on any build platform.
public static class TouchInput
{
    static int leftHeld;
    static int rightHeld;
    static bool jumpPressed;
    static bool jumpHeld;
    static bool pausePressed;

    // -1 (left), 0 or +1 (right). Holding both cancels out.
    public static float Horizontal => (rightHeld > 0 ? 1f : 0f) - (leftHeld > 0 ? 1f : 0f);

    public static bool JumpHeld => jumpHeld;

    // True once per press. The caller consumes it.
    public static bool ConsumeJumpPressed()
    {
        bool pressed = jumpPressed;
        jumpPressed = false;
        return pressed;
    }

    // True once per press of the on-screen pause button. Read by pausemenu.
    public static bool ConsumePausePressed()
    {
        bool pressed = pausePressed;
        pausePressed = false;
        return pressed;
    }

    public static void Press(TouchButton.Action action)
    {
        switch (action)
        {
            case TouchButton.Action.Left: leftHeld++; break;
            case TouchButton.Action.Right: rightHeld++; break;
            case TouchButton.Action.Jump: jumpPressed = true; jumpHeld = true; break;
            case TouchButton.Action.Pause: pausePressed = true; break;
        }
    }

    public static void Release(TouchButton.Action action)
    {
        switch (action)
        {
            case TouchButton.Action.Left: leftHeld = Mathf.Max(0, leftHeld - 1); break;
            case TouchButton.Action.Right: rightHeld = Mathf.Max(0, rightHeld - 1); break;
            case TouchButton.Action.Jump: jumpHeld = false; break;
        }
    }

    public static void Reset()
    {
        leftHeld = rightHeld = 0;
        jumpPressed = jumpHeld = pausePressed = false;
    }

    // Static state outlives scenes, so clear it on every scene load and when play mode starts.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        Reset();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Reset();
}
