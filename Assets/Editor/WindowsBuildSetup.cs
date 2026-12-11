using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Editor-only Windows PC build.
//   Ruby Ammaser > Windows: Build PC  -> Builds/PC/Ruby Ammaser.exe
// Without this the PC build is about 400 MB: the art is large (1890x1417 and so on) and only the
// Android import settings shrink and compress it. This gives every texture that has Android settings
// the same size limit for PC, and packs the game data with LZ4HC. Result: about 110 MB, of which
// about 55 MB is Unity's own engine files.
// PC compression (DXT/BC) needs sizes that are multiples of 4; pictures that still aren't stay uncompressed.
// The first run changes the texture .meta files (it adds a "Standalone" section), which is expected.
public static class WindowsBuildSetup
{
    const string ExePath = "Builds/PC/Ruby Ammaser.exe";

    [MenuItem("Ruby Ammaser/Windows: Build PC", true)]
    static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Ruby Ammaser/Windows: Build PC")]
    public static void BuildPc()
    {
        int changed = ApplyPcTextureSettings();
        Debug.Log($"Windows: PC texture settings updated on {changed} texture(s).");

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0 || !scenes[0].EndsWith("OpeningScene.unity"))
        {
            Debug.LogError("Windows: build scene list is wrong. Run Ruby Ammaser > Set Build Scenes first.");
            return;
        }

        string dir = Path.GetDirectoryName(ExePath);
        if (Directory.Exists(dir)) Directory.Delete(dir, true); // no leftovers from older builds
        Directory.CreateDirectory(dir);

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = ExePath,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.CompressWithLz4HC,
        });

        var s = report.summary;
        if (s.result != BuildResult.Succeeded)
        {
            Debug.LogError($"Windows: BUILD {s.result.ToString().ToUpper()} with {s.totalErrors} error(s). See the Console above.");
            return;
        }

        // Debug symbols for crash reports; not part of the game.
        foreach (var d in Directory.GetDirectories(dir, "*_BackUpThisFolder_ButDontShipItWithYourGame"))
            Directory.Delete(d, true);
        long bytes = new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
        Debug.Log($"Windows: BUILD SUCCEEDED -> {ExePath} ({bytes / (1024f * 1024f):0} MB on disk, {s.totalTime:mm\\:ss}). " +
                  "Switch back with Ruby Ammaser > Android: Build APK before the next phone build.");
        EditorUtility.RevealInFinder(ExePath);
    }

    // Copies each texture's Android size limit to a PC override, with high-quality compression (BC7: same size as DXT5, fewer smudges).
    static int ApplyPcTextureSettings()
    {
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
        {
            var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
            if (ti == null) continue;
            var android = ti.GetPlatformTextureSettings("Android");
            if (!android.overridden) continue;
            var pc = ti.GetPlatformTextureSettings("Standalone");
            if (pc.overridden && pc.maxTextureSize == android.maxTextureSize
                && pc.format == TextureImporterFormat.Automatic
                && pc.textureCompression == TextureImporterCompression.CompressedHQ) continue;
            pc.overridden = true;
            pc.maxTextureSize = android.maxTextureSize;
            pc.format = TextureImporterFormat.Automatic;
            pc.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SetPlatformTextureSettings(pc);
            ti.SaveAndReimport();
            n++;
        }
        return n;
    }
}
