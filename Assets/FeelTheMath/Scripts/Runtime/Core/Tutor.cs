using System;
using System.Collections.Generic;
using FeelTheMath.Learning;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// The trained student model, running on the headset. Every graded first answer in the course (practice, quizzes,
    /// unit tests, the exam, smart practice) is passed to <see cref="RecordAnswer"/>, and every key idea of an explanation
    /// to the class to <see cref="RecordExplanation"/>; the model updates its estimate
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
        // The models of other courses (story mode, where Professor Quill reads them), by course id; null where there is none.
        private static readonly Dictionary<string, Learner> _others = new Dictionary<string, Learner>();

        /// <summary>The model file in Resources for a course: Calculus 1's, or StudentModel/&lt;id&gt;-student-model.</summary>
        public static string ModelResourceFor(string courseId) => courseId == Unit.Calc1Key ? ModelResource : $"StudentModel/{courseId}-student-model";
        private static string HistoryKeyFor(string courseId) => courseId == Unit.Calc1Key ? HistoryKey : $"FeelTheMath.{courseId}.answers";

        /// <summary>The learner as the model of this course sees them, or null when the course has no model.</summary>
        public static Learner For(string courseId)
        {
            if (courseId == null) return null;
            if (courseId == Unit.Calc1Key) return Learner;
            if (_others.TryGetValue(courseId, out var l)) return l;
            l = LoadModel(ModelResourceFor(courseId), HistoryKeyFor(courseId), quiet: true);
            _others[courseId] = l;
            return l;
        }

        private static string CourseOf(string skillKey)
        {
            int dot = skillKey.IndexOf('.');
            return dot > 0 ? skillKey.Substring(0, dot) : skillKey;
        }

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
            _learner = LoadModel(ModelResource, HistoryKey, quiet: false);
        }

        private static Learner LoadModel(string resource, string historyKey, bool quiet)
        {
            try
            {
                var asset = Resources.Load<TextAsset>(resource);
                if (asset == null)
                {
                    if (!quiet) Debug.LogWarning($"[FeelTheMath] Student model not found at Resources/{resource}; running without it.");
                    return null;
                }
                var model = new StudentModel(asset.text);
                var learner = new Learner(model);
                learner.Load(PlayerPrefs.GetString(historyKey, ""));
                Debug.Log($"[FeelTheMath] Student model {resource} loaded: {model.Skills.Count} skills, {model.Hidden} hidden units, {learner.Answers.Count} saved answers replayed.");
                return learner;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FeelTheMath] Student model {resource} failed to load, running without it: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Records a graded answer with the model of its course. Questions no model was trained on (no skill key, or a
        /// course without a model) are ignored.
        /// </summary>
        public static void RecordAnswer(Question q, bool correct, AnswerSource kind)
        {
            if (q == null || string.IsNullOrEmpty(q.SkillKey)) return;
            string course = CourseOf(q.SkillKey);
            var learner = For(course);
            if (learner == null || !learner.Model.KnowsSkill(q.SkillKey)) return;
            var (before, after) = Record(learner, HistoryKeyFor(course), new AnswerRecord(q.SkillKey, q.Id, correct, !q.IsTyped, Now, kind));
            Recorded?.Invoke(q, correct, before, after);
        }

        /// <summary>
        /// Records key ideas (and misunderstandings) of an explanation to the class. An idea that only came from a ready
        /// sentence counts like a multiple-choice answer, own words like a typed one.
        /// </summary>
        public static void RecordExplanation(ExplainConcept concept, IReadOnlyCollection<Explanation.Answer> answers, Func<Explanation.Answer, bool> fromReadySentence)
        {
            if (answers.Count == 0 || Learner == null || !_learner.Model.KnowsSkill(concept.SkillKey)) return;
            foreach (var a in answers) Record(_learner, HistoryKey, new AnswerRecord(concept.SkillKey, $"explain.{concept.Id}.{a.Point.Id}", a.Correct, fromReadySentence(a), Now, a.Kind), save: false);
            Save(_learner, HistoryKey);
        }

        private static void Save(Learner learner, string historyKey)
        {
            PlayerPrefs.SetString(historyKey, learner.Save());
            PlayerPrefs.Save();
        }

        private static (double before, double after) Record(Learner learner, string historyKey, AnswerRecord a, bool save = true)
        {
            var (before, after) = learner.Record(a);
            if (save) Save(learner, historyKey);
            Debug.Log($"[FeelTheMath] Model: {a.QuestionId} {(a.Correct ? "right" : "wrong")} ({a.Kind}), {a.SkillKey} {before:P0} -> {after:P0}");
            return (before, after);
        }

        /// <summary>Forgets every saved answer (with Reset progress).</summary>
        public static void Reset()
        {
            PlayerPrefs.DeleteKey(HistoryKey);
            PlayerPrefs.Save();
            Learner?.Clear();
            Debug.Log("[FeelTheMath] Model history cleared");
        }

        /// <summary>Forgets every saved answer of one course's model.</summary>
        public static void Reset(string courseId)
        {
            if (courseId == Unit.Calc1Key) { Reset(); return; }
            PlayerPrefs.DeleteKey(HistoryKeyFor(courseId));
            PlayerPrefs.Save();
            if (_others.TryGetValue(courseId, out var l)) l?.Clear();
        }

        /// <summary>Does a trained model cover this course? (Calculus 1's, and those of story mode that have one.)</summary>
        public static bool Covers(string courseId) => For(courseId)?.Model.KnowsSkill(Unit.SectionSkillKey(1, 0, courseId)) == true;

        /// <summary>Has the learner answered anything in this unit of a course yet?</summary>
        public static bool HasAnswersIn(string courseId, int unit)
        {
            var learner = For(courseId);
            if (learner == null) return false;
            string prefix = $"{courseId}.u{unit}.";
            foreach (var a in learner.Answers) if (a.SkillKey != null && a.SkillKey.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
