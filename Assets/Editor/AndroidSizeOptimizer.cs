using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Editor-only: Ruby Ammaser > Android: Optimize Size. Safe to run more than once.
// Only Android settings change: the source PNGs and the PC/editor import settings stay as they are.
// 1. Textures: Android override = ASTC 6x6 (compressed on the GPU, ~9x smaller than raw RGBA) with a
//    max size that fits how big each sprite appears on a phone screen.
// 2. Code: managed stripping High + IL2CPP "optimize size". Game scripts are kept whole by Assets/link.xml.
public static class AndroidSizeOptimizer
{
    const string Android = "Android";

    // First matching rule wins. Max size caps the longest side (the source PNG is not touched).
    static readonly (string pathContains, int maxSize)[] Rules =
    {
        ("/bg-",            2048), // level backgrounds fill the screen; keep full detail
        ("backgroundWL",    2048),
        ("/Walk/",          1024), // player frames show ~430 px tall on a 1080p screen
        ("/Idle/",          1024),
        ("/left.png",        512), // UI buttons show at ~220 px
        ("/right.png",       512),
        ("/jump.png",        512),
        ("/pause.png",       512),
        ("/joystick/",       512),
        ("",                1024), // everything else (enemies, platforms, door, rubies, text images)
    };

    static readonly string[] Folders = { "Assets/characters", "Assets/joystick" };

    [MenuItem("Ruby Ammaser/Android: Optimize Size", true)]
    static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Ruby Ammaser/Android: Optimize Size")]
    public static void Run()
    {
        int changed = 0, total = 0;
        var guids = AssetDatabase.FindAssets("t:Texture2D", Folders);
        try
        {
            AssetDatabase.StartAssetEditing();
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                total++;

                int maxSize = Rules.First(r => path.Contains(r.pathContains)).maxSize;
                var s = ti.GetPlatformTextureSettings(Android);
                if (s.overridden && s.maxTextureSize == maxSize && s.format == TextureImporterFormat.ASTC_6x6)
                    continue;

                s.overridden = true;
                s.maxTextureSize = maxSize;
                s.format = TextureImporterFormat.ASTC_6x6;
                s.textureCompression = TextureImporterCompression.Compressed;
                s.compressionQuality = (int)TextureCompressionQuality.Normal;
                ti.SetPlatformTextureSettings(s);
                ti.SaveAndReimport();
                changed++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        var android = NamedBuildTarget.Android;
        PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.High);
        PlayerSettings.SetIl2CppCodeGeneration(android, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.stripEngineCode = true;
        AssetDatabase.SaveAssets();

        Debug.Log($"Android: Optimize Size done. Textures: {changed} of {total} updated to ASTC 6x6 with Android max sizes. " +
                  "Code: managed stripping High, IL2CPP optimize size, engine code stripping on. Rebuild the APK to see the new size.");
    }
}
