using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;
using FeelTheMath.Lessons.Story;
using NUnit.Framework;
using UnityEngine;

namespace FeelTheMath.Tests
{
    /// <summary>The lesson with Professor Quill on the screen: text stays in place, and the whole way is played through its buttons.</summary>
    public partial class ScreenTests
    {
        private TutorSession Session => Get<TutorSession>(Page, "_session");
        private string PartOfPage => Get<object>(Page, "_part").ToString();

        /// <summary>Answers the question on the board, and a doubt that follows.</summary>
        private void AnswerQuill(bool right)
        {
            var q = Session.Question;
            if (q.IsTyped) Call(Page, "Typed", right ? q.CorrectText : "123456789"); else Call(Page, "Picked", right ? 0 : 1);
            if (PartOfPage == "Doubt") Call(Page, "Decide", true);
        }

        private void ToPage(string part, Action<string> step)
        {
            for (int i = 0; PartOfPage != part; i++) { Assert.Less(i, 400, $"never got to {part}"); step(PartOfPage); }
        }

        private void PlaceWithQuill(StoryTopic topic, bool right)
        {
            Go(() => StoryMode.Learn(topic));
            PressButton("Teach me properly");
            while (PartOfPage == "Question") if (right) AnswerQuill(true); else PressButton("I don't know");
        }

        [Test]
        public void QuillTeachesATopicToTheEnd() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var topic = Of("stats").Topics[0];
            Go(() => StoryMode.Show(topic));
            Press("Learn with Quill");
            Assert.IsTrue(Reads("teach you this properly"), "nobody is quizzed without asking");
            PressButton("Teach me properly");
            Assert.IsTrue(Reads("Question 1 of 5"));
            Assert.IsFalse(Reads("Skill map"), "there is none yet");
            while (PartOfPage == "Question") AnswerQuill(true);
            Assert.IsTrue(Reads("where to start") && Reads("Skill map"));
            Assert.AreEqual(50, Story.Credits);
            Next2();
            Assert.AreEqual("Map", PartOfPage);

            PressButton("2. Spread");
            Assert.AreEqual(1, Session.Record.Focus, "the learner may choose");
            PressButton("Pace: normal");
            Assert.AreEqual(TutorPace.Easier, Session.Record.Pace);
            PressButton("Go on");
            ToPage("Map", part => { if (part == "Question") AnswerQuill(true); else Next2(); });
            Assert.IsTrue(Session.Record.Ready && Reads("Now the final: 6 questions"));

            // Whoever leaves finds everything as it was.
            Back();
            Assert.IsTrue(Reads("Go on. Skill map: 80%."));
            Press("Learn with Quill");
            PressButton("Final questions");
            Assert.IsTrue(Page.LocksNavigation);
            while (PartOfPage == "Question") AnswerQuill(true);
            Assert.IsTrue(Reads("100%") && Reads("Passed!") && Page.Completed);
            Assert.IsFalse(Page.LocksNavigation);
            Press("To the exams >");
            Assert.IsInstanceOf<TopicDeskStep>(Page);
            Assert.IsTrue(Reads("Final passed. Skill map: 80%."));
            Assert.IsFalse(Story.IsPassed(topic), "the three exams are still to come");

            void Next2() => Call(Page, "OnNextPressed");
        });

        [Test]
        public void AWrongAnswerGetsASimplerQuestionAndNotTheSolution() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var topic = Of("stats").Topics[0];
            PlaceWithQuill(topic, true);
            Session.SetPace(TutorPace.Harder);
            Page.OnNextPressed();
            Page.OnNextPressed();
            var q = Session.Question;
            Assert.IsTrue(q.IsTyped);
            Call(Page, "Typed", "3 + (");
            Assert.AreSame(q, Session.Question, "a typo is no try");
            Call(Page, "Typed", "123456789");
            Assert.IsTrue(Reads("a simpler one first"));
            Assert.AreNotSame(q, Session.Question);
            Call(Page, "Picked", 1);
            Assert.IsTrue(Reads("One step closer"));
            Page.OnNextPressed();
            Assert.AreSame(q, Session.Question);
            Call(Page, "Typed", "123456789");
            Assert.IsTrue(Reads("Fill the gaps"));
            Assert.IsFalse(Reads("Answer: "));
            Call(Page, "Typed", "123456789");
            Assert.IsTrue(Reads("This is how it goes") && Reads("Answer: " + q.CorrectText));
            Page.OnNextPressed();
            Assert.IsTrue(Reads("from another side"));
            PressButton("Just tell me");
            Assert.IsTrue(Reads("This is how it goes"));
        });

        [Test]
        public void ForTheFiveTheLearnerExplainsItToTheClass() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var topic = Of("stats").Topics[0];
            PlaceWithQuill(topic, true);
            Page.OnNextPressed();
            PressButton("Goal: 4, on your own");
            Page.OnNextPressed();
            for (int i = 0; !(PartOfPage == "Map" && Session.ReadyToTeach); i++) { Assert.Less(i, 200); if (PartOfPage == "Question") AnswerQuill(true); else Page.OnNextPressed(); }
            int skill = Session.Record.Focus;
            Teach("");
            Assert.IsTrue(Reads("Some of it was missing"));
            Assert.AreEqual(4, Session.Skills[skill].Level);
            Page.OnNextPressed();
            for (int i = 0; !(PartOfPage == "Map" && Session.ReadyToTeach); i++) { Assert.Less(i, 200); if (PartOfPage == "Question") AnswerQuill(true); else Page.OnNextPressed(); }
            Assert.AreEqual(skill, Session.Record.Focus);
            Teach(null);
            Assert.IsTrue(Reads("Every idea came across"));
            Assert.AreEqual(5, Session.Skills[skill].Level);

            void Teach(string say)
            {
                Press("To the class");
                Assert.IsInstanceOf<VerbalExamStep>(Page);
                Assert.That(Mathf.DeltaAngle(_ctx.Stage.eulerAngles.y, 180), Is.EqualTo(0).Within(0.1f), "the learner faces the class");
                int passes = Story.PassesLeft(topic);
                var exam = Get<OralExam>(Page, "_exam");
                while (!exam.Finished) { Say(Page, say ?? string.Join(". ", exam.Prompt.Ideas.Select(i => i.Idea))); Call(Page, "Answered"); }
                Press("Back to Quill >");
                Assert.That(Mathf.DeltaAngle(_ctx.Stage.eulerAngles.y, 0), Is.EqualTo(0).Within(0.1f), "back at the board");
                Assert.AreEqual(passes, Story.PassesLeft(topic), "this is no exam");
            }
        });

        /// <summary>Every page of the tutor with every question it can ask, in every topic.</summary>
        [Test, Timeout(900000)]
        public void TextStaysInPlaceInEveryLessonWithQuill() => ForgetfulTutor(() =>
        {
            BuildRoom();
            foreach (var topic in AllTopics)
            {
                See($"{topic.Key}, Quill says hello", () => StoryMode.Learn(topic));
                PlaceWithQuill(topic, false);
                Check($"{topic.Key}, placed");
                Page.OnNextPressed();
                Check($"{topic.Key}, the skill map at the start");
                var s = Session;
                for (int i = 0; i < topic.Unit.Sections.Count; i++)
                {
                    s.FocusOn(i);
                    Call(Page, "NextQuestion");
                    Check($"{topic.Key}, the idea of skill {i + 1}");
                    foreach (var q in topic.Unit.Sections[i].AllQuestions)
                    {
                        string at = q.Id + " with Quill";
                        s.Next();
                        SetProperty(s, "Section", i);
                        SetProperty(s, "Question", q);
                        SetProperty(s, "Hint", q.IsTyped ? StoryHints.For(q) : null);
                        Call(Page, "Ask", "Back to the question from before.");
                        Check(at);
                        if (q.IsTyped) Call(Page, "Typed", q.CorrectText);
                        else
                        {
                            foreach (int wrong in Enumerable.Range(1, q.Choices.Count - 1))
                            {
                                SetProperty(s, "Mine", wrong);
                                SetProperty(s, "Other", 0);
                                Call(Page, "Doubt");
                                Check($"{at}, doubt {wrong}");
                            }
                            Set(Page, "_stepRight", false);
                            Call(Page, "After", TutorTurn.BackToIt);
                            Check(at + ", as a step back");
                            Set(Page, "_heard", "You said: " + q.Choices.OrderByDescending(c => c.Length).First());
                            SetProperty(s, "LevelBefore", 1);
                            SetProperty(s, "Credits", 10);
                            SetProperty(s, "Ask", TutorAsk.Review);
                            Call(Page, "After", TutorTurn.Right);
                        }
                        Check(at + ", answered");
                    }
                }
                foreach (var skill in s.Skills) { SetProperty(skill, "Level", 4); SetProperty(skill, "Missed", 3); }
                Call(Page, "ShowMap");
                Check($"{topic.Key}, the skill map, all at 4");
                foreach (bool right in new[] { false, true })
                {
                    Call(Page, "Final");
                    while (PartOfPage == "Question") { Check($"{topic.Key}, final question {s.Number}"); AnswerQuill(right); }
                    Check($"{topic.Key}, the final, right: {right}");
                }
                See($"{topic.Key}, the desk after the tutor", () => StoryMode.Show(topic));
                // What the class missed, at its longest.
                foreach (int i in Enumerable.Range(0, topic.Unit.Sections.Count))
                {
                    var prompt = SkillTalk.For(topic, i);
                    See($"{topic.Key}, back from the class with nothing said about {i + 1}", () => StoryMode.Learn(topic,
                        $"Some of it was missing:\n\n{string.Join("\n", prompt.Ideas.Select(x => "- " + x.Idea))}\n\nAnswer another question about \"{topic.Unit.Sections[i].Title}\", and then explain it once more."));
                }
            }
            NoProblems();
        });

        /// <summary>The two pages on which the student model says most: a 4 it holds back, and the map when one skill more was not enough.</summary>
        [Test, Timeout(900000)]
        public void TextStaysInPlaceWhereTheStudentModelSaysMost() => ForgetfulTutor(() =>
        {
            BuildRoom();
            foreach (var topic in AllTopics)
            {
                // ForgetfulTutor leaves Calculus 1 without a model, so the session gets a learner of its own here.
                var json = Resources.Load<TextAsset>(Tutor.ModelResourceFor(topic.Course.Id));
                var learner = new Learner(new StudentModel(json.text));
                PlaceWithQuill(topic, false);
                var s = Session;
                Set(s, "_model", learner);
                for (int i = 0; i < topic.Unit.Sections.Count; i++)
                    foreach (var q in topic.Unit.Sections[i].AllQuestions)
                    {
                        s.Next();
                        SetProperty(s, "Section", i);
                        SetProperty(s, "Question", q);
                        SetProperty(s, "Ask", TutorAsk.Review);
                        SetProperty(s, "LevelBefore", 3);
                        SetProperty(s, "Credits", 10);
                        SetProperty(s, "Held", true);
                        Set(Page, "_heard", q.IsTyped ? "" : "You said: " + q.Choices.OrderByDescending(c => c.Length).First());
                        Set(Page, "_modelBefore", 0.55);
                        Set(Page, "_modelAfter", 0.58);
                        Call(Page, "After", TutorTurn.Right);
                        Assert.IsTrue(Written("and a 4 takes"), q.Id);
                        Check($"{q.Id}, a 4 held back");
                    }
                foreach (var skill in s.Skills) { SetProperty(skill, "Level", 4); SetProperty(skill, "Missed", 3); }
                // The longest name is the most text. A chance of 2 before can't rise, and an estimate of 0 can't help but rise.
                int longest = Enumerable.Range(0, s.Skills.Count).OrderByDescending(i => topic.Unit.Sections[i].Title.Length).First();
                SetProperty(s, "OnceMore", longest);
                SetProperty(s, "EstimateBefore", 0.0);
                Set(s, "_chanceBefore", 2.0);
                Call(Page, "ShowMap");
                Assert.IsTrue(s.OneSkillWasNotEnough);
                Assert.IsTrue(Written("your chance is about the same"), topic.Key);
                Check($"{topic.Key}, the map when one skill was not enough");
            }
            NoProblems();
        });

        private bool Written(string words) => _ctx.Board.Root.GetComponentsInChildren<TextMesh>().Concat(_ctx.Panel.Root.GetComponentsInChildren<TextMesh>())
            .Any(t => t.text.Replace("\n", " ").Contains(words));

        private static void SetProperty(object o, string name, object value) => o.GetType().GetProperty(name, Hidden).SetValue(o, value);
    }
}
