using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning.Story;
using FeelTheMath.Lessons.Teaching;
using UnityEngine;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>
    /// The verbal exam: the learner stands before the class and explains an idea of the topic, two of its words, and what
    /// the math is good for. Where something important is missing, a student asks once more. The grade is the share of the
    /// ideas that came across; <see cref="OralExam"/> keeps count.
    /// </summary>
    public sealed class VerbalExamStep : LessonStep
    {
        private enum Part { Rules, Talk, Thanks, Results }

        private const float ConfirmSeconds = 5, DeafSeconds = 0.6f;
        private readonly StoryTopic _topic;
        private readonly IReadOnlyList<OralPrompt> _given;
        private readonly Action<OralExam> _finished;

        private LessonContext _ctx;
        private Part _part;
        private OralExam _exam;
        private OwnWords _words;
        private Transform _side;   // the learner's side of the lectern: z points at the class
        private Students _students;
        private Lectern _lectern;
        private SpeechBubble _bubble;
        private string _hint;
        private bool _sureToLeave;
        private float _confirmUntil, _deafUntil;   // a second press right after a question came up was meant for the one before
        private StoryResult _result;
        private Action _goOn;
        private readonly List<int> _reviewFrom = new List<int>();   // the answer that each page of the results begins with
        private int _reviewPage;

        /// <param name="questions">What the class asks; null draws the questions anew for every try.</param>
        /// <param name="finished">Set when this is part of a lesson with the tutor: it gets the answers, and there are no rules and no grade.</param>
        public VerbalExamStep(StoryTopic topic, IReadOnlyList<OralPrompt> questions = null, Action<OralExam> finished = null) { _topic = topic; _given = questions; _finished = finished; }

        private bool ForTutor => _finished != null;
        public override string Title => ForTutor ? "Teach the class" : StoryMode.NameOf(StoryExam.Oral);
        public override bool LocksNavigation => _part == Part.Talk || _part == Part.Thanks;
        public override string Hint => LocksNavigation ? (ForTutor ? "Use the buttons on the lectern." : "Exam in progress: use the buttons on the lectern.") : _part == Part.Rules ? "Back leads to the topic." : "Next does what is green.";
        public override string Instructions => _part == Part.Results
            ? "The board shows your grade and what came across. Green ideas counted. An orange one was missing: read it, it is what a good answer would have said."
            : _part == Part.Rules ? $"An exam about \"{_topic.Title}\".\n\nRead the rules on the board. When you are ready, press Begin and turn to the class."
            : "The class asks, and you explain. Speak, or type on the lectern.\n\nWhen you don't know something, press I don't know: that is better than guessing for long.";

        public override bool PhonePoints(LessonContext ctx, List<Vector3> points) => _part != Part.Rules && _part != Part.Results && _lectern != null && _lectern.PhonePoints(_bubble, points);

        private string Where => $"Story mode  ·  {_topic.Course.Title}";

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            SpeechToText.Prepare();   // most will want to speak
            if (ForTutor) Begin(); else ShowRules();
        }

        private void ShowRules()
        {
            Completed = false;
            _part = Part.Rules;
            ExamPages.Rules(_ctx, _topic, StoryExam.Oral, Begin);
            _ctx.Panel.Show(Title, Instructions, Where);
        }

        // ---------------------------------------------------------------- before the class

        private void Begin()
        {
            _exam = _given == null ? StoryMode.Exams.DrawOral(_topic, Explainer.Model) : new OralExam(_given);
            _part = Part.Talk;
            _side = new GameObject("Class side").transform;
            _side.SetParent(_ctx.StepRoot, false);
            _side.localPosition = new Vector3(0, 0, LectureHall.TeacherZ);
            _side.localRotation = Quaternion.Euler(0, 180, 0);
            _students = Students.Build(_ctx.StepRoot, _ctx.Room);
            float eyes = Mathf.Clamp(_ctx.Stage.InverseTransformPoint(_ctx.Head.position).y, 1.1f, 1.9f);
            _bubble = new SpeechBubble(_side, new Vector3(0, eyes + 0.66f, 3.4f), _ctx.Palette);
            _lectern = new Lectern(_ctx, _ctx.StepRoot, new Pose(_side.localPosition, _side.localRotation), eyes, $"{Title}: {_topic.Title}", $"Hint: {StoryRules.HintPrice} credits", sentences: false)
            {
                OnDone = Press, OnSource = BuyHint, OnEnd = LeaveExam, EndLabel = LeaveLabel
            };
            _words = new OwnWords(_lectern, StoryWords.For(_topic.Course, Explainer.Model?.Words)) { Began = () => _students?.HandDown(), Done = Answered };
            _sureToLeave = false;
            _ctx.Board.ClearContent();
            Draw.Text(_ctx.Board.Content, $"{Title}: the class is behind you.", new Vector3(0, 0, -0.01f), 0.05f, Palette.Muted);
            _ctx.Panel.Show(Title, Instructions, Where);
            _ctx.FaceClass(true);
            Debug.Log($"[FeelTheMath] Story exam {_topic.Key} Oral: {string.Join(", ", _exam.Answers.Select(a => a.Prompt.Id))}");
            Ask();
        }

        /// <summary>The class asks the next question, or about an idea that is still missing.</summary>
        private void Ask()
        {
            _hint = null;
            if (_exam.Asked == null) _students?.Ask(); else _students?.AskAgain();
            _words.Next();
            _lectern.Prompt = _exam.Asked == null ? "Press Speak and explain it out loud, or take the keyboard. Say it plainly, in whole sentences." : "A short answer is enough now.";
            ShowAside();
            Say(_exam.Question);
            _deafUntil = Time.time + DeafSeconds;
        }

        private void ShowAside()
        {
            var prompt = _exam.Prompt;
            string kind = prompt.Kind == OralKind.Concept ? "an idea" : prompt.Kind == OralKind.Term ? "a word" : "a use of it";
            string advice = _exam.Asked != null ? "The class asks about something that was missing."
                : prompt.Kind == OralKind.Concept ? "Say what it is, how it works, and why."
                : prompt.Kind == OralKind.Term ? "Say what it means, and what goes with it." : "Say which math helps, what you do with it, and what you find out.";
            _lectern.Aside($"Question {_exam.Index + 1} of {_exam.Answers.Count}: {kind}", _hint == null ? advice : "Hint: " + _hint, _hint == null ? Palette.Text : Palette.Highlight);
            _lectern.Source(true, false, StoryMode.Progress.CanBuyHint);
        }

        /// <summary>The big button on the lectern, and A.</summary>
        private void Press()
        {
            if (_part == Part.Thanks) ShowResults();
            else if (_part == Part.Talk && Time.time >= _deafUntil) _words.Finish();
        }

        private void Answered()
        {
            string question = _exam.Question;
            int found = _exam.Reply(_words.Text);
            Debug.Log($"[FeelTheMath] \"{question}\" \"{_words.Text}\" -> {found} new, {_exam.Right} of {_exam.Total}");
            if (found > 0) _students?.Nod(); else _students?.Puzzled();
            if (!_exam.Finished) { Ask(); return; }
            _part = Part.Thanks;
            _words.Next();
            PlayerInput.TextEntryActive = false;
            _lectern.Prompt = "";
            _lectern.Close(ForTutor ? "Back to Quill >" : "See how you did >");
            _lectern.Aside("That was the last question", "", Palette.Text);
            _students?.Ask();
            Say("Thank you! That was our last question.");
        }

        private void BuyHint()
        {
            if (_part != Part.Talk || !StoryMode.Progress.CanBuyHint) return;
            string hint = _exam.Hint(_words.Text);
            if (hint == null) { _lectern.Hint = _exam.Asked == null ? "Nothing important is missing." : "You have this hint already."; return; }
            StoryMode.Progress.BuyHint();
            Debug.Log($"[FeelTheMath] Hint bought: {hint}");
            _hint = hint;
            ShowAside();
        }

        private const string LeaveLabel = "Leave";

        private void LeaveExam()
        {
            if (!_sureToLeave)
            {
                _sureToLeave = true;
                _confirmUntil = Time.time + ConfirmSeconds;
                _lectern.EndLabel = "Sure? Again";
                return;
            }
            Debug.Log("[FeelTheMath] Left the exam");
            TearDown();
            _part = Part.Rules;
            if (ForTutor) StoryMode.Learn(_topic); else StoryMode.Show(_topic);
        }

        private void Say(string text)
        {
            Vector3 eye = _side.InverseTransformPoint(_ctx.Head.position);
            Vector3 speaker = _students == null ? new Vector3(0, 1.8f, 4) : _side.InverseTransformPoint(_ctx.StepRoot.TransformPoint(_students.Asker));
            if (eye.z > speaker.z - 1) eye = new Vector3(0, eye.y, 0);
            _bubble.Show(text, eye, speaker);
            _ctx.Phone?.Reframe(false);   // away from the keyboard: the question is above it
            TextToSpeech.Say(text, _students == null ? 1 : _students.Voice);
        }

        // ---------------------------------------------------------------- the grade

        private void ShowResults()
        {
            TearDown();
            if (ForTutor) { _part = Part.Rules; _finished(_exam); return; }
            _result = StoryMode.Progress.Record(_topic, StoryExam.Oral, _exam.Right, _exam.Total);
            Debug.Log($"[FeelTheMath] Story exam {_topic.Key} Oral: {_result.Right}/{_result.Total}");
            _part = Part.Results;
            Completed = _result.Passed;
            _reviewPage = 0;
            _reviewFrom.Clear();
            _reviewFrom.Add(0);
            _ctx.FaceClass(false);
            _ctx.Panel.Show(Title, Instructions, Where);
            DrawResults();
        }

        private void DrawResults()
        {
            const float x = ExamPages.ReviewLeft, width = ExamPages.ReviewWidth;
            _ctx.Board.ClearContent();
            _goOn = ExamPages.Outcome(_ctx, _topic, StoryExam.Oral, _result, ShowRules);
            var c = _ctx.Board.Content;
            Draw.Text(c, "What came across", new Vector3(x, 0.605f, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
            float y = ExamPages.ReviewTop;
            Transform page = null;
            float Write(string text, float indent, float height, float smallest, Color color, int lines)
            {
                var t = Draw.Text(page, "", new Vector3(x + indent, y, -0.01f), height, color, TextAnchor.UpperLeft);
                float tall = Draw.Fit(t, text, width - indent, height, smallest, maxLines: lines);
                y -= tall;
                return tall;
            }
            // As many as fit; the next page begins with the first that doesn't.
            int first = _reviewFrom[_reviewPage], k = first;
            for (; k < _exam.Answers.Count; k++)
            {
                var answer = _exam.Answers[k];
                page = new GameObject("Answer").transform;
                page.SetParent(c, false);
                Write(answer.Prompt.Question, 0, 0.028f, 0.024f, Palette.Text, 3);
                y -= 0.012f;
                for (int i = 0; i < answer.Marks.Length; i++)
                {
                    bool said = answer.Marks[i] != OralMark.Missing;
                    Write(answer.Prompt.Ideas[i].Idea, 0.04f, 0.027f, 0.024f, said ? Palette.Area : Palette.Slope, 2);
                    if (said) Write((answer.Marks[i] == OralMark.WhenAsked ? "when asked: \"" : "you said: \"") + Short(answer.Words[i]) + "\"", 0.04f, 0.024f, 0.022f, Palette.Muted, 1);
                    y -= 0.014f;
                }
                if (y < ExamPages.ReviewBottom && k > first) { page.gameObject.SetActive(false); Draw.Discard(page.gameObject); break; }
                y -= 0.035f;
            }
            bool more = k < _exam.Answers.Count;
            if (more && _reviewFrom.Count == _reviewPage + 1) _reviewFrom.Add(k);
            if (_reviewPage > 0) WorldButton.Create(c, "< Back", new Vector3(x + 0.36f, -0.59f, -0.02f), new Vector2(0.34f, 0.09f), _ctx.Palette, () => { _reviewPage--; DrawResults(); }, 0.028f);
            if (more) WorldButton.Create(c, "More >", new Vector3(x + 0.76f, -0.59f, -0.02f), new Vector2(0.34f, 0.09f), _ctx.Palette, () => { _reviewPage++; DrawResults(); }, 0.028f);
        }

        private static string Short(string heard)
        {
            string words = heard.Trim(' ', '.', ',', ';', ':');
            return words.Length <= 52 ? words : words.Substring(0, words.LastIndexOf(' ', 50)) + "...";
        }

        // ---------------------------------------------------------------- frame

        public override bool OnNextPressed()
        {
            if (_part == Part.Rules) Begin();
            else if (_part == Part.Results) _goOn();
            else Press();
            return true;
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            if (_part != Part.Talk && _part != Part.Thanks) return;
            _students?.Tick(ctx.Head, dt);
            if (_part == Part.Thanks) return;
            _words.Tick(ctx.Time, dt);
            if (_part != Part.Talk || !_sureToLeave || Time.time <= _confirmUntil) return;
            _sureToLeave = false;
            _lectern.EndLabel = LeaveLabel;
        }

        /// <summary>The class goes home, and the lectern with it.</summary>
        private void TearDown()
        {
            TextToSpeech.Hush();
            _words?.Dispose();
            _words = null;
            _bubble?.Dispose();
            _bubble = null;
            _students = null;
            foreach (Transform part in _ctx.StepRoot) part.gameObject.SetActive(false);   // they are destroyed at the end of the frame
            Draw.Clear(_ctx.StepRoot);
        }

        public override void Exit(LessonContext ctx) => TearDown();
    }
}
