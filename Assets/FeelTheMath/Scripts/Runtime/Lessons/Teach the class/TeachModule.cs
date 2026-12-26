using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using UnityEngine;

namespace FeelTheMath.Lessons.Teaching
{
    /// <summary>
    /// The Feynman technique: explain one concept to a class in plain words, find the gap, go back to the source and
    /// explain it again. The first page lists the concepts; each of the other steps is one of them.
    /// </summary>
    [LessonModule]
    public sealed class TeachModule : ILessonModule
    {
        public string Id => "calc1.teach";
        public string Title => "Teach the class";
        public string Subject => "Calculus 1";
        public string Summary => "Explain a concept out loud, in plain words. The class asks about what you left out.";
        public int Order => 20;

        public IReadOnlyList<LessonStep> CreateSteps()
        {
            var concepts = Explainer.Model?.Concepts ?? new ExplainConcept[0];
            return concepts.Select(c => (LessonStep)new TeachStep(c)).Prepend(new ConceptListStep(concepts)).ToList();
        }
    }

    /// <summary>The list of concepts, each with what the student model makes of the learner. The button in row i opens step i + 1.</summary>
    public sealed class ConceptListStep : LessonStep
    {
        private readonly IReadOnlyList<ExplainConcept> _concepts;
        public ConceptListStep(IReadOnlyList<ExplainConcept> concepts) { _concepts = concepts; Completed = true; }

        public override string Title => "Pick one concept";
        public override string Instructions =>
            "Richard Feynman's way to find out whether you understand something: explain it to people who don't know it, in plain words.\n\n" +
            "Pick one concept. A class of students will be listening. Where you get stuck, or skip something, is your gap: go back to the source for just that, and explain it again.";

        public override string Readout => _concepts.Count == 0 ? "" : "The bars are an estimate from your answers in lessons and tests, and from what you explain here.";

        /// <summary>Next opens the suggested concept.</summary>
        public override bool OnNextPressed()
        {
            if (_concepts.Count == 0) return false;
            FeelTheMathApp.Instance.OpenStep(Suggested() + 1);
            return true;
        }

        /// <summary>The concept to start with: the one the model rates lowest of those already practised, or the first one not practised yet.</summary>
        private int Suggested()
        {
            var learner = Tutor.Learner;
            if (learner == null) return 0;
            int best = -1;
            for (int i = 0; i < _concepts.Count; i++)
            {
                double m = learner.Mastery(_concepts[i].SkillKey);
                if (learner.AnswerCount(_concepts[i].SkillKey) == 0 || Explanation.Judge(m) == Verdict.Understood) continue;
                if (best < 0 || m < learner.Mastery(_concepts[best].SkillKey)) best = i;
            }
            if (best >= 0) return best;
            for (int i = 0; i < _concepts.Count; i++) if (learner.AnswerCount(_concepts[i].SkillKey) == 0) return i;
            return 0;
        }

        public override void Enter(LessonContext ctx)
        {
            var c = ctx.Board.Content;
            if (_concepts.Count == 0)
            {
                Draw.Text(c, "The model that listens to explanations is missing from this build.", new Vector3(0, 0, -0.01f), 0.036f, Palette.Slope);
                return;
            }
            const float left = -1.09f, buttonWidth = 0.6f, bar = 0.62f, barWidth = 0.28f;
            Draw.Text(c, "Do you understand it?", new Vector3(bar, 0.61f, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
            int suggested = Suggested();
            var learner = Tutor.Learner;
            float y = 0.51f;
            for (int i = 0; i < _concepts.Count; i++)
            {
                int step = i + 1;
                var concept = _concepts[i];
                WorldButton.Create(c, concept.Title, new Vector3(left + buttonWidth / 2, y, -0.02f), new Vector2(buttonWidth, 0.115f), ctx.Palette, () => FeelTheMathApp.Instance.OpenStep(step), 0.032f).Ready = i == suggested;
                var question = Draw.Text(c, "", new Vector3(left + buttonWidth + 0.05f, y, -0.01f), 0.03f, Palette.Text, TextAnchor.MiddleLeft);
                Draw.Fit(question, concept.Question, bar - left - buttonWidth - 0.1f, 0.03f, 0.024f, maxLines: 2);
                if (learner != null && learner.AnswerCount(concept.SkillKey) > 0)
                {
                    double m = learner.Mastery(concept.SkillKey);
                    var verdict = Explanation.Judge(m);
                    var color = verdict == Verdict.Understood ? Palette.Area : verdict == Verdict.Almost ? Palette.Highlight : Palette.Slope;
                    Draw.Line(c, Palette.Grid, 0.016f, new Vector3(bar, y, -0.01f), new Vector3(bar + barWidth, y, -0.01f));
                    Draw.Line(c, color, 0.016f, new Vector3(bar, y, -0.013f), new Vector3(bar + barWidth * Mathf.Max(0.03f, (float)m), y, -0.013f));
                    Draw.Text(c, SmartPractice.Percent(m), new Vector3(bar + barWidth + 0.04f, y, -0.01f), 0.028f, color, TextAnchor.MiddleLeft);
                }
                else Draw.Text(c, "not tried yet", new Vector3(bar, y, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
                y -= 0.148f;
            }
        }
    }
}
