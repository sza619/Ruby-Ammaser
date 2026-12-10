using UnityEngine;
using UnityEngine.SceneManagement;

// Music and sound effects for the whole game. Created once at startup by GameBootstrap and kept
// across scenes, so the music doesn't restart on every scene change.
// Volumes are saved in PlayerPrefs ("musicVolume", "sfxVolume").
public class GameAudio : MonoBehaviour
{
    const string MusicKey = "musicVolume";
    const string SfxKey = "sfxVolume";
    const string MusicResource = "MainMenusound"; // Assets/Resources/MainMenusound.wav (the game's only music)

    static GameAudio instance;
    AudioSource music, sfx;
    AudioClip pickup, fake, hurt, checkpoint;

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicKey, 0.6f);
        set
        {
            PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
            if (instance != null) instance.music.volume = MusicVolume;
        }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(SfxKey, 1f);
        set => PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
    }

    public static void SaveVolumes() => PlayerPrefs.Save();

    public static void PlayPickup() => Play(instance != null ? instance.pickup : null, 0.7f, Random.Range(0.95f, 1.08f));
    public static void PlayFake() => Play(instance != null ? instance.fake : null, 0.8f);
    public static void PlayHurt() => Play(instance != null ? instance.hurt : null, 0.9f);
    public static void PlayCheckpoint() => Play(instance != null ? instance.checkpoint : null, 0.7f);

    public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (instance == null || clip == null) return;
        instance.sfx.pitch = pitch;
        instance.sfx.PlayOneShot(clip, volume * SfxVolume);
    }

    public static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("GameAudio");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
    }

    void Awake()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.volume = MusicVolume;
        music.clip = Resources.Load<AudioClip>(MusicResource);

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        pickup = Synth.Pickup();
        fake = Synth.Fake();
        hurt = Synth.Hurt();
        checkpoint = Synth.Checkpoint();

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // The menu scenes have their own AudioSource playing the same track from the start.
        // Silence those so our music plays on smoothly instead.
        foreach (var src in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (src.gameObject == gameObject) continue;
            bool isMusic = (src.clip != null && src.clip.name == MusicResource)
                           || (src.resource != null && src.resource.name == MusicResource);
            if (!isMusic) continue;
            src.Stop();
            src.enabled = false;
        }

        if (music.clip != null && !music.isPlaying)
            music.Play();
    }

    // Short sound effects generated in code (no extra audio files needed).
    static class Synth
    {
        const int Rate = 44100;

        public static AudioClip Pickup() => Make("pickup", 0.22f, t =>
        {
            float f = t < 0.07f ? 988f : 1319f; // B5 then E6
            float local = t < 0.07f ? t : t - 0.07f;
            return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-local * 18f) * 0.5f;
        });

        public static AudioClip Fake() => Make("fake", 0.3f, t =>
        {
            float f = Mathf.Lerp(330f, 110f, t / 0.3f);
            float square = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t));
            return square * 0.25f * (1f - t / 0.3f);
        });

        public static AudioClip Hurt()
        {
            var rng = new System.Random(7);
            return Make("hurt", 0.25f, t =>
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 60f, t / 0.25f) * t);
                return (noise * 0.3f * Mathf.Exp(-t * 25f) + thump * 0.6f) * (1f - t / 0.25f);
            });
        }

        public static AudioClip Checkpoint() => Make("checkpoint", 0.36f, t =>
        {
            int step = Mathf.Min(2, (int)(t / 0.09f));
            float f = new[] { 659f, 880f, 1109f }[step];
            float local = t - step * 0.09f;
            return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-local * 10f) * 0.4f;
        });

        static AudioClip Make(string name, float seconds, System.Func<float, float> wave)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float fadeIn = Mathf.Clamp01(i / 64f); // avoid clicks
                data[i] = wave(t) * fadeIn;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
