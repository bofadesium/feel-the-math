using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
#if UNITY_ANDROID && !UNITY_EDITOR
using System.Linq;
using System.Runtime.InteropServices;
using FeelTheMath.Learning;
using UnityEngine;
#endif

namespace FeelTheMath.Core
{
    /// <summary>
    /// The model that comes with the app: "vosk-model-small-en-us-0.15" from https://alphacephei.com/vosk/models, as a zip file.
    /// The recognizer can only read it from a folder, so it is unpacked once.
    /// </summary>
    public static class SpeechModelFiles
    {
        public const string Name = "vosk-model-small-en-us-0.15";

        /// <summary>The folder with the model. The first time, that takes a few seconds and 71 MB.</summary>
        /// <param name="package">The app's own package, which is a zip file, too.</param>
        /// <param name="entry">Where in it the model is.</param>
        /// <param name="home">The folder to unpack it in.</param>
        public static string Unpack(string package, string entry, string home)
        {
            string folder = Path.Combine(home, Name), complete = Path.Combine(folder, "complete"), zip = folder + ".zip";
            if (File.Exists(complete)) return folder;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);   // it was interrupted
            Directory.CreateDirectory(folder);
            try
            {
                using (var all = new ZipArchive(File.OpenRead(package), ZipArchiveMode.Read))
                    Copy(all.GetEntry(entry) ?? throw new FileNotFoundException("The speech model is missing in the app."), zip);
                using (var model = new ZipArchive(File.OpenRead(zip), ZipArchiveMode.Read))
                    foreach (var file in model.Entries)
                    {
                        if (file.FullName.EndsWith("/", StringComparison.Ordinal)) continue;
                        string path = Path.GetFullPath(Path.Combine(home, file.FullName));
                        if (!path.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.Ordinal)) throw new InvalidDataException("The speech model has a file in the wrong place.");
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        Copy(file, path);
                    }
                File.WriteAllText(complete, "");
            }
            catch (Exception)
            {
                Directory.Delete(folder, true);   // half a model would crash the recognizer
                throw;
            }
            finally { File.Delete(zip); }
            return folder;
        }

        private static void Copy(ZipArchiveEntry from, string to)
        {
            using (var source = from.Open())
            using (var target = File.Create(to))
            {
                source.CopyTo(target, 1 << 18);
                target.Flush(true);
                if (target.Length != from.Length) throw new InvalidDataException("The speech model is damaged.");
            }
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    /// <summary>
    /// Vosk (https://github.com/alphacep/vosk-api), called straight from its library, libvosk.so of vosk-android 0.3.75.
    /// That version can't stand two calls at the same time, not even with two recognizers, so everything here has to
    /// happen on one thread: the one of <see cref="OfflineSpeech"/>.
    /// </summary>
    public sealed class VoskEar : IEar
    {
        private static IntPtr _model;
        private static OfflineSpeech _latest;

        /// <summary>
        /// To be called on the main thread, the only one that may ask Unity and Android for the folders, and only after the one
        /// before was disposed of.
        /// </summary>
        public static OfflineSpeech Start()
        {
            var before = _latest;
            string package = Application.dataPath, home;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var folder = activity.Call<AndroidJavaObject>("getNoBackupFilesDir"))   // the model would be too big for Android's backup
                home = folder.Call<string>("getAbsolutePath");
            return _latest = new OfflineSpeech(maths =>
            {
                if (before != null && !before.WaitUntilGone(10000)) throw new InvalidOperationException("the one before is still busy");
                before = null;
                if (_model == IntPtr.Zero)
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    string files = SpeechModelFiles.Unpack(package, "assets/" + SpeechModelFiles.Name + ".zip", home);
                    long unpacked = clock.ElapsedMilliseconds;
                    vosk_set_log_level(-1);
                    _model = vosk_model_new(files);
                    if (_model == IntPtr.Zero) throw new InvalidOperationException("the speech model can't be read");
                    Debug.Log($"[FeelTheMath] Speech model ready: unpacked in {unpacked} ms, loaded in {clock.ElapsedMilliseconds - unpacked} ms");
                }
                return new VoskEar(maths);
            }, () =>
            {
                if (_model != IntPtr.Zero) vosk_model_free(_model);
                _model = IntPtr.Zero;
            });
        }

        private readonly bool _maths;
        private IntPtr _ear;

        private VoskEar(bool maths)
        {
            _maths = maths;
            _ear = maths ? vosk_recognizer_new_grm(_model, OfflineSpeech.Rate, "[\"" + Spelled(SpokenMath.Expected).Replace(",", "\", \"") + "\", \"" + Unknown + "\"]")
                         : vosk_recognizer_new(_model, OfflineSpeech.Rate);
            if (_ear == IntPtr.Zero) throw new InvalidOperationException("the recognizer can't start");
            if (maths) vosk_recognizer_set_endpointer_mode(_ear, 2);   // half as much silence again before an answer is over: who reads out a formula stops to think
        }

        private const string Unknown = "[unk]";   // what it writes for a word that isn't on the list

        /// <summary>Words that it doesn't know, and how to write them with words that it does know.</summary>
        private static readonly (string word, string spelled)[] Missing = { ("cosecant", "co c can't"), ("cotangent", "co tangent"), ("secant", "c can't") };

        private static string Spelled(string text)
        {
            foreach (var (word, spelled) in Missing) text = text.Replace(word, spelled);
            return text;
        }

        public bool Hear(short[] sound, int count)
        {
            int over = vosk_recognizer_accept_waveform_s(_ear, sound, count);
            if (over < 0) throw new InvalidOperationException("the recognizer failed");
            return over > 0;
        }

        public string Phrase() => Words(vosk_recognizer_result(_ear), "text");
        public string SoFar() => Words(vosk_recognizer_partial_result(_ear), "partial");
        public string Rest() => Words(vosk_recognizer_final_result(_ear), "text");

        public void Dispose()
        {
            if (_ear != IntPtr.Zero) vosk_recognizer_free(_ear);
            _ear = IntPtr.Zero;
        }

        private string Words(IntPtr json, string key)
        {
            var found = MiniJson.Parse(Marshal.PtrToStringUTF8(json)) as Dictionary<string, object>;
            string words = found != null && found.TryGetValue(key, out var text) ? text as string ?? "" : "";
            if (!_maths) return words;
            words = string.Join(" ", words.Split(' ').Where(w => w != Unknown)).Replace("co sine", "cosine");
            foreach (var (word, spelled) in Missing) words = words.Replace(spelled, word);
            return words;
        }

        // ReSharper disable InconsistentNaming
        [DllImport("vosk")] private static extern void vosk_set_log_level(int level);
        [DllImport("vosk")] private static extern IntPtr vosk_model_new(string folder);
        [DllImport("vosk")] private static extern void vosk_model_free(IntPtr model);
        [DllImport("vosk")] private static extern IntPtr vosk_recognizer_new(IntPtr model, float rate);
        [DllImport("vosk")] private static extern IntPtr vosk_recognizer_new_grm(IntPtr model, float rate, string phrases);
        [DllImport("vosk")] private static extern void vosk_recognizer_free(IntPtr ear);
        [DllImport("vosk")] private static extern void vosk_recognizer_set_endpointer_mode(IntPtr ear, int mode);
        [DllImport("vosk")] private static extern int vosk_recognizer_accept_waveform_s(IntPtr ear, short[] sound, int count);
        [DllImport("vosk")] private static extern IntPtr vosk_recognizer_result(IntPtr ear);
        [DllImport("vosk")] private static extern IntPtr vosk_recognizer_partial_result(IntPtr ear);
        [DllImport("vosk")] private static extern IntPtr vosk_recognizer_final_result(IntPtr ear);
        // ReSharper restore InconsistentNaming
    }
#endif
}
