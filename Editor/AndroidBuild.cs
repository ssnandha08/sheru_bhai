using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sheru.EditorTools
{
    /// <summary>
    /// One-click / CI Android build (sections 2, 14, 19):
    /// applies the full mobile player configuration (IL2CPP, ARM64, ids, min SDK),
    /// guarantees URP is assigned, generates the Dev scene if missing, and builds
    /// an installable APK to build/Android/SheruBhai.apk.
    /// Used BOTH by the editor menu and by GameCI (unity-builder buildMethod).
    /// </summary>
    public static class AndroidBuild
    {
        private const string ScenePath = "Assets/_Game/Scenes/Dev.unity";
        private const string RelativeOutput = "build/Android/SheruBhai.apk";

        private static string ProjectRoot =>
            Path.GetDirectoryName(Application.dataPath) ?? ".";

        private static string OutputPath => Path.Combine(ProjectRoot, RelativeOutput);

        // -------------------------------------------------------- editor menu

        [MenuItem("Sheru/Build/Android APK (configured)")]
        public static void BuildFromMenu()
        {
            bool ok = Run();
            EditorUtility.DisplayDialog("SHERU BHAI — Android Build",
                ok ? "BUILD SUCCEEDED\n\n" + RelativeOutput
                   : "BUILD FAILED — see the Console for errors.",
                "OK");
        }

        // -------------------------------------------------------- CI entry point (GameCI)

        /// <summary>Static method invoked by game-ci/unity-builder buildMethod.</summary>
        public static void BuildAndroidApk()
        {
            bool ok = Run();
            if (!ok && Application.isBatchMode)
                EditorApplication.Exit(1); // fail the CI job
        }

        // -------------------------------------------------------- shared

        private static bool Run()
        {
            ApplyPlayerSettings();
            UrpBootstrap.Ensure();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            string scenePath = EnsureDevScene();
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath)!);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log($"[SHERU] Android build {(ok ? "SUCCEEDED" : "FAILED")} — " +
                      $"{report.summary.totalSize / (1024 * 1024)} MB, " +
                      $"{report.summary.totalErrors} error(s).");
            return ok;
        }

        /// <summary>
        /// Full mobile configuration from section 2 — set programmatically so the
        /// build is correct even on a fresh clone with default ProjectSettings.
        /// </summary>
        private static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "SheruGames";
            PlayerSettings.productName = "SHERU BHAI: CITY OF CHAOS";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,
                "com.sherugames.cityofchaos");

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,
                ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures =
                AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel22;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android,
                ManagedStrippingLevel.Low);
            PlayerSettings.Android.androidIsGame = true;
            PlayerSettings.Android.blitType = AndroidBlitType.Never; // perf: no MSAA resolve

            Debug.Log("[SHERU] Player settings applied: IL2CPP + ARMv7/ARM64, minSdk 22, Gamma, portrait.");
        }

        /// <summary>
        /// The Dev scene is generated on demand (same code path as the
        /// Sheru → Dev → Build Dev Scene menu) so CI and local builds match.
        /// </summary>
        private static string EnsureDevScene()
        {
            string sceneDir = Path.Combine(ProjectRoot, "Assets/_Game/Scenes");
            Directory.CreateDirectory(sceneDir);

            if (!File.Exists(Path.Combine(ProjectRoot, ScenePath)))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                DevSceneBuilder.Build();
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("[SHERU] Dev scene generated for build: " + ScenePath);
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            return ScenePath;
        }
    }
}
