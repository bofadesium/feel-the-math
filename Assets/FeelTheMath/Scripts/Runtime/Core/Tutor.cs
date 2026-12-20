using System;
using FeelTheMath.Learning;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// The trained student model, running on the headset. Every graded first answer in the course (practice, quizzes,
    /// unit tests, the exam, smart practice) is passed to <see cref="RecordAnswer"/>; the model updates its estimate
    /// of what the learner knows, and the answers are saved with PlayerPrefs so the estimate survives a restart.
    /// Nothing leaves the device. If the model file is missing the app works as before, without the estimates.
    /// </summary>
    public static class Tutor
    {
        /// <summary>The model file in Resources (Assets/FeelTheMath/Resources/StudentModel/calc1-student-model.json).</summary>
        public const string ModelResource = "StudentModel/calc1-student-model";
        private const string HistoryKey = "FeelTheMath.calc1.answers";

        private static Learner _learner;
        private static bool _loaded;

        /// <summary>The learner as the model sees them, or null when the model could not be loaded.</summary>
        public static Learner Learner
        {
            get
            {
                if (!_loaded) Load();
                return _learner;
            }
        }

        public static bool Available => Learner != null;

        /// <summary>Raised after each recorded answer, with the skill estimate before and after it.</summary>
        public static event Action<Question, bool, double, double> Recorded;

        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        private static void Load()
        {
            _loaded = true;
            try
            {
                var asset = Resources.Load<TextAsset>(ModelResource);
                if (asset == null) { Debug.LogWarning($"[FeelTheMath] Student model not found at Resources/{ModelResource}; running without it."); return; }
                var model = new StudentModel(asset.text);
                _learner = new Learner(model);
                _learner.Load(PlayerPrefs.GetString(HistoryKey, ""));
                Debug.Log($"[FeelTheMath] Student model loaded: {model.Skills.Count} skills, {model.Hidden} hidden units, {_learner.Answers.Count} saved answers replayed.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[FeelTheMath] Student model failed to load, running without it: {e.Message}");
                _learner = null;
            }
        }

        /// <summary>
        /// Records a graded first answer. Questions the model was not trained on (no skill key, or another course
        /// such as Calculus 2) are ignored.
        /// </summary>
        public static void RecordAnswer(Question q, bool correct, AnswerSource kind)
        {
            if (q == null || string.IsNullOrEmpty(q.SkillKey) || Learner == null || !_learner.Model.KnowsSkill(q.SkillKey)) return;
            var (before, after) = _learner.Record(q, correct, Now, kind);
            PlayerPrefs.SetString(HistoryKey, _learner.Save());
            PlayerPrefs.Save();
            Debug.Log($"[FeelTheMath] Model: {q.Id} {(correct ? "right" : "wrong")} ({kind}), {q.SkillKey} {before:P0} -> {after:P0}");
            Recorded?.Invoke(q, correct, before, after);
        }

        /// <summary>Forgets every saved answer (with Reset progress).</summary>
        public static void Reset()
        {
            PlayerPrefs.DeleteKey(HistoryKey);
            PlayerPrefs.Save();
            Learner?.Clear();
            Debug.Log("[FeelTheMath] Model history cleared");
        }

        /// <summary>Does the trained model cover this course? (It was trained on Calculus 1 only.)</summary>
        public static bool Covers(string courseId) => Learner != null && _learner.Model.KnowsSkill(Unit.SectionSkillKey(1, 0, courseId));

        /// <summary>Has the learner answered anything in this unit of the course yet?</summary>
        public static bool HasAnswersIn(int unit, string courseId = Unit.CourseKey)
        {
            if (Learner == null) return false;
            string prefix = $"{courseId}.u{unit}.";
            foreach (var a in _learner.Answers) if (a.SkillKey != null && a.SkillKey.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
