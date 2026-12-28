using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning
{
    /// <summary>
    /// One question. Multiple choice when <see cref="Choices"/> is set (the first choice is the right one; the
    /// app shuffles them), typed or spoken when <see cref="Answer"/> is set.
    /// </summary>
    public sealed class Question
    {
        public string Prompt { get; }
        public IReadOnlyList<string> Choices { get; }
        public AnswerKey Answer { get; }
        /// <summary>Shown after answering: why the answer is what it is.</summary>
        public string Explanation { get; }
        /// <summary>Shown after a wrong try in practice, without giving the answer away.</summary>
        public string Hint { get; private set; }

        public int Unit { get; internal set; }
        public string Skill { get; internal set; }
        /// <summary>0-based section of <see cref="Unit"/> this question belongs to, or -1 for a course-challenge question.</summary>
        public int SectionIndex { get; internal set; } = -1;
        /// <summary>
        /// Stable id of the skill this question practises, as the student model knows it: "calc1.u2.s3" for a
        /// section, "calc1.u2.exam" for a course-challenge question. Set when the unit is built.
        /// </summary>
        public string SkillKey { get; internal set; }
        /// <summary>Stable id of the question: its skill key, then "p" (practice), "q" (quiz and test pool) or "x" (exam), and its index.</summary>
        public string Id { get; internal set; }

        /// <summary>Optional independent computation of the answer, checked by the unit tests.</summary>
        public Func<double> VerifyValue { get; private set; }
        /// <summary>Optional independent computation of an expression answer in one variable, checked by the unit tests.</summary>
        public Func<double, double> VerifyFunction { get; private set; }
        /// <summary>The same for an answer in x and y.</summary>
        public Func<double, double, double> VerifySurface { get; private set; }

        private Question(string prompt, IReadOnlyList<string> choices, AnswerKey answer, string explanation)
        {
            Prompt = prompt; Choices = choices; Answer = answer; Explanation = explanation;
        }

        public bool IsTyped => Answer != null;
        public string CorrectText => IsTyped ? Answer.Display : Choices[0];

        public static Question Choice(string prompt, string explanation, string correct, params string[] wrong)
        {
            var all = new List<string> { correct };
            all.AddRange(wrong);
            return new Question(prompt, all, null, explanation);
        }

        public static Question Typed(string prompt, AnswerKey answer, string explanation) => new Question(prompt, null, answer, explanation);

        public Question WithHint(string hint) { Hint = hint; return this; }
        public Question Verify(Func<double> value) { VerifyValue = value; return this; }
        public Question Verify(Func<double, double> function) { VerifyFunction = function; return this; }
        public Question Verify(Func<double, double, double> function) { VerifySurface = function; return this; }

        /// <summary>Checks a typed or spoken answer. Multiple-choice questions are graded by the choice index instead.</summary>
        public AnswerResult Check(string text) => IsTyped ? Answer.Check(text) : AnswerResult.Unreadable("This is a multiple-choice question.");
    }

    /// <summary>Short builders so the course content reads like a worksheet.</summary>
    public static class Q
    {
        public static Question Choose(string prompt, string explanation, string correct, params string[] wrong) =>
            Question.Choice(prompt, explanation, correct, wrong);

        /// <summary>A number answer, written exactly: "1/4", "8pi", "e - 1".</summary>
        public static Question Num(string prompt, string exact, string explanation) =>
            Question.Typed(prompt, AnswerKey.Number(exact), explanation);

        /// <summary>An expression answer such as a derivative.</summary>
        public static Question Expr(string prompt, string expected, string explanation) =>
            Question.Typed(prompt, AnswerKey.Expression(expected), explanation);

        /// <summary>An antiderivative: any answer that differs by a constant counts.</summary>
        public static Question Anti(string prompt, string expected, string explanation) =>
            Question.Typed(prompt, AnswerKey.Expression(expected, upToConstant: true), explanation);

        /// <summary>Several numbers in any order.</summary>
        public static Question List(string prompt, string explanation, params string[] exact) =>
            Question.Typed(prompt, AnswerKey.NumberList(exact), explanation);

        /// <summary>DNE, infinity or negative infinity.</summary>
        public static Question Word(string prompt, AnswerWord word, string explanation) =>
            Question.Typed(prompt, AnswerKey.Keyword(word), explanation);
    }

    /// <summary>One lesson inside a unit: an idea, a worked example, practice, and questions for quizzes and tests.</summary>
    public sealed class Section
    {
        public string Title { get; }
        /// <summary>The skills this section covers, as listed on the unit overview.</summary>
        public IReadOnlyList<string> Skills { get; }
        public string Idea { get; }
        public string Example { get; }
        /// <summary>Practice right after the idea. Each must be answered correctly to continue.</summary>
        public IReadOnlyList<Question> Practice { get; }
        /// <summary>Questions for the quizzes and the unit test.</summary>
        public IReadOnlyList<Question> Pool { get; }

        public Section(string title, string[] skills, string idea, string example, Question[] practice, Question[] pool)
        {
            Title = title; Skills = skills; Idea = idea; Example = example; Practice = practice; Pool = pool;
        }

        public IEnumerable<Question> AllQuestions => Practice.Concat(Pool);
    }

    public sealed class Unit
    {
        public int Number { get; }
        public string Title { get; }
        /// <summary>Fits on a menu button.</summary>
        public string ShortTitle { get; }
        public string Summary { get; }
        public IReadOnlyList<Section> Sections { get; }
        /// <summary>A quiz follows each of these sections (0-based).</summary>
        public IReadOnlyList<int> QuizAfter { get; }
        /// <summary>Typed questions for the course challenge (final exam).</summary>
        public IReadOnlyList<Question> ExamPool { get; }

        public const int MinUnitTestLength = 8, MinQuizLength = 3;

        /// <summary>
        /// The course id the skill keys start with, set by <see cref="Course"/> when the unit joins a course
        /// ("precalc", "calc1", "calc2"), so two courses' Unit 1 never share a skill key.
        /// </summary>
        public string CourseKey { get; private set; } = Calc1Key;
        /// <summary>The course the trained student model knows, and the one a unit counts to until it joins another.</summary>
        public const string Calc1Key = "calc1";
        public static string SectionSkillKey(int unit, int section, string course = Calc1Key) => $"{course}.u{unit}.s{section}";
        public static string ExamSkillKey(int unit, string course = Calc1Key) => $"{course}.u{unit}.exam";
        public string SectionKey(int section) => SectionSkillKey(Number, section, CourseKey);

        public Unit(int number, string title, string shortTitle, string summary, int[] quizAfter, Section[] sections, Question[] examPool)
        {
            Number = number; Title = title; ShortTitle = shortTitle; Summary = summary; QuizAfter = quizAfter; Sections = sections; ExamPool = examPool;
            for (int i = 0; i < sections.Length; i++)
                foreach (var q in sections[i].AllQuestions) { q.Unit = number; q.Skill = sections[i].Title; q.SectionIndex = i; }
            foreach (var q in examPool) { q.Unit = number; q.Skill ??= "Course challenge"; q.SectionIndex = -1; }
            AssignKeys(Calc1Key);
        }

        /// <summary>Gives every question its skill key and stable id under a course, such as "precalc.u1.s2.q0".</summary>
        internal void AssignKeys(string course)
        {
            CourseKey = course;
            for (int i = 0; i < Sections.Count; i++)
            {
                var s = Sections[i];
                foreach (var q in s.AllQuestions) q.SkillKey = SectionKey(i);
                for (int k = 0; k < s.Practice.Count; k++) s.Practice[k].Id = $"{s.Practice[k].SkillKey}.p{k}";
                for (int k = 0; k < s.Pool.Count; k++) s.Pool[k].Id = $"{s.Pool[k].SkillKey}.q{k}";
            }
            for (int k = 0; k < ExamPool.Count; k++)
            {
                var q = ExamPool[k];
                q.SkillKey = ExamSkillKey(Number, course); q.Id = $"{q.SkillKey}.x{k}";
            }
        }

        public IEnumerable<Question> AllQuestions => Sections.SelectMany(s => s.AllQuestions).Concat(ExamPool);

        /// <summary>The sections a quiz covers: those after the previous quiz, up to and including its own.</summary>
        public (int first, int last) QuizRange(int quizIndex)
        {
            int first = quizIndex == 0 ? 0 : QuizAfter[quizIndex - 1] + 1;
            return (first, QuizAfter[quizIndex]);
        }

        /// <summary>One question from each covered section, topped up to <see cref="MinQuizLength"/>. A retake passes the questions it had before.</summary>
        public List<Question> DrawQuiz(int quizIndex, Random rng, ICollection<Question> before = null)
        {
            var (first, last) = QuizRange(quizIndex);
            return Draw(Enumerable.Range(first, last - first + 1).Select(i => Sections[i]).ToList(), MinQuizLength, rng, before);
        }

        /// <summary>One question from every section, so the test covers the whole unit, topped up to 8.</summary>
        public List<Question> DrawUnitTest(Random rng, ICollection<Question> before = null) => Draw(Sections.ToList(), MinUnitTestLength, rng, before);

        private static List<Question> Draw(List<Section> sections, int minimum, Random rng, ICollection<Question> before)
        {
            var picked = new List<Question>();
            foreach (var s in sections) picked.AddRange(Shuffle(s.Pool, rng, before).Take(1));
            var spare = Shuffle(sections.SelectMany(s => s.Pool).Where(q => !picked.Contains(q)), rng, before).ToList();
            for (int i = 0; picked.Count < minimum && i < spare.Count; i++) picked.Add(spare[i]);
            return picked;
        }

        /// <summary>Random order, but the questions of the attempt before come last: a retake repeats one only when it runs out of others.</summary>
        internal static IEnumerable<Question> Shuffle(IEnumerable<Question> pool, Random rng, ICollection<Question> before) =>
            pool.OrderBy(q => before != null && before.Contains(q)).ThenBy(_ => rng.Next());
    }

    public sealed class Course
    {
        public string Id { get; }
        public string Title { get; }
        public IReadOnlyList<Unit> Units { get; }

        public const int ExamQuestionsPerUnit = 3;
        /// <summary>Exam time limit in minutes.</summary>
        public const int ExamMinutes = 45;

        public Course(string id, string title, Unit[] units)
        {
            Id = id; Title = title; Units = units;
            // Skill keys and question ids carry the course id, so Calculus 2's "u1.s0" is not Calculus 1's.
            foreach (var u in units) u.AssignKeys(id);
        }

        public Unit Unit(int number) => Units[number - 1];

        /// <summary>The course challenge: typed questions from every unit, in unit order.</summary>
        public List<Question> DrawExam(Random rng, int perUnit = ExamQuestionsPerUnit, ICollection<Question> before = null)
        {
            var list = new List<Question>();
            foreach (var u in Units)
                list.AddRange(Learning.Unit.Shuffle(u.ExamPool, rng, before).Take(perUnit));
            return list;
        }

        public IEnumerable<Question> AllQuestions => Units.SelectMany(u => u.AllQuestions);
    }
}
