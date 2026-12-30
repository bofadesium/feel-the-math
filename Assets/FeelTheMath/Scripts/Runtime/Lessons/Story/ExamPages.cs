using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Learning.Story;
using UnityEngine;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>What the three exams have in common on the board: the rules before they begin, and what came of them.</summary>
    internal static class ExamPages
    {
        private const float Left = -1.1f, Column = 0.98f;
        /// <summary>Where the review of the answers stands, beside the grade.</summary>
        public const float ReviewLeft = -0.02f, ReviewWidth = 1.12f, ReviewTop = 0.56f, ReviewBottom = -0.5f;

        private static Vector3 At(float x, float y) => new Vector3(x, y, -0.01f);

        /// <summary>The rules, and the button that begins the exam.</summary>
        public static void Rules(LessonContext ctx, StoryTopic topic, StoryExam exam, Action begin)
        {
            var c = ctx.Board.Content;
            ctx.Board.ClearContent();
            var p = StoryMode.Progress;
            int grade = topic.Level.Grade, best = p.Best(topic, exam), passes = p.PassesLeft(topic);
            Draw.Text(c, $"{StoryMode.NameOf(exam)}: {topic.Title}", At(Left, 0.56f), 0.055f, Palette.Highlight, TextAnchor.MiddleLeft);

            string questions = exam == StoryExam.Choice ? $"{StoryRules.ExamQuestions} questions. Pick one answer for each. There is no time limit."
                : exam == StoryExam.Short ? $"{StoryRules.ExamQuestions} questions. Type each answer, or press Speak and say it. There is no time limit."
                : "Four questions: one idea, two words, and one use of the math in the real world. You face the class and explain, out loud or with the keyboard.";
            string marked = exam == StoryExam.Oral ? "Where something important is missing, the class asks once more. Your grade is the share of the ideas that came across. The class listens for key words, so say it plainly."
                : "Nothing is marked until you hand it in. You can go back and change your answers.";
            string need = p.IsPassed(topic, exam) ? $"You have passed this exam already, with {best}%. Taking it again is practice and costs nothing."
                : $"You need {grade}%. " + (passes == 0 ? $"You have no passes left: if you fail, the topic starts over, with {topic.Level.Passes} new ones."
                    : $"If you fail, that uses up one of your {StoryMode.Count(passes, "pass", "passes")} for this topic, and you can try again.");
            string hint = exam == StoryExam.Choice ? $"A hint costs {StoryRules.HintPrice} credits and crosses out a wrong answer, up to {StoryRules.HintsPerChoice} for each question."
                : exam == StoryExam.Short ? $"A hint costs {StoryRules.HintPrice} credits and shows how it is done, with the answer left out."
                : $"A hint costs {StoryRules.HintPrice} credits and shows a missing idea with gaps in it.";
            hint += $" You have {p.Credits} credits. A right answer earns {StoryRules.CreditsPerAnswer}.";

            float y = 0.44f;
            foreach (var line in new[] { questions, marked, need, hint, "Leave early, and nothing is recorded." })
            {
                var text = Draw.Text(c, "", At(Left, y), 0.036f, line == need ? Palette.Highlight : Palette.Text, TextAnchor.UpperLeft);
                y -= Draw.Fit(text, line, 2.2f, 0.036f, 0.03f, maxLines: 2) + 0.03f;
            }
            WorldButton.Create(c, "Begin", new Vector3(0, -0.56f, -0.02f), new Vector2(0.6f, 0.13f), ctx.Palette, begin, 0.045f).Ready = true;
            ctx.Panel.Next.Label = "Begin >";
        }

        /// <summary>The grade and what it changed, on the left half of the board, with the ways on from here. The review goes on the right half.</summary>
        /// <returns>What Next does: the green button.</returns>
        public static Action Outcome(LessonContext ctx, StoryTopic topic, StoryExam exam, StoryResult r, Action again)
        {
            var c = ctx.Board.Content;
            int grade = topic.Level.Grade;
            if (r.CourseDone) StoryMode.JustRepaired = topic.Course;
            Draw.Text(c, $"{r.Percent}%", At(Left, 0.53f), 0.12f, r.Passed ? Palette.Area : Palette.Slope, TextAnchor.MiddleLeft);
            Draw.Text(c, r.Passed ? "Passed!" : "Not yet.", At(Left + 0.5f, 0.565f), 0.05f, r.Passed ? Palette.Area : Palette.Slope, TextAnchor.MiddleLeft);
            Draw.Text(c, $"{r.Right} of {r.Total}  ·  you need {grade}%", At(Left + 0.5f, 0.49f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            float y = 0.41f;
            void Say(string text, float height, Color color)
            {
                var t = Draw.Text(c, "", At(Left, y), height, color, TextAnchor.UpperLeft);
                y -= Draw.Fit(t, text, Column, height, 0.026f, maxTall: 0.42f) + 0.035f;
            }
            Say($"+{r.Credits} credits. You have {StoryMode.Progress.Credits} now.", 0.034f, Palette.Highlight);
            foreach (var line in News(topic, r)) Say(line, 0.034f, Palette.Text);

            var (label, go) = r.StoryDone || r.CourseDone ? ("To the map >", (Action)StoryMode.ShowMap)
                : r.TopicDone ? ("Next topic >", () => StoryMode.Show(Following(topic)))
                : r.Passed ? ("Back to the topic >", () => StoryMode.Show(topic)) : ("Study some more >", () => StoryMode.Show(topic));
            WorldButton.Create(c, label, new Vector3(Left + 0.27f, -0.59f, -0.02f), new Vector2(0.54f, 0.1f), ctx.Palette, go, 0.032f).Ready = true;
            WorldButton.Create(c, r.Passed ? "Once more" : "Try again", new Vector3(Left + 0.78f, -0.59f, -0.02f), new Vector2(0.4f, 0.1f), ctx.Palette, again, 0.032f);
            ctx.Panel.Next.Label = "Go on >";
            return go;
        }

        /// <summary>
        /// The next topic to pass. With every unit open the learner may have begun anywhere, so after the last topic of a
        /// course there can still be earlier ones.
        /// </summary>
        private static StoryTopic Following(StoryTopic topic) =>
            topic.Next != null && !StoryMode.Progress.IsPassed(topic.Next) ? topic.Next : StoryMode.Progress.UpNext(topic.Course);

        /// <summary>What changed, in the words of the story.</summary>
        private static IEnumerable<string> News(StoryTopic topic, StoryResult r)
        {
            if (r.StoryDone) { yield return topic.Course.Ending; yield return StoryBook.Ending; yield break; }
            if (r.CourseDone)
            {
                yield return topic.Course.Ending;
                yield return r.LevelDone ? $"That was the last course of {topic.Level.Name}." : $"{topic.Course.Title} is done.";
                yield break;
            }
            if (r.TopicDone) { yield return $"All three exams passed: topic {topic.Number} is done. Next comes \"{Following(topic).Title}\"."; yield break; }
            if (r.Passed && StoryMode.Progress.IsPassed(topic)) { yield return "This topic is done already, so that was practice."; yield break; }
            if (r.Passed) { yield return "Pass the other exams of this topic, too, and it is done."; yield break; }
            if (r.StartedOver) yield return $"There was no pass left, so the topic starts over: its three exams are open again, and you have {topic.Level.Passes} new passes. Your credits stay.";
            else if (r.UsedPass) yield return $"That used up a pass. {(r.PassesLeft == 0 ? "It was the last one" : r.PassesLeft == 1 ? "1 is left" : $"{r.PassesLeft} are left")} for this topic.";
            else yield return "You had passed this exam before, so nothing is lost.";
            yield return "A new try brings other questions.";
        }
    }
}
