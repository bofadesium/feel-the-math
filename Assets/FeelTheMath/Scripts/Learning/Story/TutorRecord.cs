using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning.Story
{
    /// <summary>How far one skill is, and the evidence since its level last changed.</summary>
    public sealed class TutorSkill
    {
        /// <summary>The words for the levels 0 to 5.</summary>
        public static readonly IReadOnlyList<string> Names = new[] { "new", "heard of it", "can follow", "with some help", "on your own", "could teach it" };
        public const int Top = 5;

        public int Level { get; internal set; }
        /// <summary>Right answers since the level changed: without help, and after a narrower question or a hint.</summary>
        internal int Own, Helped;
        /// <summary>One of them came from memory (not right after the answer was explained), and one of them was typed.</summary>
        internal bool Recalled, Typed;
        /// <summary>The learner kept a right answer when the tutor doubted it.</summary>
        public bool Defended { get; internal set; }
        /// <summary>How often the tutor had to explain the answer.</summary>
        public int Missed { get; internal set; }

        internal void Clear() { Own = Helped = 0; Recalled = Typed = false; }

        internal int Packed
        {
            get => Level | Math.Min(Own, 3) << 3 | Math.Min(Helped, 3) << 5 | (Recalled ? 1 : 0) << 7 | (Typed ? 1 : 0) << 8 | (Defended ? 1 : 0) << 9 | Math.Min(Missed, 255) << 10;
            set
            {
                Level = Math.Min(Top, value & 7); Own = value >> 3 & 3; Helped = value >> 5 & 3;
                Recalled = (value >> 7 & 1) == 1; Typed = (value >> 8 & 1) == 1; Defended = (value >> 9 & 1) == 1; Missed = value >> 10 & 255;
            }
        }
    }

    public enum TutorPace { Normal, Easier, Harder }

    /// <summary>The skill map of a topic, saved after every answer: the learner can leave at any time and go on from there.</summary>
    public sealed class TutorRecord
    {
        public const int UsualGoal = 4;

        private readonly IProgressStore _store;
        private readonly string _key;

        public IReadOnlyList<TutorSkill> Skills { get; }
        /// <summary>The first questions, which find out where to start, are done.</summary>
        public bool Placed { get; internal set; }
        /// <summary>The final questions are passed.</summary>
        public bool Passed { get; internal set; }
        /// <summary>The level every skill has to reach: 4, or 5 for those who want to be able to teach it.</summary>
        public int Goal { get; internal set; } = UsualGoal;
        public TutorPace Pace { get; internal set; }
        /// <summary>The skill the tutor is working on.</summary>
        public int Focus { get; internal set; }

        internal TutorRecord(IProgressStore store, string key, int skills)
        {
            _store = store; _key = key;
            Skills = Enumerable.Range(0, skills).Select(i => new TutorSkill { Packed = store.GetInt($"{key}.s{i}", 0) }).ToArray();
            int v = store.GetInt(key, 0);
            Placed = (v & 1) == 1; Passed = (v >> 1 & 1) == 1;
            if ((v >> 2 & 1) == 1) Goal = TutorSkill.Top;
            Pace = (TutorPace)Math.Min(2, v >> 3 & 3);
            Focus = Math.Min(skills - 1, v >> 5 & 15);
        }

        internal void Save()
        {
            for (int i = 0; i < Skills.Count; i++) _store.SetInt($"{_key}.s{i}", Skills[i].Packed);
            _store.SetInt(_key, (Placed ? 1 : 0) | (Passed ? 1 : 0) << 1 | (Goal == TutorSkill.Top ? 1 : 0) << 2 | (int)Pace << 3 | Focus << 5);
            _store.Save();
        }

        internal static void Forget(IProgressStore store, string key, int skills)
        {
            store.SetInt(key, 0);
            for (int i = 0; i < skills; i++) store.SetInt($"{key}.s{i}", 0);
        }

        /// <summary>All levels together, as a share of the highest.</summary>
        public int Percent => CourseProgress.PercentOf(Skills.Sum(s => s.Level), Skills.Count * TutorSkill.Top);
        /// <summary>Every skill is at the goal: time for the final questions.</summary>
        public bool Ready => Placed && Skills.All(s => s.Level >= Goal);
    }
}
