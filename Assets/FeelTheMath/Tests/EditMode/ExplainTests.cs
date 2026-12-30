using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>The model that listens to explanations matches its Python original, and an explanation is graded by the rules.</summary>
    public class ExplainTests
    {
        private static string Resource(string name)
        {
            // Works from the Unity project (Assets/...) and from Tools~/MathsTests/bin/... in the plain .NET run.
            foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
                for (string dir = start; dir != null; dir = Path.GetDirectoryName(dir))
                {
                    string p = Path.Combine(dir, "Assets", "FeelTheMath", "Resources", name);
                    if (File.Exists(p)) return File.ReadAllText(p);
                }
            throw new FileNotFoundException(name);
        }

        private static string _json;
        private static string Json => _json ??= Resource(Path.Combine("ExplainModel", "calc1-explain-model.json"));
        private static ExplainModel _model;
        private static ExplainModel Model => _model ??= new ExplainModel(Json);

        // ---------------------------------------------------------------- the model

        /// <summary>The verbal exam sells a hint about these ideas, too, so it must not give the whole sentence away.</summary>
        [Test]
        public void AHintAboutATrainedIdeaHasGaps()
        {
            foreach (var concept in Model.Concepts)
            foreach (var idea in new TrainedPrompt(Model, concept).Ideas)
            {
                var words = idea.WithGaps.Split(' ');
                int gaps = words.Count(w => w.StartsWith("____", StringComparison.Ordinal));
                Assert.That(gaps * 10, Is.InRange(1, words.Length * 6), $"{concept.Id}: {idea.WithGaps}");
            }
        }

        [Test]
        public void ItHearsExactlyWhatThePythonOriginalHears()
        {
            // train.py stores some of the handwritten explanations with what explain.py made of them.
            var golden = (List<object>)((Dictionary<string, object>)MiniJson.Parse(Json))["golden"];
            Assert.Greater(golden.Count, 5);
            foreach (Dictionary<string, object> g in golden)
            {
                var concept = Model.Concept((string)g["concept"]);
                string text = (string)g["text"];
                var heard = Model.Hear(concept, text, (string)g["asked"]);
                var sure = (Dictionary<string, object>)g["sure"];
                var words = (Dictionary<string, object>)g["words"];
                for (int i = 0; i < heard.Length; i++)
                {
                    string id = concept.Points[i].Id;
                    Assert.AreEqual((double)sure[id], heard[i].Sure, 1e-4, $"{concept.Id}.{id} in \"{text}\"");
                    Assert.AreEqual((string)words[id], ExplainModel.Quote(text, heard[i]), $"{concept.Id}.{id} in \"{text}\"");
                    if (concept.Points[i].IsMistake) Assert.AreEqual((double)sure[id + "!"] >= 0.5, heard[i].Denied, $"not {concept.Id}.{id} in \"{text}\"");
                }
            }
        }

        /// <summary>The class prefers plain words, but the way a textbook says it is right, too.</summary>
        [TestCase("chain", "You take the derivative of the outside times the derivative of the inside.", "multiply")]
        [TestCase("chain", "It is how you find the derivative of a composite function.", "nested")]
        [TestCase("usub", "You set u equal to the inside function and replace dx with du.", "rename convert")]
        [TestCase("implicit", "You differentiate both sides with respect to x and solve for dy/dx.", "bothsides solve")]
        [TestCase("extrema", "Set the derivative equal to zero and solve, then check the endpoints.", "flat ends")]
        [TestCase("limit", "It's the number f(x) approaches as x approaches c.", "approach")]
        [TestCase("chain", "It's one of the differentiation rules.", "")]
        public void ItHearsTheTextbookToo(string id, string text, string ideas)
        {
            var concept = Model.Concept(id);
            var heard = Model.Hear(concept, text, concept.Question);
            var said = concept.Points.Where((p, i) => heard[i].Yes).Select(p => p.Id).ToList();
            foreach (var idea in ideas.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) CollectionAssert.Contains(said, idea);
            if (ideas.Length == 0) Assert.IsEmpty(said);
            Assert.IsFalse(concept.Mistakes.Any(m => said.Contains(m.Id)));
        }

        // The right-hand sides are what explain.py's clean() returns.
        [TestCase("It's how FAST you're going right now", "it is how fast you are going right now", "0 0 1 2 3 3 4 5 6")]
        [TestCase("you can\u2019t divide by zero, cannot!", "you can not divide by zero can not", "0 1 1 2 3 4 5 5")]
        [TestCase("2.9, 2.99, 2.999 gets to 3", "# # # gets to three", "0 1 2 3 4 5")]
        [TestCase("dx/dt=2x+1", "d x over dt equals two x plus one", "0 0 0 0 0 0 0 0 0")]
        [TestCase("50% of x\u00b2", "# percent of x squared", "0 0 1 2 2")]
        [TestCase("1,000 slices...12 of them, 13 too", "# slices twelve of them # too", "0 1 1 2 3 4 5")]
        [TestCase("don't dont DON'T", "do not do not do not", "0 0 1 1 2 2")]
        [TestCase("the car's speed and it's limit", "the car speed and it is limit", "0 1 2 3 4 4 5")]
        [TestCase("'cause it's \"flat\" there", "because it is flat there", "0 1 1 2 3")]
        [TestCase("caf\u00e9 \u221e \ud83d\ude42 ok", "caf infinity okay", "0 1 3")]
        [TestCase("a  b\tc\nd", "a b c d", "0 1 2 3")]
        [TestCase("...", "", "")]
        [TestCase("", "", "")]
        public void ItReadsWordsTheWayThePythonOriginalDoes(string text, string words, string source)
        {
            var w = new List<string>();
            var s = new List<int>();
            ExplainModel.Clean(text, w, s);
            Assert.AreEqual(words, string.Join(" ", w));
            Assert.AreEqual(source, string.Join(" ", s));
        }

        [Test]
        public void EveryReadySentenceMakesItsOwnPoint()
        {
            var missed = new List<string>();
            foreach (var c in Model.Concepts)
                for (int i = 0; i < c.Points.Count; i++)
                    if (!Model.Hear(c, c.Points[i].Card, c.Question)[i].Yes) missed.Add($"{c.Id}.{c.Points[i].Id}");
            CollectionAssert.IsEmpty(missed, "someone who types a ready sentence makes its point");
        }

        [Test]
        public void SmallTalkMakesNoPoint()
        {
            foreach (var c in Model.Concepts)
                foreach (string text in new[] { "", "um", "hello everyone", "okay so let me think about this for a second", "I have no idea, sorry", c.Question })
                {
                    var heard = Model.Hear(c, text, c.Question);
                    for (int i = 0; i < heard.Length; i++) Assert.IsFalse(heard[i].Yes, $"{c.Id}.{c.Points[i].Id} in \"{text}\"");
                }
        }

        [Test]
        public void WhatTheSourceSaysClosesTheGapItIsFor()
        {
            var missed = new List<string>();
            foreach (var c in Model.Concepts)
                foreach (var p in c.Points)
                {
                    var talk = new Explanation(c);
                    var heard = Model.Hear(c, p.Review, p.Ask);
                    if (p.IsMistake) talk.Finish(p.Card, talk.HeardFromCards(new[] { p.Card }, p.Card));
                    bool closes = p.IsMistake ? talk.PutRight(talk.Points.Single(q => q.Info == p), heard) : heard[c.Points.ToList().IndexOf(p)].Yes;
                    if (!closes) missed.Add($"{c.Id}.{p.Id}");
                }
            CollectionAssert.IsEmpty(missed, "saying what the board says is an answer");
        }

        [Test]
        public void TheQuestionReadBackIsNoAnswer()
        {
            var invented = new List<string>();
            foreach (var c in Model.Concepts)
                foreach (var p in c.Points)
                {
                    var heard = Model.Hear(c, p.Ask + " Hmm, I don't know", p.Ask);
                    for (int i = 0; i < heard.Length; i++) if (heard[i].Denied || heard[i].Yes && !c.Points[i].IsMistake) invented.Add($"{c.Id}.{c.Points[i].Id} in the question about {p.Id}");
                }
            CollectionAssert.IsEmpty(invented);
        }

        // The right-hand sides are what explain.py's says_no() returns.
        [TestCase("no, it can go on up after", true)]
        [TestCase("Um, nope: the numbers change too", true)]
        [TestCase("no, you don't have to", true)]
        [TestCase("no, only 30", true)]
        [TestCase("I don't think so, it keeps on climbing", true)]
        [TestCase("know it can go up after", true)]
        [TestCase("no", false)]
        [TestCase("no, that's wrong", false)]
        [TestCase("no I don't think that's right", false)]
        [TestCase("no idea, you pick one", false)]
        [TestCase("no matter which piece", false)]
        [TestCase("yes, it can't go past it", false)]
        [TestCase("you have together no rate", false)]
        [TestCase("", false)]
        public void ANoNeedsAReason(string text, bool expected)
        {
            var words = new List<string> { "is", "every", "flat", "bit", "the", "summit" };
            ExplainModel.Clean(text, words, new List<int>());
            Assert.AreEqual(expected, ExplainModel.SaysNo(words, 6));
        }

        /// <summary>To "Is every flat bit the summit?" it is enough to say no and why, even where the network can't follow the reason.</summary>
        [Test]
        public void ANoToAQuestionAboutAMixUpPutsItRight()
        {
            const string answer = "nope, my granny lives on a flat bit halfway";
            foreach (var c in Model.Concepts)
                foreach (var p in c.Mistakes)
                {
                    int i = c.Points.ToList().IndexOf(p);
                    var heard = Model.Hear(c, answer, p.Ask);
                    if (p.AnsweredByNo && !heard[i].Yes) Assert.IsTrue(heard[i].Denied, $"{c.Id}.{p.Id}");
                    Assert.IsFalse(Model.Hear(c, answer, c.Question)[i].Denied, $"{c.Id}.{p.Id}: nobody asked about it");
                    Assert.IsFalse(Model.Hear(c, "yes, " + answer.Substring(6), p.Ask)[i].Denied, $"{c.Id}.{p.Id}: that is a yes");
                    if (p.AnsweredByNo) Assert.IsFalse(Model.Hear(c, "no " + p.Card, p.Ask)[i].Denied, $"{c.Id}.{p.Id}: that is the mix-up again");
                }
            Assert.AreEqual(12, Model.Concepts.Sum(c => c.Mistakes.Count(p => p.AnsweredByNo)), "the other questions ask what, why or which");
        }

        /// <summary>A mix-up says that something can't be, and the answer that it can: only one little word is different.</summary>
        [TestCase("No, it can go past it.", true)]
        [TestCase("It can go past it.", true)]
        [TestCase("The graph can cross it.", true)]
        [TestCase("It can never go past it.", false)]
        [TestCase("No, it can never go past it.", false)]
        [TestCase("It is not the highest value.", true)]
        [TestCase("Yes, it can't go past it.", false)]
        public void ANotMakesTheDifference(string text, bool right)
        {
            var limit = Model.Concept("limit");
            int i = limit.Points.ToList().FindIndex(p => p.Id == "boundary");
            var heard = Model.Hear(limit, text, limit.Points[i].Ask);
            Assert.AreEqual(right, heard[i].Denied);
            Assert.AreEqual(!right, heard[i].Yes);
        }

        [Test]
        public void EveryConceptHasWhatTheLessonNeeds()
        {
            var student = new StudentModel(Resource(Path.Combine("StudentModel", "calc1-student-model.json")));
            foreach (var c in Model.Concepts)
            {
                Assert.IsTrue(student.KnowsSkill(c.SkillKey), c.SkillKey);
                Assert.AreEqual(4, c.Ideas.Count(), c.Id);
                foreach (var p in c.Points)
                {
                    Assert.IsNotEmpty(p.Ask); Assert.IsNotEmpty(p.Review); Assert.IsNotEmpty(p.Card);
                    if (p.IsMistake) Assert.IsFalse(c.Point(p.Fix).IsMistake, $"{c.Id}.{p.Id} is put right by an idea");
                }
            }
        }

        // ---------------------------------------------------------------- the rules

        private static readonly ExplainConcept Derivative = Model.Concept("derivative");   // instant, slope, shrink, settle; average and amount are mix-ups

        private static Heard[] Hear(params string[] ids) => Derivative.Points.Select(p => new Heard(ids.Contains(p.Id) ? 0.9 : 0.1, 0, 1)).ToArray();

        private static string Log(IEnumerable<Explanation.Answer> answers) =>
            string.Join(", ", answers.Select(a => $"{a.Point.Id} {(a.Correct ? "right" : "wrong")}{(a.Kind == AnswerSource.ExplainAgain ? " again" : "")}"));

        private static string Reply(Explanation talk, params string[] ids)
        {
            var answers = new List<Explanation.Answer>();
            talk.Reply("some words", Hear(ids), answers);
            return Log(answers);
        }

        [Test]
        public void IdeasThatComeAcrossAreRightAnswers()
        {
            var talk = new Explanation(Derivative);
            Assert.AreEqual("instant right, slope right, shrink right, settle right", Log(talk.Finish("some words", Hear("instant", "slope", "shrink", "settle"))));
            Assert.IsNull(talk.Asked);
            Assert.IsTrue(talk.Complete);
            Assert.IsTrue(talk.Ideas.All(i => i.State == IdeaState.OnTheirOwn));
            Assert.AreEqual("", Log(talk.End()));
        }

        [Test]
        public void TheFirstAnswerToAQuestionCounts()
        {
            var talk = new Explanation(Derivative);
            Assert.AreEqual("instant right, shrink right", Log(talk.Finish("some words", Hear("instant", "shrink"))));
            Assert.AreEqual("slope", talk.Asked.Info.Id);
            Assert.AreEqual("slope wrong", Reply(talk));
            Assert.AreEqual("", Reply(talk), "missing it again adds nothing");
            Assert.AreEqual("slope right again", Reply(talk, "slope"), "putting it another way closes the gap");
            Assert.AreEqual(IdeaState.WhenAsked, talk.Points.Single(p => p.Info.Id == "slope").State);
            Assert.AreEqual("settle right", Reply(talk, "settle"));
            Assert.IsTrue(talk.Complete);
        }

        [Test]
        public void GoingBackToTheSourceMeansItWasAGap()
        {
            var talk = new Explanation(Derivative);
            talk.Finish("some words", Hear("instant"));
            Assert.AreEqual("slope wrong", Log(talk.Review()));
            Assert.AreEqual("slope wrong again", Reply(talk), "not even right after reading it");
            Assert.AreEqual("", Reply(talk));
            Assert.AreEqual("", Log(talk.Review()), "it already counted as a gap");
            Assert.AreEqual("slope right again", Reply(talk, "slope"));
            Assert.AreEqual(IdeaState.AfterReview, talk.Points.Single(p => p.Info.Id == "slope").State);
            Assert.IsFalse(talk.Reviewed, "the next question starts afresh");
            Assert.AreEqual("shrink", talk.Asked.Info.Id);
        }

        [Test]
        public void StoppingLeavesTheGapOpen()
        {
            var talk = new Explanation(Derivative);
            Assert.AreEqual("", Log(talk.End()), "nothing was explained yet");
            talk.Finish("some words", Hear("instant"));
            Assert.AreEqual("slope wrong", Log(talk.End()), "nobody asked about the others");
            Assert.AreEqual("", Log(talk.End()));
            Assert.IsFalse(talk.Complete);
        }

        [Test]
        public void AMixUpComesFirstAndIsPutRightByTheIdeaBehindIt()
        {
            var talk = new Explanation(Derivative);
            Assert.AreEqual("slope right, average wrong", Log(talk.Finish("some words", Hear("slope", "average"))));
            Assert.AreEqual("average", talk.Asked.Info.Id, "before the ideas that are missing");
            Assert.AreEqual("", Reply(talk, "average"), "the same mix-up again");
            Assert.AreEqual("instant right, average right again", Reply(talk, "instant", "average"), "whoever puts it right may name it, too");
            Assert.IsTrue(talk.Mistakes.Single().Cleared);
            Assert.AreEqual("shrink", talk.Asked.Info.Id);
            Assert.AreEqual("amount wrong, shrink right", Reply(talk, "shrink", "amount"));
            Assert.AreEqual("amount", talk.Asked.Info.Id, "a new mix-up is asked about at once");
            Assert.IsFalse(talk.Complete);
        }

        [Test]
        public void SayingThatItIsNotSoIsAnAnswer()
        {
            var talk = new Explanation(Derivative);
            talk.Finish("some words", Hear("average"));
            var no = Derivative.Points.Select(p => new Heard(0.1, 0, 1, denied: p.Id == "average")).ToArray();
            var answers = new List<Explanation.Answer>();
            Assert.IsTrue(talk.Reply("some words", no, answers));
            Assert.AreEqual("average right again", Log(answers));
            Assert.AreEqual("instant", talk.Asked.Info.Id, "that idea is still missing");
        }

        [Test]
        public void NamingAMixUpIsNotHavingIt()
        {
            // "It is not the average speed, it is the speed right now": the class makes sure, and only that answer counts.
            var talk = new Explanation(Derivative);
            Assert.AreEqual("instant right", Log(talk.Finish("some words", Hear("instant", "average"))));
            Assert.AreEqual("average", talk.Asked.Info.Id);
            Assert.AreEqual("average right", Reply(talk, "instant"));
            CollectionAssert.IsEmpty(talk.Mistakes);

            talk = new Explanation(Derivative);
            talk.Finish("some words", Hear("instant", "average"));
            Assert.AreEqual("average wrong", Reply(talk, "average"));
            Assert.AreEqual("average", talk.Mistakes.Single().Info.Id);

            // Whoever stops at that question had no mix-up, and nothing is left open.
            talk = new Explanation(Derivative);
            talk.Finish("some words", Hear("instant", "slope", "shrink", "settle", "average"));
            Assert.AreEqual("average", talk.Asked.Info.Id);
            Assert.AreEqual("", Log(talk.End()));
            CollectionAssert.IsEmpty(talk.Mistakes);
            Assert.IsTrue(talk.Complete);

            // The same for whoever stops before anybody could ask about it.
            talk = new Explanation(Derivative);
            talk.Finish("some words", Hear("instant", "slope", "shrink", "settle", "average"));
            Assert.IsFalse(talk.Complete);
            talk.DropNamed();
            Assert.IsTrue(talk.Complete);
            Assert.AreEqual(Verdict.Understood, talk.Conclude(0.9));
        }

        [Test]
        public void TheVerdictSaysNoMoreThanTheClassHeard()
        {
            var talk = new Explanation(Derivative);
            Assert.IsFalse(talk.Started);
            Assert.AreEqual(Verdict.NotYet, talk.Conclude(0.95), "nothing was explained");
            talk.Finish("some words", Hear("instant", "slope", "shrink"));
            Assert.IsTrue(talk.Started);
            Assert.AreEqual(Verdict.Almost, talk.Conclude(0.95), "one idea is missing");
            Assert.AreEqual(Verdict.NotYet, talk.Conclude(0.3));
            Reply(talk, "settle");
            Assert.AreEqual(Verdict.Understood, talk.Conclude(0.95));
            Assert.AreEqual(Verdict.Almost, talk.Conclude(0.6), "the student model has the last word");
        }

        [Test]
        public void TheClassMovesOnFromAnswersItCannotFollow()
        {
            var talk = new Explanation(Derivative);
            talk.Finish("some words", Hear("instant", "shrink"));
            for (int i = 0; i < Explanation.MaxTries; i++)
            {
                Assert.AreEqual("slope", talk.Asked.Info.Id);
                Assert.AreEqual(i == 0 ? "slope wrong" : "", Reply(talk));
            }
            Assert.IsTrue(talk.Points.Single(p => p.Info.Id == "slope").PassedOver);
            Assert.AreEqual("settle", talk.Asked.Info.Id);
            Assert.AreEqual("slope right again, settle wrong", Reply(talk, "slope"), "it can still come across later");
            talk.Review();
            for (int i = 0; i < Explanation.MaxTries; i++) { Assert.IsNotNull(talk.Asked); Reply(talk); }
            Assert.IsNull(talk.Asked, "no questions left");
            Assert.IsFalse(talk.Complete, "but one idea is still missing");
        }

        [Test]
        public void GoingBackToTheSourceGivesNewTries()
        {
            var talk = new Explanation(Derivative);
            talk.Finish("some words", Hear("instant", "shrink", "settle"));
            Reply(talk); Reply(talk);
            talk.Review();
            Assert.AreEqual("slope wrong again", Reply(talk));
            Assert.AreEqual("", Reply(talk));
            Assert.IsNotNull(talk.Asked);
            Assert.AreEqual("slope right again", Reply(talk, "slope"));
            Assert.IsTrue(talk.Complete);
        }

        [Test]
        public void AMixUpPassedOverIsClearedUpByALaterAnswer()
        {
            var talk = new Explanation(Derivative);
            talk.Finish("some words", Hear("average"));
            for (int i = 0; i < Explanation.MaxTries; i++) Reply(talk, "average");
            Assert.AreEqual("instant", talk.Asked.Info.Id);
            Assert.IsFalse(talk.Mistakes.Single().Cleared);
            Assert.AreEqual("average right again, instant right", string.Join(", ", Reply(talk, "instant").Split(new[] { ", " }, StringSplitOptions.None).OrderBy(x => x)));
            Assert.IsTrue(talk.Mistakes.Single().Cleared);
        }

        [Test]
        public void WhatTheSourceHasJustSaidWasNotKnown()
        {
            var talk = new Explanation(Derivative);
            Assert.AreEqual("average wrong", Log(talk.Finish("some words", Hear("average"))));
            Assert.AreEqual("", Log(talk.Review()));
            Assert.AreEqual("instant right again, average right again", Reply(talk, "instant"));
            Assert.AreEqual(IdeaState.AfterReview, talk.Points.Single(p => p.Info.Id == "instant").State);
        }

        [Test]
        public void ANewMixUpDoesNotHideThatTheSourceWasRead()
        {
            var talk = new Explanation(Derivative);
            talk.Finish("some words", Hear("slope"));
            Assert.AreEqual("instant wrong", Log(talk.Review()));
            Assert.AreEqual("amount wrong, instant wrong again", Reply(talk, "amount"));
            Assert.AreEqual("amount", talk.Asked.Info.Id);
            Assert.IsFalse(talk.Reviewed, "not for this one");
            Assert.AreEqual("instant right again, amount right again", Reply(talk, "instant"));
            Assert.AreEqual(IdeaState.AfterReview, talk.Points.Single(p => p.Info.Id == "instant").State);
        }

        [Test]
        public void OneAnswerCanCloseSeveralGaps()
        {
            var talk = new Explanation(Derivative);
            Assert.AreEqual("", Log(talk.Finish("some words", Hear())));
            Assert.AreEqual("slope right, settle right, instant right", Reply(talk, "instant", "slope", "settle"));
            Assert.AreEqual("shrink", talk.Asked.Info.Id);
        }

        [Test]
        public void ReadySentencesNeedNoListening()
        {
            var talk = new Explanation(Derivative);
            var cards = new[] { Derivative.Point("slope").Card, "It is one of the most important ideas in all of calculus.", Derivative.Point("average").Card };
            string text = string.Join(" ", cards);
            var heard = talk.HeardFromCards(cards, text);
            Assert.AreEqual("slope right, average wrong", Log(talk.Finish(text, heard)));
            Assert.AreEqual(cards[0], talk.Points.Single(p => p.Info.Id == "slope").Words);
            Assert.AreEqual(cards[2], talk.Points.Single(p => p.Info.Id == "average").Words);
        }

        [Test]
        public void PickingEverySentenceDoesNotPutAMixUpRight()
        {
            var talk = new Explanation(Derivative);
            var cards = Derivative.Points.Select(p => p.Card).ToArray();
            string text = string.Join(" ", cards);
            var heard = talk.HeardFromCards(cards, text);
            Assert.AreEqual("instant right, slope right, shrink right, settle right, average wrong, amount wrong", Log(talk.Finish(text, heard)));
            var answers = new List<Explanation.Answer>();
            Assert.IsFalse(talk.Reply(text, heard, answers), "the wrong sentence is still among them");
            cards = new[] { Derivative.Point("instant").Card };
            Assert.IsTrue(talk.Reply(cards[0], talk.HeardFromCards(cards, cards[0]), answers));
            Assert.AreEqual("average right again", Log(answers));
        }
    }
}
