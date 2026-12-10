using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Editor-only Android helpers.
//   Ruby Ammaser > Android: Apply Player Settings  -> switch to Android + set the Phase 4 Player Settings
//   Ruby Ammaser > Android: Build APK              -> Builds/RubyAmmaser.apk
// Signing: if a custom keystore is set in Player Settings > Publishing Settings it is used (its passwords
// are entered there by the owner, never stored by this script); otherwise Unity signs with its debug key.
public static class AndroidBuildSetup
{
    const string PackageName = "com.sza619.rubyammaser"; // permanent once published
    const string ProductName = "Ruby Ammaser";
    const string CompanyName = "Ruby Ammaser";
    const string Version = "1.0";
    const int VersionCode = 1;
    const int MinApiLevel = 24; // Android 7.0
    const string IconPath = "Assets/Icons/AppIcon.png";
    const string ApkPath = "Builds/RubyAmmaser.apk";

    [MenuItem("Ruby Ammaser/Android: Apply Player Settings", true)]
    [MenuItem("Ruby Ammaser/Android: Build APK", true)]
    static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Ruby Ammaser/Android: Apply Player Settings")]
    public static void ApplyPlayerSettings()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            Debug.Log("Android: switching build platform to Android (this reimports assets, may take a few minutes)...");
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("Android: could not switch to Android. Is the Android Build Support module installed?");
                return;
            }
        }

        var android = NamedBuildTarget.Android;
        PlayerSettings.companyName = CompanyName;
        PlayerSettings.productName = ProductName;
        PlayerSettings.SetApplicationIdentifier(android, PackageName);
        PlayerSettings.bundleVersion = Version;
        PlayerSettings.Android.bundleVersionCode = VersionCode;

        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        if ((int)PlayerSettings.Android.minSdkVersion < MinApiLevel)
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)MinApiLevel;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto; // highest installed

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon != null)
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any); // default icon, all platforms
        else
            Debug.LogWarning("Android: icon not found at " + IconPath);
        SetAndroidIcons();

        EditorUserBuildSettings.buildAppBundle = false; // .apk for sideloading (.aab is for the Play Store)
        AssetDatabase.SaveAssets();

        Debug.Log($"Android: Player Settings applied. {PackageName} v{Version} ({VersionCode}), IL2CPP ARM64, " +
                  $"min API {(int)PlayerSettings.Android.minSdkVersion}, target API = highest installed. " +
                  (PlayerSettings.Android.useCustomKeystore ? "Signing: custom keystore." : "Signing: Unity debug key (no keystore set)."));
    }

    // Android 8+ shows the "adaptive" icon, made of two layers. If it is empty, Unity puts its own logo there,
    // even when the default icon is set. Older phones use the one-layer kinds (round and legacy).
    static void SetAndroidIcons()
    {
        var full = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        var back = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Branding/AppIconBackground.png");
        var front = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Branding/AppIconForeground.png");
        if (full == null || back == null || front == null)
        {
            Debug.LogError("Android: an icon picture is missing in Assets/Branding, the app would show the Unity logo.");
            return;
        }
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var i in icons)
            {
                if (i.maxLayerCount >= 2) i.SetTextures(back, front);
                else i.SetTextures(full);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Ruby Ammaser/Android: Build APK")]
    public static void BuildApk()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android
            || PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != PackageName)
            ApplyPlayerSettings();
        SetAndroidIcons();

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0 || !scenes[0].EndsWith("OpeningScene.unity"))
        {
            Debug.LogError("Android: build scene list is wrong. Run Ruby Ammaser > Set Build Scenes first.");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
        EditorUserBuildSettings.buildAppBundle = false;

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None,
        });

        var s = report.summary;
        if (s.result == BuildResult.Succeeded)
        {
            Debug.Log($"Android: BUILD SUCCEEDED -> {ApkPath} ({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime:mm\\:ss}). " +
                      (PlayerSettings.Android.useCustomKeystore ? "Signed with your keystore." : "Debug-signed."));
            EditorUtility.RevealInFinder(ApkPath);
        }
        else
        {
            Debug.LogError($"Android: BUILD {s.result.ToString().ToUpper()} with {s.totalErrors} error(s). See the Console above for details.");
        }
    }
}
