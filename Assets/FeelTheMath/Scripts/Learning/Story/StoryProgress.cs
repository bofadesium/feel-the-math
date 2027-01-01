using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning.Story
{
    /// <summary>The three exams of a topic.</summary>
    public enum StoryExam { Choice, Short, Oral }

    /// <summary>What one finished exam changed.</summary>
    public sealed class StoryResult
    {
        public int Right { get; internal set; }
        public int Total { get; internal set; }
        public int Percent => CourseProgress.PercentOf(Right, Total);
        /// <summary>Credits earned with this exam.</summary>
        public int Credits { get; internal set; }
        public int PassesLeft { get; internal set; }
        /// <summary>This exam reached the grade.</summary>
        public bool Passed { get; internal set; }
        /// <summary>It didn't, and that cost a pass.</summary>
        public bool UsedPass { get; internal set; }
        /// <summary>There was no pass left: the topic starts over.</summary>
        public bool StartedOver { get; internal set; }
        /// <summary>It was the last exam missing for the topic, for the course, for the difficulty, or for the whole story.</summary>
        public bool TopicDone { get; internal set; }
        public bool CourseDone { get; internal set; }
        public bool LevelDone { get; internal set; }
        public bool StoryDone { get; internal set; }
    }

    /// <summary>
    /// How far the learner is in the story, and the credits. A topic opens when the one before it is passed, and it is
    /// passed when each of its three exams has reached the grade of its difficulty. A failed exam uses up one of the
    /// topic's passes; when none is left, the next failure starts the topic over: its exams are open again and the
    /// passes are back. Credits and earlier topics always stay.
    /// </summary>
    public sealed class StoryProgress
    {
        private const string Prefix = "story.";
        private static readonly StoryExam[] Exams = { StoryExam.Choice, StoryExam.Short, StoryExam.Oral };
        private readonly IProgressStore _store;

        /// <summary>For testing builds: every topic open.</summary>
        public bool UnlockAll { get; set; }

        public StoryProgress(IProgressStore store) { _store = store ?? throw new ArgumentNullException(nameof(store)); }

        private static string Key(StoryTopic t, string what) => $"{Prefix}{t.Key}.{what}";
        private static string Key(StoryTopic t, StoryExam e, string what) => $"{Prefix}{t.Key}.{e.ToString().ToLowerInvariant()}.{what}";

        // ---------------------------------------------------------------- credits

        public int Credits => _store.GetInt(Prefix + "credits", 0);
        public int HintsBought => _store.GetInt(Prefix + "hints", 0);

        /// <summary>Credits for right answers. Returns how many.</summary>
        public int Earn(int rightAnswers)
        {
            int credits = Math.Max(0, rightAnswers) * StoryRules.CreditsPerAnswer;
            if (credits == 0) return 0;
            _store.SetInt(Prefix + "credits", Credits + credits);
            _store.Save();
            return credits;
        }

        public bool CanBuyHint => Credits >= StoryRules.HintPrice;

        /// <summary>Pays for a hint. Returns false, and takes nothing, when there are too few credits.</summary>
        public bool BuyHint()
        {
            if (!CanBuyHint) return false;
            _store.SetInt(Prefix + "credits", Credits - StoryRules.HintPrice);
            _store.SetInt(Prefix + "hints", HintsBought + 1);
            _store.Save();
            return true;
        }

        // ---------------------------------------------------------------- topics

        public bool IsPassed(StoryTopic t) => _store.GetInt(Key(t, "done"), 0) == 1;
        public bool IsPassed(StoryTopic t, StoryExam e) => _store.GetInt(Key(t, e, "passed"), 0) == 1;
        /// <summary>The best grade so far, or -1 before the first try.</summary>
        public int Best(StoryTopic t, StoryExam e) => _store.GetInt(Key(t, e, "best"), -1);
        public int PassesLeft(StoryTopic t) => Math.Max(0, t.Level.Passes - _store.GetInt(Key(t, "used"), 0));

        public bool IsOpen(StoryTopic t) => UnlockAll || IsOpen(t.Level) && (t.Number == 1 || IsPassed(t.Course.Topics[t.Number - 2]));

        public bool IsOpen(StoryLevel level)
        {
            if (UnlockAll || !StoryRules.LevelsInOrder) return true;
            foreach (var l in StoryBook.Levels)
            {
                if (l == level) return true;
                if (!IsDone(l)) return false;
            }
            return false;
        }

        /// <summary>Counted without making the course's topics, which takes a moment for all nine.</summary>
        public int PassedTopics(StoryCourse c) => Enumerable.Range(1, c.TopicCount).Count(n => _store.GetInt($"{Prefix}{c.Id}.u{n}.done", 0) == 1);
        public int PassedTopics(StoryLevel l) => l.Courses.Sum(PassedTopics);
        public bool IsDone(StoryCourse c) => PassedTopics(c) == c.TopicCount;
        public bool IsDone(StoryLevel l) => l.Courses.All(IsDone);
        public bool IsStoryDone => StoryBook.Levels.All(IsDone);

        /// <summary>The first topic of the course that isn't passed yet, or null.</summary>
        public StoryTopic UpNext(StoryCourse c) => c.Topics.FirstOrDefault(t => !IsPassed(t));

        /// <summary>The course the learner opened last, or null.</summary>
        public StoryCourse Latest
        {
            get
            {
                int i = _store.GetInt(Prefix + "latest", -1);
                return i < 0 ? null : StoryBook.Courses.ElementAtOrDefault(i);
            }
            set { _store.SetInt(Prefix + "latest", StoryBook.Courses.ToList().IndexOf(value)); _store.Save(); }
        }

        /// <summary>Whether the learner has got the practice of a section right, for the marks in the list of sections.</summary>
        public bool HasStudied(StoryTopic t, int section) => (_store.GetInt(Key(t, "read"), 0) >> section & 1) == 1;

        public void MarkStudied(StoryTopic t, int section)
        {
            _store.SetInt(Key(t, "read"), _store.GetInt(Key(t, "read"), 0) | 1 << section);
            _store.Save();
        }

        /// <summary>
        /// Records a finished exam and pays for its right answers. Passing an exam is for good; taking a passed one again
        /// is practice and costs nothing.
        /// </summary>
        /// <param name="paid">Right answers whose credits the learner has already got.</param>
        public StoryResult Record(StoryTopic t, StoryExam exam, int right, int total, int paid = 0)
        {
            var r = new StoryResult { Right = right, Total = total, Passed = total > 0 && right * 100 >= t.Level.Grade * total, Credits = Earn(right - paid) };
            bool examBefore = IsPassed(t, exam), topicBefore = IsPassed(t);
            if (r.Percent > Best(t, exam)) _store.SetInt(Key(t, exam, "best"), r.Percent);
            if (r.Passed) _store.SetInt(Key(t, exam, "passed"), 1);
            else if (!examBefore)
            {
                r.UsedPass = PassesLeft(t) > 0;
                r.StartedOver = !r.UsedPass;
                if (r.UsedPass) _store.SetInt(Key(t, "used"), _store.GetInt(Key(t, "used"), 0) + 1);
                else StartOver(t);
            }
            r.TopicDone = !topicBefore && Exams.All(e => IsPassed(t, e));
            if (r.TopicDone) _store.SetInt(Key(t, "done"), 1);
            _store.Save();
            r.PassesLeft = PassesLeft(t);
            r.CourseDone = r.TopicDone && IsDone(t.Course);
            r.LevelDone = r.CourseDone && IsDone(t.Level);
            r.StoryDone = r.LevelDone && IsStoryDone;
            return r;
        }

        private void StartOver(StoryTopic t)
        {
            foreach (var e in Exams) { _store.SetInt(Key(t, e, "passed"), 0); _store.SetInt(Key(t, e, "best"), -1); }
            _store.SetInt(Key(t, "used"), 0);
            _store.SetInt(Key(t, "read"), 0);
        }

        /// <summary>Forgets the whole story, with its credits.</summary>
        public void Reset()
        {
            foreach (var c in StoryBook.Courses)
            foreach (var t in c.Topics)
            {
                StartOver(t);
                _store.SetInt(Key(t, "done"), 0);
                TutorRecord.Forget(_store, Key(t, "tutor"), t.Unit.Sections.Count);
            }
            foreach (var what in new[] { "credits", "hints", "clock.study", "clock.doodle", "clock.break", "clock.rounds" }) _store.SetInt(Prefix + what, 0);
            _store.SetInt(Prefix + "latest", -1);
            _store.Save();
            _clock = null;
        }

        /// <summary>What the tutor knows about the learner in this topic.</summary>
        public TutorRecord Tutored(StoryTopic t) => new TutorRecord(_store, Key(t, "tutor"), t.Unit.Sections.Count);

        private StudyClock _clock;
        public StudyClock Clock => _clock ??= new StudyClock(_store, Prefix + "clock.");
    }

    /// <summary>
    /// The study clock: 50 minutes at the books, then 10 minutes at the doodle board, and again. It only counts time that
    /// is really spent there, keeps it when the app closes, and never sends anyone anywhere: it says when a break is due.
    /// </summary>
    public sealed class StudyClock
    {
        public const double StudySeconds = StoryRules.StudyMinutes * 60.0, DoodleSeconds = StoryRules.DoodleMinutes * 60.0;
        private const double SaveEvery = 10, ShortLook = 60;

        private readonly IProgressStore _store;
        private readonly string _prefix;
        private double _studied, _doodled, _unsaved;

        public StudyClock(IProgressStore store, string prefix)
        {
            _store = store; _prefix = prefix;
            _studied = Math.Min(StudySeconds, store.GetInt(prefix + "study", 0));
            _doodled = Math.Min(DoodleSeconds, store.GetInt(prefix + "doodle", 0));
            OnBreak = store.GetInt(prefix + "break", 0) == 1;
            Rounds = store.GetInt(prefix + "rounds", 0);
        }

        public bool OnBreak { get; private set; }
        /// <summary>How many breaks the learner has finished.</summary>
        public int Rounds { get; private set; }
        public double StudyLeft => Math.Max(0, StudySeconds - _studied);
        public double DoodleLeft => Math.Max(0, DoodleSeconds - _doodled);
        /// <summary>The 50 minutes are over: time to doodle, once the learner is done with the page they are on.</summary>
        public bool BreakDue => !OnBreak && StudyLeft <= 0;
        /// <summary>The 10 minutes are over, too.</summary>
        public bool BreakOver => OnBreak && DoodleLeft <= 0;

        /// <summary>Time at the books. A long gap, such as a headset that was put down, counts one second.</summary>
        public void Study(double seconds)
        {
            if (OnBreak) return;
            _studied = Math.Min(StudySeconds, _studied + Count(seconds));
            SaveNowAndThen();
        }

        /// <summary>Time at the doodle board.</summary>
        public void Doodle(double seconds)
        {
            if (!OnBreak) return;
            _doodled = Math.Min(DoodleSeconds, _doodled + Count(seconds));
            SaveNowAndThen();
        }

        private double Count(double seconds)
        {
            seconds = Math.Max(0, Math.Min(1, seconds));
            _unsaved += seconds;
            return seconds;
        }

        private void SaveNowAndThen() { if (_unsaved >= SaveEvery) Save(); }

        /// <summary>To the doodle board, which is allowed before the 50 minutes are over, too.</summary>
        public void StartBreak()
        {
            if (OnBreak) return;
            OnBreak = true;
            _doodled = 0;
            Save();
        }

        /// <summary>Back to the books: a new round of 50 minutes begins. After no more than a look at the doodle board, the old one goes on.</summary>
        public void EndBreak()
        {
            if (!OnBreak) return;
            if (BreakOver) Rounds++;
            OnBreak = false;
            if (StudyLeft <= 0 || _doodled >= ShortLook) _studied = 0;
            _doodled = 0;
            Save();
        }

        public void Save()
        {
            _unsaved = 0;
            _store.SetInt(_prefix + "study", (int)_studied);
            _store.SetInt(_prefix + "doodle", (int)_doodled);
            _store.SetInt(_prefix + "break", OnBreak ? 1 : 0);
            _store.SetInt(_prefix + "rounds", Rounds);
            _store.Save();
        }

        /// <summary>"42:07" for 2527 seconds. A second that has begun counts as a whole one.</summary>
        public static string Text(double seconds)
        {
            int s = (int)Math.Ceiling(Math.Max(0, seconds) - 1e-9);
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
