using System;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;
using UnityEngine;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>
    /// A lesson with Professor Quill, who asks instead of explaining: first a few questions to find out where to start, then
    /// one question at a time about one skill, with the skill map beside it. <see cref="TutorSession"/> decides what is
    /// asked and what an answer is worth; this step only shows it. Everything is saved after each answer, and every answer
    /// goes to the student model with its kind. Where a model covers the course (every story course has one), Quill reads it too, and the
    /// skill map shows its estimates.
    /// </summary>
    public sealed class TutorStep : LessonStep
    {
        private enum Part { Welcome, Map, Question, Doubt, Say, Results }

        private const float Left = -1.1f, Side = 0.6f, SideWidth = 0.5f, Wide = 1.62f, Top = 0.63f, QuillVoice = 0.82f;
        private static readonly string[] RightAlone = { "Right, and without any help.", "Yes. That holds.", "Correct.", "Yes, that is it." };
        private static readonly string[] RightHelped = { "Right, with a little help. Next time without it.", "Yes. Now you have the way there." };

        private readonly StoryTopic _topic;
        private readonly System.Random _rng = new System.Random();
        private readonly string _news;
        private readonly int _raised;
        private readonly BackGuard _guard = new BackGuard();
        private LessonContext _ctx;
        private TutorSession _session;
        private Part _part;
        private QuestionView _view;
        private SkillMap _towers;
        private Action _goOn;
        private string _heard = "";   // the learner's answer, as it was understood
        private bool _returned;       // back at a question after a simpler one
        private bool _stepRight;      // the simpler one was right
        private bool _changedMind;    // the learner gave in to a doubt
        private double _modelBefore = double.NaN, _modelAfter = double.NaN;   // the model's estimate before and after this question
        private AnswerSource _kind;   // of the first answer to it

        /// <param name="news">What came of explaining a skill to the class, for the learner who comes back from there.</param>
        /// <param name="raised">The skill that went up with it, or -1.</param>
        public TutorStep(StoryTopic topic, string news = null, int raised = -1) { _topic = topic; _news = news; _raised = raised; }

        private TutorRecord Record => _session.Record;
        private string NameOf(int skill) => _topic.Unit.Sections[skill].Title;
        private bool InList => _part == Part.Question && (_session.Ask == TutorAsk.Placement || _session.Ask == TutorAsk.Final);
        private bool InFinal => _part == Part.Question && _session.Ask == TutorAsk.Final;

        public override string Title => "Professor Quill";
        public override bool LocksNavigation => InFinal;
        public override string Instructions =>
            _part == Part.Welcome ? "Professor Quill teaches by asking. You get one question at a time, and no lecture.\n\nFirst come a few questions to see what you know already. Nothing is explained until they are done."
            : _part == Part.Map ? "Your skill map. Each skill goes from 0 to 5, and only right answers raise it.\n\nPress a skill to work on that one, or press Next to go on.\n\nThe towers on the bench show the same levels."
            : _part == Part.Results ? "The board shows how the final questions went.\n\nThey don't replace the three exams: those open the next topic."
            : InFinal ? "Final questions: one about each skill, and one about all of them together. Nothing is explained until the end."
            : InList ? "Answer what you can. If you don't know, say so: that is better than a guess, because the lesson begins where you stand."
            : "A wrong answer leads to a simpler question, not to the solution. After a few tries you see how it is done.\n\n" +
              "Professor Quill sometimes doubts an answer, right or wrong. Think again, and then stay with it or change it.\n\nStuck? Press Just tell me. Your level stays as it is.";
        public override string Readout => StoryMode.Status;
        public override string Hint => InFinal ? "Use the buttons on the board."
            : _guard.Hint("your answer")
            ?? (_part == Part.Map && StoryMode.Progress.Clock.BreakDue ? $"{StoryRules.StudyMinutes} minutes are up. Next: time to doodle."
            : _part == Part.Question || _part == Part.Doubt ? "Back leads to the topic. Your levels are saved." : "Next does what is green.");

        public override bool OnBackPressed() => _guard.Holds(!string.IsNullOrWhiteSpace(_view?.Pad?.Text));

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            StoryMode.Progress.Clock.EndBreak();
            _session = new TutorSession(_topic, StoryMode.Progress, StoryMode.Exams, _rng, Tutor.Covers(_topic.Course.Id) ? Tutor.For(_topic.Course.Id) : null);
            _session.Answered += Heard;
            if (!Record.Placed) Welcome();
            else if (_news != null) Say("Back from the class", Palette.Highlight, _news, ShowMap, _raised);
            else ShowMap();
        }

        // ---------------------------------------------------------------- pieces of a page

        private void Open(Part part)
        {
            _view?.Dispose();
            _view = null;
            _towers = null;
            _goOn = null;
            _part = part;
            _ctx.Board.ClearContent();
            foreach (Transform t in _ctx.StepRoot) t.gameObject.SetActive(false);   // they are destroyed at the end of the frame
            Draw.Clear(_ctx.StepRoot);
            _ctx.Panel.Show(Title, Instructions, $"Story mode  ·  {_topic.Title}");
            _ctx.Panel.Next.Label = "Go on >";
        }

        private Transform Content => _ctx.Board.Content;

        private void Line(string text, float x, float y, float height, Color color, TextAnchor anchor = TextAnchor.MiddleLeft) =>
            Draw.Text(Content, text, new Vector3(x, y, -0.01f), height, color, anchor);

        /// <summary>A paragraph, from the top down. Returns where the next one begins.</summary>
        private float Write(string text, float x, float y, float width, float height, Color color, float maxTall = 0.4f, float smallest = 0.024f)
        {
            var t = Draw.Text(Content, "", new Vector3(x, y, -0.01f), height, color, TextAnchor.UpperLeft);
            return y - Draw.Fit(t, text, width, height, smallest, maxTall: maxTall) - 0.035f;
        }

        private WorldButton Button(string label, float x, float y, float width, Action press, float tall = 0.1f) =>
            WorldButton.Create(Content, label, new Vector3(x + width / 2, y, -0.02f), new Vector2(width, tall), _ctx.Palette, press, 0.03f);

        private static void Speak(string text) => TextToSpeech.Say(text, QuillVoice);

        private static string Percent(double p) => $"{Math.Round(100 * p):0}%";

        // ---------------------------------------------------------------- hello

        /// <summary>Nobody gets a quiz they didn't ask for: the way to the plain lesson is right beside it.</summary>
        private void Welcome()
        {
            Open(Part.Welcome);
            const string hello = "Do you want me to teach you this properly?";
            int skills = Record.Skills.Count;
            float y = Write(hello, Left, 0.56f, 2.2f, 0.055f, Palette.Highlight) - 0.02f;
            y = Write($"I won't lecture. I ask, you think, and we work on \"{_topic.Title}\" until you can do it on your own.", Left, y, 2.2f, 0.036f, Palette.Text);
            y = Write($"It begins with {TutorSession.Probes(skills).Length} questions, one at a time, from easy to hard. They show me where to start. After that you get your skill map: {skills} skills, each from 0 to 5.", Left, y, 2.2f, 0.036f, Palette.Text);
            y = Write($"A right answer earns {StoryRules.CreditsPerAnswer} credits. You can stop at any time and go on later.", Left, y, 2.2f, 0.036f, Palette.Text);
            Write("Only want to read? The lesson has the ideas and examples.", Left, y, 2.2f, 0.03f, Palette.Muted);
            _goOn = Placement;
            Button("Teach me properly", Left + 0.25f, -0.5f, 0.8f, Placement, 0.13f).Ready = true;
            Button("Just the lesson", Left + 1.2f, -0.5f, 0.75f, () => StoryMode.Study(_topic), 0.13f);
            Speak(hello);
        }

        private void Placement()
        {
            _session.StartPlacement();
            Ask();
        }

        // ---------------------------------------------------------------- the skill map

        private void ShowMap()
        {
            Open(Part.Map);
            bool ready = Record.Ready, teach = !ready && _session.ReadyToTeach;
            int n = Record.Skills.Count;
            Line(SkillMap.Short(_topic.Title, 1.4f, 0.04f), Left, 0.6f, 0.04f, Palette.Highlight);
            Line($"overall {Record.Percent}%" + (Record.Passed ? "  ·  final passed" : ""), 1.1f, 0.6f, 0.032f, Palette.Area, TextAnchor.MiddleRight);
            const float name = 1.0f, bar = Left + name + 0.04f, words = bar + 0.53f;
            float pitch = Mathf.Min(0.13f, 0.84f / n), y = 0.49f;
            for (int i = 0; i < n; i++)
            {
                int k = i, level = Record.Skills[i].Level;
                bool focus = i == Record.Focus && !ready, done = level >= Record.Goal;
                var b = Button("", Left, y, name, () => { _session.FocusOn(k); ShowMap(); }, pitch - 0.02f);
                b.FitLabel($"{i + 1}. {NameOf(i)}", name - 0.05f, 0.028f);
                b.Interactable = !done;
                SkillMap.Bar(Content, bar, y, 0.5f, 0.045f, level, Record.Goal);
                Line($"{level}/5  {TutorSkill.Names[level]}", words, focus ? y + 0.019f : y, 0.026f, done ? Palette.Area : Palette.Text);
                if (focus) Line("working on this", words, y - 0.026f, 0.021f, Palette.Highlight);
                // The model's estimate: the chance on a fresh typed question, whatever the level says.
                if (_session.UsesModel) Line($"model {Percent(_session.Estimate(i))}", 1.1f, y, 0.022f, Palette.Muted, TextAnchor.MiddleRight);
                y -= pitch;
            }

            Button($"Pace: {Record.Pace.ToString().ToLowerInvariant()}", Left, -0.46f, 0.55f, () => { _session.SetPace((TutorPace)(((int)Record.Pace + 1) % 3)); ShowMap(); });
            bool toTop = Record.Goal == TutorSkill.Top;
            Button(toTop ? "Goal: 5, teach it" : "Goal: 4, on your own", Left, -0.58f, 0.55f, () => { _session.SetGoal(toTop ? TutorRecord.UsualGoal : TutorSkill.Top); ShowMap(); });
            string next = ready ? $"Every skill is at {Record.Goal} or more. Now the final: {n + 1} questions about everything. You need {_topic.Level.Grade}%."
                : teach ? "You can do this one. Now explain it to the class: whoever can teach it has a 5."
                : $"Next: {NameOf(Record.Focus)}. Or press another skill.";
            int again = ready ? _session.BeforeTheFinal : -1;
            if (ready && _session.OneSkillWasNotEnough)   // instead of the rest, which was here before that question
                next = $"\"{NameOf(_session.OnceMore)}\" went from {Percent(_session.EstimateBefore)} to {Percent(_session.Estimate(_session.OnceMore))}. The final asks about every skill, so your chance is about the same: {Percent(_session.FinalChance)}." +
                       (again >= 0 && again != _session.OnceMore ? $" Weakest now: \"{NameOf(again)}\"." : "");
            else if (ready && _session.UsesModel)
                next += $" The student model gives you {Percent(_session.FinalChance)}" + (again >= 0 ? $", and would look at \"{NameOf(again)}\" once more first." : ".");
            Write(next, Left + 0.62f, -0.43f, 0.95f, 0.028f, Palette.Text, maxTall: 0.2f, smallest: 0.022f);
            _goOn = ready ? Final : teach ? (Action)Teach : NextQuestion;
            Button(ready ? "Final questions" : teach ? "To the class" : "Go on", 0.55f, -0.52f, 0.55f, _goOn, 0.14f).Ready = true;
            if (again >= 0) Button("Once more first", 0.55f, -0.36f, 0.55f, () => OnceMore(again));
            _towers = new SkillMap(_ctx, Record);
        }

        private void Teach() => StoryMode.TeachSkill(_topic, _session.ToTeach);

        // ---------------------------------------------------------------- a question

        private void NextQuestion()
        {
            if (Record.Ready || _session.ReadyToTeach) { ShowMap(); return; }
            string idea = _session.Introduction();
            if (idea != null)
            {
                Say($"New to you: {NameOf(Record.Focus)}", Palette.Curve, idea + "\n\nThat is all you get for now. The rest you find out yourself.", NextQuestion);
                return;
            }
            _modelBefore = double.NaN;
            _session.Next();
            Ask(_session.Ask == TutorAsk.Retest ? "The same idea, from another side." : null);
        }

        /// <summary>Before the final: one more question about the skill the model rates lowest.</summary>
        private void OnceMore(int skill)
        {
            _modelBefore = double.NaN;
            _session.ReviewFirst(skill);
            _session.Next();
            Ask("Once more, before the final.");
        }

        private void Final()
        {
            _session.StartFinal();
            Ask();
        }

        private void Ask(string remark = null)
        {
            Open(Part.Question);
            string line = InList ? $"{(InFinal ? "Final question" : "Question")} {_session.Number} of {_session.Total}" : remark ?? "Your turn.";
            Line(line, Left, Top - 0.015f, 0.028f, remark == null ? Palette.Muted : Palette.Highlight);
            _view = new QuestionView(_ctx, new QuestionView.Layout { Left = Left, Top = Top - 0.055f, Width = Wide }, _session.Question, null, _rng, "Answer", help: false);
            _view.TextSubmitted += Typed;
            _view.ChoicePicked += Picked;
            if (_session.Hint != null) _view.ShowFeedback("Fill the gaps: " + _session.Hint, Palette.Highlight);
            if (!InFinal) Beside();
            Button("I don't know", Side, InList ? -0.58f : -0.36f, SideWidth, DontKnow);
            if (!InList)
            {
                Button("Just tell me", Side, -0.47f, SideWidth, JustTellMe);
                Button("Skill map", Side, -0.58f, SideWidth, ShowMap);
            }
            if (remark != null) Speak(remark);
        }

        /// <summary>The skill map, small, beside the question. During the placement there is none yet.</summary>
        /// <param name="changed">The skill to point out; -1 for the one in focus. A review doesn't say what it is about.</param>
        private void Beside(int changed = -1)
        {
            if (!Record.Placed) return;
            int n = Record.Skills.Count;
            Line($"Skill map: {Record.Percent}%", Side, Top - 0.015f, 0.026f, Palette.Muted);
            float pitch = Mathf.Min(0.13f, 0.82f / n), y = Top - 0.08f;
            for (int i = 0; i < n; i++)
            {
                Line(SkillMap.Short($"{i + 1}. {NameOf(i)}", SideWidth, 0.021f), Side, y, 0.021f, i == (changed < 0 ? Record.Focus : changed) ? Palette.Highlight : Palette.Text);
                SkillMap.Bar(Content, Side, y - 0.038f, SideWidth, 0.022f, Record.Skills[i].Level, Record.Goal);
                y -= pitch;
            }
        }

        // ---------------------------------------------------------------- the answer

        /// <summary>
        /// Every answer goes to the student model with its kind, so that one right after an explanation or with a hint
        /// counts for what it is worth. The session tells before it decides anything, so it can read the model's new estimate.
        /// </summary>
        private void Heard(Question q, bool right, AnswerSource kind)
        {
            if (_session.UsesModel && q.SkillKey != null)
            {
                if (double.IsNaN(_modelBefore)) { _modelBefore = Tutor.For(_topic.Course.Id).Mastery(q.SkillKey); _kind = kind; }
                Tutor.RecordAnswer(q, right, kind);
                _modelAfter = Tutor.For(_topic.Course.Id).Mastery(q.SkillKey);
            }
            else Tutor.RecordAnswer(q, right, kind);
            Debug.Log($"[FeelTheMath] Tutor {_topic.Key}, {kind}, {q.Id}: {(right ? "right" : "wrong")}");
        }

        private void Typed(string text)
        {
            if (_part != Part.Question) return;
            var r = _session.Question.Check(text);
            if (!r.Understood) { _view.Pad.SetStatus(r.Note); return; }   // a typo is no try
            _heard = $"You answered: {r.ReadAs}";
            After(_session.Typed(r.Correct));
        }

        private void Picked(int choice)
        {
            if (_part != Part.Question) return;
            _heard = $"You said: {_session.Question.Choices[choice]}";
            _stepRight = choice == 0;
            After(_session.Pick(choice));
        }

        private void DontKnow()
        {
            _heard = "";
            _stepRight = false;
            After(_session.DontKnow());
        }

        private void JustTellMe()
        {
            _heard = "";
            After(_session.JustTellMe());
        }

        /// <summary>The tutor holds another answer against the learner's, whether it was right or wrong.</summary>
        private void Doubt()
        {
            Open(Part.Doubt);
            var q = _session.Question;
            const string sure = "Are you sure? Somebody else says something different.";
            Line(sure, Left, Top - 0.015f, 0.034f, Palette.Highlight);
            float y = Write(q.Prompt, Left, Top - 0.085f, Wide, 0.034f, Palette.Text, 0.42f) - 0.02f;
            void Choice(string who, string answer, bool stay)
            {
                Line(who, Left, y, 0.026f, Palette.Muted);
                float letters = Draw.LineWidth(answer, 0.03f) > Wide - 0.08f ? 0.024f : 0.03f;
                WorldButton.Create(Content, Draw.WrapTo(answer, Wide - 0.08f, letters), new Vector3(Left + Wide / 2, y - 0.105f, -0.02f), new Vector2(Wide, 0.14f), _ctx.Palette, () => Decide(stay), letters);
                y -= 0.24f;
            }
            Choice("You say this. Stay with it?", q.Choices[_session.Mine], true);
            Choice("They say this. Change to it?", q.Choices[_session.Other], false);
            Beside();
            Button("Just tell me", Side, -0.58f, SideWidth, JustTellMe);
            Speak(sure);
        }

        private void Decide(bool stay)
        {
            if (_part != Part.Doubt) return;
            _changedMind = !stay;
            _heard = $"You said: {_session.Question.Choices[stay ? _session.Mine : _session.Other]}";
            After(_session.Decide(stay));
        }

        private void After(TutorTurn turn)
        {
            bool returned = _returned, changed = _changedMind;
            _returned = _changedMind = false;
            var q = _session.Question;
            switch (turn)
            {
                case TutorTurn.NextQuestion: Ask(); break;
                case TutorTurn.Graded: Results(); break;
                case TutorTurn.Doubt: Doubt(); break;
                case TutorTurn.StepBack: Ask("Not yet. Let's take a simpler one first."); break;
                case TutorTurn.Hint: _returned = returned; Ask("Still not it. This is the way there."); break;
                case TutorTurn.Placed:
                    Say("That tells me where to start", Palette.Highlight,
                        $"This is your skill map: {Record.Percent}% so far. I would begin with \"{NameOf(Record.Focus)}\".\n\n" +
                        (_session.PlacedByModel ? "The skills I didn't ask about start where the student model puts them, from all your answers so far.\n\n" : "") +
                        "On the next page you can choose another skill, the pace and the goal.", ShowMap, showMap: true);
                    break;
                case TutorTurn.BackToIt:
                    Say("One step closer", _stepRight ? Palette.Area : Palette.Slope,
                        (_stepRight ? "Right." : $"The answer is: {q.CorrectText}") + $"\n\n{q.Explanation}\n\nNow use that on the question from before.",
                        () => { _session.BackToIt(); _returned = true; Ask("Back to the question from before."); }, prompt: q.Prompt);
                    break;
                case TutorTurn.Right:
                    var lines = _session.Hint == null && !returned && !changed ? RightAlone : RightHelped;
                    Judged(lines[_rng.Next(lines.Length)], Palette.Area);
                    break;
                case TutorTurn.Told: Judged(_heard.Length == 0 ? "This is how it goes" : "No. This is how it goes", Palette.Slope); break;
            }
        }

        private void Judged(string heading, Color color)
        {
            var q = _session.Question;
            int s = _session.Section, before = _session.LevelBefore, now = Record.Skills[s].Level;
            string text = (_heard.Length > 0 ? _heard + "\n" : "") + $"Answer: {q.CorrectText}\n\n{q.Explanation}";
            if (_session.Ask == TutorAsk.Review)
                text += $"\n\nThat one was to see if \"{NameOf(s)}\" is still there." + (_session.EarlyReview ? " It came early: the student model thought it was slipping." : _session.ReviewByModel ? " The student model rated it lowest of your skills from before." : "");
            if (_session.Held)
                // Rounded down, so an estimate just under the bar never reads as the bar itself.
                text += $"\n\nThe student model isn't sure yet that you can do it on your own: {Math.Floor(100 * _session.Estimate(s)):0}%, and a 4 takes {Percent(TutorSession.FourAt)}. " +
                        (_session.FourNext ? "One more right answer without help, and it is a 4." : "One more right answer without help, and it looks again.");
            if (_session.UsesModel && !double.IsNaN(_modelBefore))
                text += $"\n\nStudent model, \"{NameOf(s)}\": {Percent(_modelBefore)} to {Percent(_modelAfter)}." +
                        (_kind == AnswerSource.TutorRetest && _modelAfter > _modelBefore ? " Right after an explanation, a right answer says less." : "");
            string change = _session.Credits > 0 ? $"+{_session.Credits} credits" : "";
            if (now != before) change += (change.Length > 0 ? "     ·     " : "") + $"{NameOf(s)}: {before} to {now}, \"{TutorSkill.Names[now]}\"";
            Say(heading, color, text, NextQuestion, now > before ? s : -1, q.Prompt, change, showMap: true, changed: s);
        }

        // ---------------------------------------------------------------- a page of text

        private void Say(string heading, Color color, string text, Action goOn, int raised = -1, string prompt = null, string change = "", bool showMap = false, int changed = -1)
        {
            Open(Part.Say);
            const float bottom = -0.42f;
            float y = Write(heading, Left, Top - 0.01f, Wide, 0.042f, color, 0.14f, 0.03f);
            if (prompt != null) y = Write(prompt, Left, y, Wide, 0.028f, Palette.Muted, 0.3f, 0.022f);
            Write(text, Left, y, Wide, 0.034f, Palette.Text, y - bottom, 0.022f);
            if (change.Length > 0) Draw.Fit(Draw.Text(Content, "", new Vector3(Left, -0.47f, -0.01f), 0.03f, Palette.Highlight, TextAnchor.MiddleLeft), change, Wide, 0.03f, 0.02f, maxLines: 1);
            if (showMap) Beside(changed);
            _goOn = goOn;
            Button("Go on >", Left, -0.58f, 0.5f, goOn).Ready = true;
            if (changed >= 0) Button("Skill map", Side, -0.58f, SideWidth, ShowMap);
            if (Record.Placed) _towers = new SkillMap(_ctx, Record, raised);
            Speak(heading);
        }

        // ---------------------------------------------------------------- the final

        private void Results()
        {
            Open(Part.Results);
            bool passed = _session.FinalPassed;
            Completed = passed;
            var color = passed ? Palette.Area : Palette.Slope;
            Line($"{CourseProgress.PercentOf(_session.FinalRight, _session.Total)}%", Left, 0.53f, 0.12f, color);
            Line(passed ? "Passed!" : "Not yet.", Left + 0.5f, 0.565f, 0.05f, color);
            Line($"{_session.FinalRight} of {_session.Total}  ·  you need {_topic.Level.Grade}%", Left + 0.5f, 0.49f, 0.028f, Palette.Muted);
            string weak = string.Join(" and ", _session.Weakest.Select(i => $"\"{NameOf(i)}\""));
            const float column = 0.98f;
            float y = Write(passed ? "You have worked your way through this topic. Now take the three exams."
                : "The skills you missed are back at 3, and we go on with those. Then you can try again.", Left, 0.41f, column, 0.034f, Palette.Text);
            if (weak.Length > 0) y = Write((passed ? "What took the most work: " : "Look at these again: ") + weak + ".", Left, y, column, 0.03f, Palette.Text);
            if (passed && Record.Goal < TutorSkill.Top) Write("Want more? Set the goal to 5 on the skill map, and explain each skill to the class.", Left, y, column, 0.028f, Palette.Muted);

            const float x = ExamPages.ReviewLeft, width = ExamPages.ReviewWidth;
            var answers = _session.FinalAnswers.ToList();
            float row = Mathf.Min(0.15f, 1.06f / answers.Count);
            y = 0.52f;
            Line("Each skill, and all together", x, 0.605f, 0.026f, Palette.Muted);
            foreach (var (section, question, right) in answers)
            {
                var c = right ? Palette.Area : Palette.Slope;
                Line(SkillMap.Short(section < 0 ? "All together" : $"{section + 1}. {NameOf(section)}", width - 0.25f, 0.028f), x, y, 0.028f, c);
                Line(right ? "right" : "missed", x + width, y, 0.026f, c, TextAnchor.MiddleRight);
                if (!right) Line(SkillMap.Short($"Right: {question.CorrectText}", width, 0.024f), x, y - 0.045f, 0.024f, Palette.Muted);
                y -= row;
            }
            _goOn = passed ? () => StoryMode.Show(_topic) : (Action)ShowMap;
            Button(passed ? "To the exams >" : "Go on learning >", Left, -0.59f, 0.55f, _goOn).Ready = true;
            if (passed) Button("Skill map", Left + 0.6f, -0.59f, 0.38f, ShowMap);
            _towers = new SkillMap(_ctx, Record);
            Speak(passed ? "Passed. Well earned." : "Not yet. We go on with what you missed.");
        }

        // ---------------------------------------------------------------- frame

        public override bool OnNextPressed()
        {
            if (_part == Part.Question) _view?.Pad?.Submit();
            else if (_part == Part.Map && StoryMode.Progress.Clock.BreakDue) StoryMode.Doodle(() => StoryMode.Learn(_topic));
            else _goOn?.Invoke();
            return true;
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            if (!InFinal) StoryMode.Progress.Clock.Study(dt);
            _towers?.Tick(dt);
            _view?.Tick();
        }

        public override void Exit(LessonContext ctx)
        {
            TextToSpeech.Hush();
            StoryMode.Progress.Clock.Save();
            _view?.Dispose();
            _view = null;
        }
    }
}
