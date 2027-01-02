using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FeelTheMath.Core;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace FeelTheMath.EditorTools
{
    /// <summary>
    /// Builds the same app for an ordinary Android phone: a flat screen and touch, no headset.
    ///   unity build &lt;project&gt; --target Android --execute-method FeelTheMath.EditorTools.PhoneBuilder.BuildApk --output Builds/FeelTheMath-phone.apk
    /// The scripts see FTM_PHONE (see <see cref="PhoneMode"/>). The scene is a copy of the app's scene with a plain camera in
    /// place of the XR rig, and no XR loader starts, so the PICO SDK leaves the headset's entries out of the manifest. The app
    /// has its own id, so both can be installed side by side. Whatever this changes in the project it puts back after the build.
    /// </summary>
    public static class PhoneBuilder
    {
        public const string PackageId = FeelTheMathBuilder.PackageId + ".phone";
        public const string Define = "FTM_PHONE";
        private const string PhoneScenePath = "Assets/FeelTheMath/Scenes/FeelTheMathPhone.unity";
        private const string DefaultApk = "Builds/FeelTheMath-phone.apk";

        /// <summary>True while the phone app is being built. The build steps below do nothing in a PICO build.</summary>
        internal static bool Building { get; private set; }

        // Static, so Unity doesn't unload the settings between two steps of the build: reloaded, they would have the PICO loader again.
        private static XRManagerSettings _xr;

        [MenuItem("Feel the Math/Build Phone APK")]
        public static void BuildApkMenu() => Build(DefaultApk, exitOnFinish: false);

        /// <summary>Batch-mode entry point. The output path comes from the same places as in <see cref="FeelTheMathBuilder.BuildApk"/>.</summary>
        public static void BuildApk() => Build(FeelTheMathBuilder.ResolveOutput(DefaultApk), exitOnFinish: Application.isBatchMode);

        private static void Build(string apkPath, bool exitOnFinish)
        {
            // The scene list and the render settings as they are in the project: the preparation changes the one, the build the other.
            var scenes = EditorBuildSettings.scenes;
            var files = new Dictionary<string, byte[]>();
            foreach (var pipeline in GraphicsSettings.allConfiguredRenderPipelines)
            {
                string file = AssetDatabase.GetAssetPath(pipeline);
                if (!string.IsNullOrEmpty(file) && File.Exists(file)) files[file] = File.ReadAllBytes(file);
            }
            BuildReport report;
            try
            {
                FeelTheMathBuilder.Prepare(apkPath);
                report = BuildPhone(apkPath);
            }
            finally
            {
                EditorBuildSettings.scenes = scenes;
                AssetDatabase.SaveAssets();
                foreach (var file in files)
                {
                    if (File.ReadAllBytes(file.Key).SequenceEqual(file.Value)) continue;
                    File.WriteAllBytes(file.Key, file.Value);
                    AssetDatabase.ImportAsset(file.Key, ImportAssetOptions.ForceUpdate);
                }
            }
            FeelTheMathBuilder.Finish(report, exitOnFinish);
        }

        /// <summary>Builds with the phone's scene, name and screen direction and without an XR loader, and puts those back.</summary>
        private static BuildReport BuildPhone(string apkPath)
        {
            var android = NamedBuildTarget.Android;
            string id = PlayerSettings.GetApplicationIdentifier(android);
            var orientation = PlayerSettings.defaultInterfaceOrientation;
            bool portrait = PlayerSettings.allowedAutorotateToPortrait, upsideDown = PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            bool left = PlayerSettings.allowedAutorotateToLandscapeLeft, right = PlayerSettings.allowedAutorotateToLandscapeRight;
            var general = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            _xr = general != null ? general.AssignedSettings : null;
            var loaders = _xr != null ? new List<XRLoader>(_xr.activeLoaders) : null;

            Building = true;
            try
            {
                MakePhoneScene();
                PlayerSettings.SetApplicationIdentifier(android, PackageId);
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
                if (_xr != null) _xr.TrySetLoaders(new List<XRLoader>());

                Debug.Log("[FeelTheMath] Building the phone app " + Path.GetFullPath(apkPath));
                return BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { PhoneScenePath },
                    locationPathName = apkPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    extraScriptingDefines = new[] { Define },
                    options = BuildOptions.None,
                });
            }
            finally
            {
                if (_xr != null) _xr.TrySetLoaders(loaders);
                _xr = null;
                PlayerSettings.SetApplicationIdentifier(android, id);
                PlayerSettings.defaultInterfaceOrientation = orientation;
                PlayerSettings.allowedAutorotateToPortrait = portrait;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = upsideDown;
                PlayerSettings.allowedAutorotateToLandscapeLeft = left;
                PlayerSettings.allowedAutorotateToLandscapeRight = right;
                EditorSceneManager.OpenScene(FeelTheMathBuilder.ScenePath, OpenSceneMode.Single);
                AssetDatabase.DeleteAsset(PhoneScenePath);
                AssetDatabase.SaveAssets();
                Building = false;
            }
        }

        /// <summary>
        /// The app's scene with a plain camera at standing height instead of the XR rig. It is a scene file of its own, not a
        /// change made while the scene is built: Unity keeps built scenes for the next build, and the PICO app must never get this one.
        /// </summary>
        private static void MakePhoneScene()
        {
            var scene = EditorSceneManager.OpenScene(FeelTheMathBuilder.ScenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<FeelTheMathApp>(true) == null && root.GetComponentInChildren<Light>(true) == null)
                    UnityEngine.Object.DestroyImmediate(root);

            // Named like the rig in the headset: PlayerInput moves the topmost of the three.
            var rig = new GameObject("Rig").transform;
            var offset = new GameObject("Camera Offset").transform;
            offset.SetParent(rig, false);
            var head = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.transform;
            head.SetParent(offset, false);
            head.localPosition = new Vector3(0, 1.6f, 0);

            if (!EditorSceneManager.SaveScene(scene, PhoneScenePath)) throw new BuildFailedException("Could not save " + PhoneScenePath);
        }
    }

    /// <summary>Leaves out of the phone app what only a headset can use. Runs after the PICO SDK's own steps, which have order 0.</summary>
    internal sealed class PhoneBuildPreprocessor : IPreprocessBuildWithReport
    {
        private const string PicoPackages = "Packages/com.bytedance.pico.";
        public int callbackOrder => int.MaxValue;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!PhoneBuilder.Building) return;

            // Start-up switches for the headset's display. The PICO SDK writes them into every Android build.
            EditorUserBuildSettings.SetPlatformSettings(BuildPipeline.GetBuildTargetName(BuildTarget.Android), "xr-boot-settings", "");

            foreach (var plugin in PluginImporter.GetAllImporters())
            {
                string path = plugin.assetPath;
                if (!path.StartsWith(PicoPackages, StringComparison.Ordinal)) continue;
                if (!path.EndsWith(".aar", StringComparison.Ordinal) && !path.EndsWith(".so", StringComparison.Ordinal)) continue;
                // The SDK decides about these itself in every build: with no PICO loader it leaves them out.
                if (path.Contains("PxrPlatform.aar") || path.Contains("StagePlatform.aar") || path.Contains(".ForUnitySDK.aar")) continue;
                // Unity asks again in every later build of this session, so a PICO build after this one still gets them.
                plugin.SetIncludeInBuildDelegate(_ => !PhoneBuilder.Building);
            }
        }
    }

#if UNITY_ANDROID
    /// <summary>Stops a phone build that would only run on a headset, instead of leaving an APK that looks fine.</summary>
    internal sealed class PhoneManifestCheck : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => int.MaxValue;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            if (!PhoneBuilder.Building) return;
            var path = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
            if (File.Exists(path) && File.ReadAllText(path).Contains("pvr.app.type"))
                throw new BuildFailedException("The phone app's manifest says it is a headset app: the PICO XR loader was still on.");
        }
    }
#endif
}
