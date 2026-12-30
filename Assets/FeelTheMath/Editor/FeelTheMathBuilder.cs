using System;
using System.IO;
using System.Linq;
using FeelTheMath.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FeelTheMath.EditorTools
{
    /// <summary>
    /// One-click project setup and the APK build entry used by the README and CI:
    ///   unity build &lt;project&gt; --target Android --execute-method FeelTheMath.EditorTools.FeelTheMathBuilder.BuildApk --output Builds/FeelTheMath.apk
    /// </summary>
    public static class FeelTheMathBuilder
    {
        public const string ScenePath = "Assets/FeelTheMath/Scenes/FeelTheMath.unity";
        private const string TemplateScene = "Assets/Scenes/SampleScene.unity";
        private const string MaterialDir = "Assets/FeelTheMath/Resources/FeelTheMath";
        public const string PackageId = "com.bofadesium.feelthemath";
        public const string Version = "0.7.0";
        /// <summary>Goes up with every release: Android won't install an app over one with a higher number.</summary>
        private const int VersionCode = 7;
        private const string DefaultApk = "Builds/FeelTheMath.apk";

        [MenuItem("Feel the Math/Set Up Project")]
        public static void SetUpProject()
        {
            EnsureMaterials();
            EnsureScene();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("[FeelTheMath] Project set up: scene " + ScenePath);
        }

        [MenuItem("Feel the Math/Build APK")]
        public static void BuildApkMenu() => Build(DefaultApk, exitOnFinish: false);

        /// <summary>Batch-mode entry point. Output path: -output / --output / -customBuildPath arg, FTM_APK_PATH, or Builds/FeelTheMath.apk.</summary>
        public static void BuildApk() => Build(ResolveOutput(DefaultApk), exitOnFinish: Application.isBatchMode);

        internal static string ResolveOutput(string otherwise)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                var a = args[i].ToLowerInvariant();
                if (a == "-output" || a == "--output" || a == "-custombuildpath" || a == "-buildpath") return args[i + 1];
            }
            var env = Environment.GetEnvironmentVariable("FTM_APK_PATH");
            return string.IsNullOrEmpty(env) ? otherwise : env;
        }

        private static void Build(string apkPath, bool exitOnFinish)
        {
            Prepare(apkPath);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            Debug.Log("[FeelTheMath] Building " + Path.GetFullPath(apkPath));
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Finish(report, exitOnFinish);
        }

        /// <summary>Sets the project up, switches the Editor to Android and makes the folder for the APK.</summary>
        internal static void Prepare(string apkPath)
        {
            SetUpProject();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;

            var dir = Path.GetDirectoryName(Path.GetFullPath(apkPath));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        }

        internal static void Finish(BuildReport report, bool exitOnFinish)
        {
            var s = report.summary;
            Debug.Log($"[FeelTheMath] Build {s.result}: {s.outputPath} ({s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalTime})");
            if (exitOnFinish) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static void EnsureMaterials()
        {
            Directory.CreateDirectory(MaterialDir);
            MakeMaterial("FTM_Unlit", "Universal Render Pipeline/Unlit");
            MakeMaterial("FTM_Lit", "Universal Render Pipeline/Lit");
        }

        private static void MakeMaterial(string name, string shaderName)
        {
            var path = $"{MaterialDir}/{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogError("[FeelTheMath] Shader not found: " + shaderName); return; }
            AssetDatabase.CreateAsset(new Material(shader) { name = name }, path);
        }

        private static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                if (!AssetDatabase.CopyAsset(TemplateScene, ScenePath))
                    throw new Exception("Could not copy " + TemplateScene + " (it holds the XR Origin from the PICO template).");
            }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var app = UnityEngine.Object.FindFirstObjectByType<FeelTheMathApp>();
            if (app == null)
            {
                app = new GameObject("FeelTheMath").AddComponent<FeelTheMathApp>();
                EditorSceneManager.MarkSceneDirty(scene);
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.5f, 0.6f);
            RenderSettings.ambientEquatorColor = new Color(0.3f, 0.33f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.12f, 0.15f);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Feel the Math";
            PlayerSettings.companyName = "Feel the Math";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, PackageId);
        }
    }
}
