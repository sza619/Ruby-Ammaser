using UnityEngine;

// Short vibrations on Android (hurt, stomp, pickup). Off/on in Settings ("vibration" in PlayerPrefs).
public static class Haptics
{
    public static bool Enabled
    {
        get => PlayerPrefs.GetInt("vibration", 1) == 1;
        set { PlayerPrefs.SetInt("vibration", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static void Pulse(long milliseconds)
    {
        if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                vibrator.Call("vibrate", milliseconds);
        }
        catch (System.Exception)
        {
            Handheld.Vibrate(); // fallback (long buzz); also makes Unity add the VIBRATE permission
        }
#endif
    }
}
