using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;
using NUnit.Framework;

namespace FeelTheMath.Tests.EditMode
{
    /// <summary>
    /// The words of story mode: the scenes, the terms, and the questions of the verbal exam. The exam listens for key
    /// ideas by their words, so these tests check that it hears a good answer, and that it doesn't hear one in the
    /// question itself or in "I don't know".
    /// </summary>
    [TestFixtureSource(nameof(CourseIds))]
    public class StoryTalkTests
    {
        private static IEnumerable<string> CourseIds => StoryBook.Courses.Select(c => c.Id);

        private readonly StoryCourse _course;
        public StoryTalkTests(string id) { _course = StoryBook.Courses.First(c => c.Id == id); }

        private static IEnumerable<OralPrompt> Prompts(StoryTopic t) =>
            t.Talk.Prompts.Concat(t.Talk.Terms.Select(w => new OralPrompt(OralKind.Term, w.AsQuestion, w.Ideas.ToArray())));

        private static void NoProblems(List<string> problems) => Assert.IsEmpty(problems, string.Join("\n", problems));

        [Test]
        public void EveryTopicHasEnoughToSay()
        {
            var problems = new List<string>();
            Assert.AreEqual(_course.TopicCount, _course.Topics.Count, "topics of " + _course.Title);
            foreach (var t in _course.Topics)
            {
                var talk = t.Talk;
                if (talk.Scene.Length < 120 || talk.Scene.Length > 330) problems.Add($"{t.Key}: the scene has {talk.Scene.Length} letters");
                if (talk.Terms.Count < 8) problems.Add($"{t.Key}: only {talk.Terms.Count} words");
                if (talk.Terms.Select(w => w.Word).Distinct().Count() != talk.Terms.Count) problems.Add($"{t.Key}: the same word twice");
                if (talk.Terms.Any(w => w.Ideas.Count != 2)) problems.Add($"{t.Key}: a word without its two ideas");
                if (talk.Prompts.Count(p => p.Kind == OralKind.Concept) < 2) problems.Add($"{t.Key}: too few concepts");
                if (talk.Prompts.Count(p => p.Kind == OralKind.Application) < 2) problems.Add($"{t.Key}: too few applications");
                foreach (var p in talk.Prompts)
                    if (p.Ideas.Count != (p.Kind == OralKind.Concept ? 4 : 3)) problems.Add($"{t.Key}: {p.Ideas.Count} ideas for \"{p.Question}\"");
                int choice = t.Unit.Sections.Sum(s => s.Pool.Count(q => !q.IsTyped)) + talk.Extra.Count;
                if (choice < StoryRules.ExamQuestions - StoryExams.TermsInChoice + 2) problems.Add($"{t.Key}: only {choice} multiple-choice questions");
                int typed = t.Unit.Sections.Sum(s => s.Pool.Count(q => q.IsTyped)) + t.Unit.ExamPool.Count;
                if (typed < StoryRules.ExamQuestions + 2) problems.Add($"{t.Key}: only {typed} typed questions");
            }
            NoProblems(problems);
        }

        /// <summary>The questions that story mode adds to a course must be new, with four different answers.</summary>
        [Test]
        public void ExtraQuestionsAreNew()
        {
            var problems = new List<string>();
            var known = new HashSet<string>(_course.Topics.SelectMany(t => t.Unit.Sections.SelectMany(s => s.Practice.Concat(s.Pool)).Concat(t.Unit.ExamPool)).Select(q => q.Prompt));
            foreach (var t in _course.Topics)
            foreach (var q in t.Talk.Extra)
            {
                if (!known.Add(q.Prompt)) problems.Add($"{t.Key}: \"{q.Prompt}\" is there already");
                if (q.IsTyped || q.Choices.Count != 4 || q.Choices.Distinct().Count() != 4) problems.Add($"{t.Key}: \"{q.Prompt}\" needs four different choices");
                if (string.IsNullOrEmpty(q.Explanation)) problems.Add($"{t.Key}: \"{q.Prompt}\" has no explanation");
            }
            NoProblems(problems);
        }

        [Test]
        public void EveryIdeaIsHeardInItsOwnWords()
        {
            var problems = new List<string>();
            foreach (var t in _course.Topics)
            foreach (var p in Prompts(t))
            foreach (var i in p.Ideas)
                if (!i.HeardIn(i.Idea)) problems.Add($"{t.Key}: \"{i.Idea}\"");
            NoProblems(problems);
        }

        [Test]
        public void TheMeaningOfAWordHasBothIdeas()
        {
            var problems = new List<string>();
            foreach (var t in _course.Topics)
            foreach (var w in t.Talk.Terms)
            foreach (var i in w.Ideas)
                if (!i.HeardIn(w.Meaning)) problems.Add($"{t.Key}: \"{i.Idea}\" is missing in \"{w.Meaning}\"");
            NoProblems(problems);
        }

        [Test]
        public void AQuestionIsNoAnswer()
        {
            var problems = new List<string>();
            foreach (var t in _course.Topics)
            foreach (var p in Prompts(t))
            {
                foreach (var i in p.Ideas)
                    if (i.HeardIn(p.Question)) problems.Add($"{t.Key}: \"{p.Question}\" already says \"{i.Idea}\"");
                // Whoever repeats what the class asks gets nothing for it, and nothing for what comes later.
                for (int asked = 0; asked < p.Ideas.Count; asked++)
                for (int i = asked; i < p.Ideas.Count; i++)
                    if (p.Ideas[i].HeardIn(p.Ideas[asked].Ask, i == asked)) problems.Add($"{t.Key}: \"{p.Ideas[asked].Ask}\" already says \"{p.Ideas[i].Idea}\"");
            }
            NoProblems(problems);
        }

        [Test]
        public void NotKnowingIsNoAnswer()
        {
            var problems = new List<string>();
            foreach (var said in new[] { "I don't know", "um, no idea", "I'm not sure", "I have no clue, sorry", "I can't remember", "can you say that again please", "well, it's a math thing", "I don't really know, we had that last week" })
            foreach (var t in _course.Topics)
            foreach (var p in Prompts(t))
            foreach (var i in p.Ideas)
                if (i.HeardIn(said, asked: true)) problems.Add($"{t.Key}: \"{said}\" counts as \"{i.Idea}\"");
            NoProblems(problems);
        }

        [Test]
        public void AHintHasGapsAndStillSaysSomething()
        {
            var problems = new List<string>();
            foreach (var t in _course.Topics)
            foreach (var p in Prompts(t))
            foreach (var i in p.Ideas)
            {
                var words = i.WithGaps.Split(' ');
                int gaps = words.Count(w => w.StartsWith("____", StringComparison.Ordinal));
                if (gaps == 0 || gaps * 10 > words.Length * 6) problems.Add($"{t.Key}: \"{i.WithGaps}\"");
            }
            NoProblems(problems);
        }

        [Test]
        public void AWordIsNotExplainedByAnotherOne()
        {
            var problems = new List<string>();
            foreach (var t in _course.Topics)
            foreach (var w in t.Talk.Terms)
            foreach (var other in t.Talk.Terms)
                if (other != w && other.Ideas.All(i => i.HeardIn(w.Meaning))) problems.Add($"{t.Key}: \"{w.Meaning}\" would explain \"{other.Word}\", too");
            NoProblems(problems);
        }

        [Test]
        public void AMeaningDoesNotGiveItsWordAway()
        {
            var problems = new List<string>();
            foreach (var t in _course.Topics)
            foreach (var w in t.Talk.Terms)
                if (w.Meaning.IndexOf(w.Word, StringComparison.OrdinalIgnoreCase) >= 0) problems.Add($"{t.Key}: \"{w.Word}\" is in \"{w.Meaning}\"");
            NoProblems(problems);
        }
    }
}
