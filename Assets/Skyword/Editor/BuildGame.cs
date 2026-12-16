using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Skyword.Core;

namespace Skyword.Editor
{
    public static class BuildGame
    {
        [MenuItem("Skyword/Review/Play with English demo save")]
        public static void ReviewEnglish() => Review(true);
        [MenuItem("Skyword/Review/Play with Turkish demo save")]
        public static void ReviewTurkish() => Review(false);

        static void Review(bool english)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                Debug.LogWarning("Stop Play mode and wait for compilation before starting a review.");
                return;
            }
            GameData.Load();
            var data = ReviewSession.Create(english).Data;
            SessionState.SetString(SkywordApp.ReviewKey, JsonUtility.ToJson(data));
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Skyword/Tests/Run gameplay and economy checks")]
        public static void RunChecks()
        {
            var rng = Random.state;
            try
            {
                LevelChecks.Run();
                BalanceChecks.Run();
                Debug.Log("PASS Skyword gameplay and economy");
            }
            finally { Random.state = rng; }
        }

        [MenuItem("Skyword/Build Android App Bundle")]
        public static void AndroidBundle()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Install Android Build Support, the SDK, NDK and OpenJDK.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch to Android in Build Profiles.");
            LevelChecks.Run();
            var android = NamedBuildTarget.Android;
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
                throw new BuildFailedException("Select your upload key in Publishing Settings.");
            var id = PlayerSettings.GetApplicationIdentifier(android);
            if (string.IsNullOrEmpty(id) || id.StartsWith("com.DefaultCompany") || id == "com.Skyword.Skyword")
                throw new BuildFailedException("Set a unique Android package identifier in Player Settings.");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.bundleVersionCode = Mathf.Max(17, PlayerSettings.Android.bundleVersionCode);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.bundleVersion = "2.1.1";
            EditorUserBuildSettings.buildAppBundle = true;
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("BuildAndroid");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Skyword/Scenes/Main.unity" },
                locationPathName = "BuildAndroid/Skyword.aab",
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(report.summary.result.ToString());
            Debug.Log("Android bundle built: " + report.summary.outputPath);
        }

        [MenuItem("Skyword/Build Windows")]
        public static void BuildWindows()
        {
            LevelChecks.Run();
            const string scene = "Assets/Skyword/Scenes/Main.unity";
            PlayerSettings.companyName = "Skyword";
            PlayerSettings.productName = "Skyword";
            PlayerSettings.defaultScreenWidth = 360;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.bundleVersion = "2.1.1";
            PlayerSettings.Android.bundleVersionCode = Mathf.Max(17, PlayerSettings.Android.bundleVersionCode);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Skyword/Resources/Art/Sprites/airship.png");
            if (icon != null)
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scene, true) };
            AssetDatabase.SaveAssets();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = "Build/Skyword.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4HC
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Skyword build failed: " + report.summary.result);
            File.Copy("Assets/Skyword/Resources/Fonts/OFL.txt", "Build/OFL.txt", true);
            File.Copy("AUDIO.md", "Build/AUDIO.md", true);
            Debug.Log("Skyword build succeeded: " + report.summary.outputPath);
        }
    }
}
