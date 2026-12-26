using System;
using FeelTheMath.Learning;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// The model that listens to explanations, running on the headset like the student model (see <see cref="Tutor"/>).
    /// It is loaded the first time it is needed. Without its file the lesson that uses it says so; the rest of the app
    /// works as before.
    /// </summary>
    public static class Explainer
    {
        /// <summary>The model file in Resources (Assets/FeelTheMath/Resources/ExplainModel/calc1-explain-model.json).</summary>
        public const string ModelResource = "ExplainModel/calc1-explain-model";

        private static ExplainModel _model;
        private static bool _loaded;

        /// <summary>The model, or null when it could not be loaded.</summary>
        public static ExplainModel Model
        {
            get
            {
                if (!_loaded) Load();
                return _model;
            }
        }

        private static void Load()
        {
            _loaded = true;
            try
            {
                var asset = Resources.Load<TextAsset>(ModelResource);
                if (asset == null) { Debug.LogWarning($"[FeelTheMath] Explanation model not found at Resources/{ModelResource}"); return; }
                _model = new ExplainModel(asset.text);
                Debug.Log($"[FeelTheMath] Explanation model loaded: {_model.Concepts.Count} concepts, {_model.Words.Count} words");
            }
            catch (Exception e) { Debug.LogError($"[FeelTheMath] Explanation model failed to load: {e.Message}"); }
        }
    }
}
