#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace FeelTheMath.EditorTools
{
    /// <summary>
    /// Listening needs the RECORD_AUDIO permission. Should the app's own recognizer fail, it uses Android's SpeechRecognizer,
    /// and on Android 11+ it only sees the device's speech service with a &lt;queries&gt; entry. The students in the class
    /// speak with Android's TextToSpeech, which needs the same kind of entry. All are added to the generated manifest
    /// here, so no hand-edited AndroidManifest.xml is needed.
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

            // INTERNET is for the line to the speech server on the learner's own PC, which adb passes on.
            foreach (var name in new[] { "android.permission.RECORD_AUDIO", "android.permission.INTERNET" })
            {
                if (manifest.SelectSingleNode($"uses-permission[@android:name='{name}']", ns) != null) continue;
                var perm = doc.CreateElement("uses-permission");
                perm.SetAttribute("name", AndroidNs, name);
                manifest.PrependChild(perm);
            }

            foreach (var service in new[] { "android.speech.RecognitionService", "android.intent.action.TTS_SERVICE" })
            {
                if (manifest.SelectSingleNode($"queries/intent/action[@android:name='{service}']", ns) != null) continue;
                var queries = manifest.SelectSingleNode("queries") as XmlElement;
                if (queries == null)
                {
                    queries = doc.CreateElement("queries");
                    manifest.AppendChild(queries);
                }
                var intent = doc.CreateElement("intent");
                var action = doc.CreateElement("action");
                action.SetAttribute("name", AndroidNs, service);
                intent.AppendChild(action);
                queries.AppendChild(intent);
            }

            doc.Save(path);
            Debug.Log("[FeelTheMath] Manifest: added RECORD_AUDIO, INTERNET and the queries for the speech services (speech-to-text and text-to-speech).");
        }
    }
}
#endif
