using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunnyBackyard.EditorTools
{
    /// <summary>
    /// Creates the additive Sunny Backyard scene (from the PICO template scene, so the XR Origin,
    /// camera and interaction manager are preserved) and builds it as a separate Android APK.
    /// The Feel the Math scene, bundle identifier and build settings are restored after the build.
    /// </summary>
    public static class SunnyBackyardBuilder
    {
        public const string ScenePath = "Assets/SunnyBackyard/Scenes/SunnyBackyard.unity";
        private const string TemplateScene = "Assets/Scenes/SampleScene.unity";
        private const string PackageId = "com.bofadesium.sunnybackyard";
        private const string Version = "0.1.0";
        private const string DefaultApk = "Builds/SunnyBackyard.apk";

        [MenuItem("Sunny Backyard/Create Scene")]
        public static void CreateScene()
        {
            EnsureScene();
            Debug.Log("[SunnyBackyard] Scene ready: " + ScenePath);
        }

        [MenuItem("Sunny Backyard/Build APK")]
        public static void BuildApkMenu() => Build(DefaultApk, exitOnFinish: false);

        /// <summary>Batch-mode entry: unity build ... --execute-method SunnyBackyard.EditorTools.SunnyBackyardBuilder.BuildApk --output Builds/SunnyBackyard.apk</summary>
        public static void BuildApk() => Build(ResolveOutput(), exitOnFinish: Application.isBatchMode);

        private static string ResolveOutput()
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                var a = args[i].ToLowerInvariant();
                if (a == "-output" || a == "--output" || a == "-custombuildpath" || a == "-buildpath")
                    return args[i + 1];
            }
            var env = Environment.GetEnvironmentVariable("SB_APK_PATH");
            return string.IsNullOrEmpty(env) ? DefaultApk : env;
        }

        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var template = EditorSceneManager.OpenScene(TemplateScene, OpenSceneMode.Single);
                if (!EditorSceneManager.SaveScene(template, ScenePath))
                    throw new Exception($"Could not save {TemplateScene} into {ScenePath}.");
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (UnityEngine.Object.FindFirstObjectByType<SunnyBackyardGame>() == null)
            {
                var root = new GameObject("SunnyBackyardGame");
                root.AddComponent<SunnyBackyardGame>();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // Register the additive scene for PlayMode tests and manual scene switching.
            // The Feel the Math build uses an explicit single-scene list, so this does not change it.
            var scenes = EditorBuildSettings.scenes;
            if (!scenes.Any(s => s.path == ScenePath))
            {
                var list = scenes.ToList();
                list.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }

        private static void Build(string apkPath, bool exitOnFinish)
        {
            EnsureScene();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            var originalId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            var originalProduct = PlayerSettings.productName;
            var originalCompany = PlayerSettings.companyName;
            var originalVersion = PlayerSettings.bundleVersion;

            var dir = Path.GetDirectoryName(Path.GetFullPath(apkPath));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var exitCode = 0;
            try
            {
                // Separate build: new bundle id/product so the Feel the Math app is not replaced.
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
                PlayerSettings.productName = "Sunny Backyard";
                PlayerSettings.companyName = "Feel the Math";
                PlayerSettings.bundleVersion = Version;

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = apkPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                };

                Debug.Log($"[SunnyBackyard] Building {Path.GetFullPath(apkPath)}");
                var report = BuildPipeline.BuildPlayer(options);
                var summary = report.summary;
                Debug.Log($"[SunnyBackyard] Build {summary.result}: {summary.outputPath} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} errors, {summary.totalTime})");
                if (!string.Equals(summary.result.ToString(), "Succeeded", StringComparison.OrdinalIgnoreCase)) exitCode = 1;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exitCode = 1;
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, originalId);
                PlayerSettings.productName = originalProduct;
                PlayerSettings.companyName = originalCompany;
                PlayerSettings.bundleVersion = originalVersion;
                AssetDatabase.SaveAssets();
            }

            if (exitOnFinish) EditorApplication.Exit(exitCode);
        }
    }
}