#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace FeelTheMath.EditorTools
{
    /// <summary>
    /// Speech-to-text answers use Android's SpeechRecognizer. That needs the RECORD_AUDIO permission, and on
    /// Android 11+ a &lt;queries&gt; entry so the app can see the device's speech service. Both are added to the
    /// generated manifest here, so no hand-edited AndroidManifest.xml is needed.
    /// </summary>
    public sealed class SpeechManifestPostprocessor : IPostGenerateGradleAndroidProject
    {
        private const string AndroidNs = "http://schemas.android.com/apk/res/android";
        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            var path = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(path)) { Debug.LogWarning("[FeelTheMath] No manifest at " + path + "; speech-to-text may be unavailable."); return; }

            var doc = new XmlDocument();
            doc.Load(path);
            var manifest = doc.DocumentElement;
            if (manifest == null) return;
            var ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("android", AndroidNs);

            if (manifest.SelectSingleNode("uses-permission[@android:name='android.permission.RECORD_AUDIO']", ns) == null)
            {
                var perm = doc.CreateElement("uses-permission");
                perm.SetAttribute("name", AndroidNs, "android.permission.RECORD_AUDIO");
                manifest.PrependChild(perm);
            }

            if (manifest.SelectSingleNode("queries/intent/action[@android:name='android.speech.RecognitionService']", ns) == null)
            {
                var queries = manifest.SelectSingleNode("queries") as XmlElement;
                if (queries == null)
                {
                    queries = doc.CreateElement("queries");
                    manifest.AppendChild(queries);
                }
                var intent = doc.CreateElement("intent");
                var action = doc.CreateElement("action");
                action.SetAttribute("name", AndroidNs, "android.speech.RecognitionService");
                intent.AppendChild(action);
                queries.AppendChild(intent);
            }

            doc.Save(path);
            Debug.Log("[FeelTheMath] Manifest: added RECORD_AUDIO and the speech-service query for speech-to-text answers.");
        }
    }
}
#endif
