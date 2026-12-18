using System;
using System.Collections.Generic;

namespace FeelTheMath.Learning
{
    /// <summary>Where progress is saved. The app uses PlayerPrefs; tests use a dictionary.</summary>
    public interface IProgressStore
    {
        int GetInt(string key, int fallback);
        void SetInt(string key, int value);
        void Save();
    }

    public sealed class MemoryProgressStore : IProgressStore
    {
        private readonly Dictionary<string, int> _values = new Dictionary<string, int>();
        public int GetInt(string key, int fallback) => _values.TryGetValue(key, out var v) ? v : fallback;
        public void SetInt(string key, int value) => _values[key] = value;
        public void Save() { }
    }

    public enum UnitStatus { Locked, NotStarted, InProgress, Mastered }

    /// <summary>What one finished unit test or exam changed.</summary>
    public readonly struct AttemptResult
    {
        public readonly int Correct, Total, Percent;
        public readonly bool Passed, NewBest, UnlockedNext;
        public AttemptResult(int correct, int total, bool passed, bool newBest, bool unlockedNext)
        {
            Correct = correct; Total = total; Percent = CourseProgress.PercentOf(correct, total);
            Passed = passed; NewBest = newBest; UnlockedNext = unlockedNext;
        }
    }

    /// <summary>
    /// Mastery-based progression. Unit 1 is open; every later unit unlocks only when the unit before it is
    /// mastered, which means scoring at least <see cref="MasteryPercent"/>% on its unit test. The course challenge
    /// (final exam) unlocks when all units are mastered. Best scores are kept.
    /// </summary>
    public sealed class CourseProgress
    {
        public const int MasteryPercent = 80;
        public const int ExamPassPercent = 70;

        private readonly IProgressStore _store;
        private readonly string _prefix;
        public int UnitCount { get; }

        /// <summary>For testing builds: every unit and the exam open regardless of mastery.</summary>
        public bool UnlockAll { get; set; }

        public CourseProgress(IProgressStore store, string courseId, int unitCount)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _prefix = courseId + ".";
            UnitCount = unitCount;
        }

        public static int PercentOf(int correct, int total) => total <= 0 ? 0 : (int)Math.Floor(100.0 * correct / total + 1e-9);

        public static bool MeetsMastery(int correct, int total) => total > 0 && correct * 100 >= MasteryPercent * total;

        private string Key(int unit, string what) => $"{_prefix}unit{unit}.{what}";

        private void CheckUnit(int unit)
        {
            if (unit < 1 || unit > UnitCount) throw new ArgumentOutOfRangeException(nameof(unit), $"Unit {unit} is not in 1..{UnitCount}.");
        }

        public bool IsMastered(int unit) { CheckUnit(unit); return _store.GetInt(Key(unit, "mastered"), 0) == 1; }

        public bool IsUnlocked(int unit)
        {
            CheckUnit(unit);
            return UnlockAll || unit == 1 || IsMastered(unit - 1);
        }

        /// <summary>Best unit-test percentage, or -1 if never taken.</summary>
        public int BestTestPercent(int unit) { CheckUnit(unit); return _store.GetInt(Key(unit, "best"), -1); }

        public UnitStatus Status(int unit)
        {
            if (!IsUnlocked(unit)) return UnitStatus.Locked;
            if (IsMastered(unit)) return UnitStatus.Mastered;
            return _store.GetInt(Key(unit, "started"), 0) == 1 || BestTestPercent(unit) >= 0 ? UnitStatus.InProgress : UnitStatus.NotStarted;
        }

        public void MarkStarted(int unit)
        {
            CheckUnit(unit);
            if (!IsUnlocked(unit)) return;
            _store.SetInt(Key(unit, "started"), 1);
            _store.Save();
        }

        /// <summary>Records a finished unit test. Mastery, once earned, is kept even if a later attempt scores lower.</summary>
        public AttemptResult RecordUnitTest(int unit, int correct, int total)
        {
            CheckUnit(unit);
            if (!IsUnlocked(unit)) return new AttemptResult(correct, total, false, false, false);
            int pct = PercentOf(correct, total);
            int best = BestTestPercent(unit);
            bool newBest = pct > best;
            if (newBest) _store.SetInt(Key(unit, "best"), pct);
            bool passed = MeetsMastery(correct, total);
            bool wasMastered = IsMastered(unit);
            if (passed) _store.SetInt(Key(unit, "mastered"), 1);
            _store.SetInt(Key(unit, "started"), 1);
            _store.Save();
            bool unlockedNext = passed && !wasMastered && unit < UnitCount;
            return new AttemptResult(correct, total, passed, newBest, unlockedNext);
        }

        public int MasteredCount
        {
            get
            {
                int n = 0;
                for (int u = 1; u <= UnitCount; u++) if (IsMastered(u)) n++;
                return n;
            }
        }

        /// <summary>The first unit that is unlocked but not mastered, or 0 when everything is mastered.</summary>
        public int UpNext
        {
            get
            {
                for (int u = 1; u <= UnitCount; u++) if (!IsMastered(u)) return IsUnlocked(u) ? u : 0;
                return 0;
            }
        }

        public bool IsExamUnlocked => UnlockAll || MasteredCount == UnitCount;

        /// <summary>Best exam percentage, or -1 if never taken.</summary>
        public int BestExamPercent => _store.GetInt(_prefix + "exam.best", -1);

        public AttemptResult RecordExam(int correct, int total)
        {
            if (!IsExamUnlocked) return new AttemptResult(correct, total, false, false, false);
            int pct = PercentOf(correct, total);
            bool newBest = pct > BestExamPercent;
            if (newBest) _store.SetInt(_prefix + "exam.best", pct);
            _store.Save();
            return new AttemptResult(correct, total, pct >= ExamPassPercent, newBest, false);
        }

        /// <summary>Forgets all progress for this course.</summary>
        public void Reset()
        {
            for (int u = 1; u <= UnitCount; u++)
            {
                _store.SetInt(Key(u, "mastered"), 0);
                _store.SetInt(Key(u, "best"), -1);
                _store.SetInt(Key(u, "started"), 0);
            }
            _store.SetInt(_prefix + "exam.best", -1);
            _store.Save();
        }
    }
}
