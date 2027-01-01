using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Calc1;
using UnityEngine;

namespace FeelTheMath.Lessons.Teaching
{
    /// <summary>
    /// One concept, taught to the class: the way Feynman checked what he knew. The learner faces the students and explains
    /// it in plain words; a student asks about the biggest gap; the learner answers, or goes back to the source on the
    /// board and explains again. A small model listens for the key ideas (<see cref="ExplainModel"/>), and each idea is
    /// one answer for the student model (<see cref="Tutor"/>), which has the last word on whether the concept is understood.
    /// </summary>
    public sealed class TeachStep : LessonStep
    {
        private enum Part { Explain, Question, Source, Thanks, Results }

        /// <summary>What happens once the last spoken words are in.</summary>
        private enum Then { Nothing, Grade, End }

        /// <summary>In a conversation, a pause this long (seconds) ends an answer. An explanation may have longer ones.</summary>
        private const float AnswerPause = 1.2f;   // after the server has written it down, which takes about 0.7 s
        private const string OneMoment = "One moment...";

        private const string NewHere = "Please explain it in plain words. None of us has had calculus.";
        /// <summary>Two ready sentences that say nothing: picking only what sounds good is not an explanation.</summary>
        private static readonly string[] Empty = { "It is one of the most important ideas in all of calculus.", "There is a formula for it, and you just have to learn that by heart." };
        /// <summary>An answer made only of these gives no reason.</summary>
        private static readonly HashSet<string> BareWords = new HashSet<string>("yes yeah yep yup no nope nah okay ok sure right true false maybe correct wrong um uh so well".Split(' '));
        private const string HowToLeave = "To leave, press End here.";
        private static readonly string[] FirstWords = { "it", "the", "you", "a", "is" };

        private readonly ExplainConcept _concept;
        private readonly System.Random _rng = new System.Random();
        private LongSpeech _speech = new LongSpeech();
        private readonly List<string> _cards = new List<string>();
        private readonly List<int> _picked = new List<int>();
        private readonly HashSet<string> _reacted = new HashSet<string>();
        private readonly List<string> _technicalUsed = new List<string>();   // in everything they said

        private LessonContext _ctx;
        private ExplainModel _model;
        private Part _part;
        private Explanation _talk;
        private Transform _side;   // the learner's side of the lectern: z points at the class
        private Students _students;
        private Lectern _lectern;
        private SpeechBubble _bubble;
        private SourcePicture _picture;
        private ClassTalk _class;   // the spoken conversation; null in the tests, not live without the server on the PC
        private TypedText _typed;
        private string _text = "", _heardText = "", _hearingText;
        private string _lastSaid = "";   // what the class goes by: the explanation, or the last answer
        private Heard[] _live;
        private List<string> _technical = new List<string>();   // in the words on the lectern
        private Task<(Heard[] heard, List<string> technical)> _hearing;
        private Then _then;
        private double _before;
        private float _nextHear, _hintUntil;
        private bool _dirty, _caret, _wasListening, _micReady, _readySentencesOnly;
        private bool _greeted, _conversation;   // the class has said hello out loud; the learner has spoken to it
        private bool _spoken;   // the last word on the lectern was spoken, not typed

        public TeachStep(ExplainConcept concept) { _concept = concept; }

        public override string Title => _concept.Title;
        public override string Instructions =>
            $"{_concept.Question}\n\nTurn to the class and explain it as if nobody there has had calculus: everyday examples, no formulas.\n\n" +
            "The students nod when an idea comes across. When you're done, someone asks about what is missing. If you don't know, go back to the source and explain it again.";
        public override bool PhonePoints(LessonContext ctx, List<Vector3> points) => _lectern != null && _lectern.PhonePoints(_bubble, points);
        /// <summary>Back leads to the list of concepts.</summary>
        public override int BackTo => 0;

        /// <summary>The question the learner is answering: the class's, or a student's.</summary>
        private string Asked => _part == Part.Question ? _talk.Asked.Info.Ask : _concept.Question;

        private double Estimate => Tutor.Learner == null ? double.NaN : Tutor.Learner.Mastery(_concept.SkillKey);

        // ---------------------------------------------------------------- the four steps

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            _model = Explainer.Model;
            _typed = new TypedText();
            _side = new GameObject("Class side").transform;
            _side.SetParent(ctx.StepRoot, false);
            _side.localPosition = new Vector3(0, 0, LectureHall.TeacherZ);
            _side.localRotation = Quaternion.Euler(0, 180, 0);
            _students = Students.Build(ctx.StepRoot, ctx.Room);
            float eyes = Mathf.Clamp(ctx.Stage.InverseTransformPoint(ctx.Head.position).y, 1.1f, 1.9f);
            _bubble = new SpeechBubble(_side, new Vector3(0, eyes + 0.66f, 3.4f), ctx.Palette);
            _lectern = new Lectern(ctx, ctx.StepRoot, new Pose(_side.localPosition, _side.localRotation), eyes, _concept.Question)
            {
                OnWay = PickWay, OnDone = Finished, OnSource = GoToSource, OnEnd = StopHere, OnKey = PressKey, OnWord = PressWord, OnCard = PickCard
            };
            SpeechToText.Prepare();   // most will want to speak
            if (Application.isPlaying)
            {
                var server = new SpeechServer();
                Join(new ClassTalk(server, new ServerEar(server), StudentVoice.Create(ctx.StepRoot)));
            }
            Begin();
        }

        /// <summary>From now on the learner and the class talk through this, whenever its server is there.</summary>
        private void Join(ClassTalk talk)
        {
            _class = talk;
            _speech = new LongSpeech(talk.Ear);
            _greeted = _conversation = false;
        }

        private bool Live => _class != null && _class.Live;

        private void Begin()
        {
            Completed = false;
            _talk = new Explanation(_concept);
            _before = Estimate;
            _technicalUsed.Clear();
            _cards.Clear();
            _cards.AddRange(_concept.Points.Select(p => p.Card).Concat(Empty).OrderBy(_ => _rng.Next()));
            DrawSteps();
            _ctx.FaceClass(true);
            _ctx.Panel.Show(Title, Instructions, Progress);
            _part = Part.Explain;
            _students?.Ask();
            Listen(FirstPrompt);
            _lectern.Heading = _concept.Question;
            Say(Opening);
            _lectern.Source(false, false);
        }

        private string Opening => $"{_concept.Question} {NewHere}";

        /// <summary>Clears the lectern for the next thing the learner says.</summary>
        private void Listen(string prompt)
        {
            StopSpeech();
            _typed.Apply("", false, out _);   // keys pressed while there was nothing to type
            _text = _heardText = "";
            _spoken = false;
            _live = null;
            _technical = new List<string>();
            _picked.Clear();
            _reacted.Clear();
            _lectern.Prompt = prompt;
            _lectern.Status = Help;
            _lectern.Hint = "";
            Refresh();
        }

        /// <summary>The first thing on the lectern. The keyboard leaves room for only four lines.</summary>
        private string FirstPrompt => (_lectern.Current == Lectern.Way.Keys ? "Type it the way you would tell it to a friend. " : "Press Speak and explain it out loud, as you would to a friend. Pauses are fine.\n\n") +
                                      "Start with something everyday: a car, a hill, a bath filling up. Leave out formulas and technical words.";

        private string Help => _lectern.Current == Lectern.Way.Cards ? "Pick the sentences that explain it, in a good order. Some are wrong and some say nothing." : "";

        /// <summary>Everything on the lectern: the learner's own words, then the ready sentences they picked.</summary>
        private string Everything(out List<string> sentences)
        {
            sentences = _picked.Select(i => _cards[i]).ToList();
            string own = _text.Trim();
            if (own.Length > 0 && sentences.Count > 0 && !".!?".Contains(own[own.Length - 1])) own += ".";
            return string.Join(" ", sentences.Prepend(own)).Trim();
        }

        /// <summary>Why the class can't make anything of so few words, or null when there are enough.</summary>
        private string TooShort()
        {
            var words = new List<string>();   // as the model reads them: a full stop is none
            var from = new List<int>();
            ExplainModel.Clean(Everything(out _), words, from);
            if (from.Distinct().Count() < (_part == Part.Explain ? 3 : 1)) return "Say a little more first.";
            return words.All(BareWords.Contains) ? "Say why, too." : null;
        }

        /// <summary>The learner has finished explaining, or answering.</summary>
        private void Finished()
        {
            if (_part == Part.Thanks) { ShowResults(); return; }
            if (_part == Part.Source) { BackToTheClass(); return; }
            if (_part != Part.Explain && _part != Part.Question) return;
            if (_speech.Listening) { WaitForTheLastWords(Then.Grade); return; }
            string why = TooShort();
            if (why != null) { _lectern.Hint = why; return; }
            if (_part == Part.Explain) { GradeExplanation(); NextQuestion(); return; }

            var was = _talk.Asked;
            if (GradeAnswer()) { _students?.Nod(); NextQuestion(); return; }
            _students?.Puzzled();
            if (_talk.Asked != was) { NextQuestion(was.PassedOver ? "Let me ask something else. " : ""); return; }
            Listen("Try other words, or pick a ready sentence. Not sure yourself? Go back to the source: that is how you close a gap.");
            _lectern.Source(true, true);
            _students?.AskAgain();
            Say("Hmm, I'm still not sure. " + _talk.Asked.Info.Ask, ClassTalk.AskAgain(_lastSaid, _talk.Asked.Info.Ask));
        }

        /// <summary>The recognizer may still be working on the last words. <see cref="Tick"/> goes on once they are in.</summary>
        private void WaitForTheLastWords(Then then)
        {
            _then = then;
            _lectern.Status = OneMoment;
            if (_lectern.Current == Lectern.Way.Keys) _lectern.Hint = OneMoment;   // that page has no room for the status
            _speech.Finish();
        }

        private void GradeExplanation()
        {
            var heard = HearEverything(out string text);
            Record(_talk.Finish(text, heard), heard);
        }

        private bool GradeAnswer()
        {
            var heard = HearEverything(out string text);
            var answers = new List<Explanation.Answer>();
            bool right = _talk.Reply(text, heard, answers);
            Record(answers, heard);
            return right;
        }

        /// <summary>What the class makes of the learner's words and of the ready sentences: the better of the two for each point.</summary>
        private Heard[] HearEverything(out string text)
        {
            text = Everything(out var sentences);
            _lastSaid = text;
            string own = _text;
            _readySentencesOnly = own.Trim().Length == 0;
            bool heardAlready = _live != null && _hearing == null && _heardText == own;
            var heard = heardAlready ? _live : _model.Hear(_concept, own, Asked);
            foreach (var word in _model.JargonIn(_concept, own)) if (!_technicalUsed.Contains(word)) _technicalUsed.Add(word);
            if (sentences.Count > 0)
            {
                var picked = _talk.HeardFromCards(sentences, text);
                heard = heard.Select((h, i) => picked[i].Yes && (!h.Yes || _talk.Points[i].Info.IsMistake) ? picked[i] : h).ToArray();
            }
            Debug.Log($"[FeelTheMath] Explained {_concept.Id} ({_lectern.Current}): \"{text}\" -> " +
                      string.Join(", ", _talk.Points.Select((p, i) => $"{p.Info.Id} {heard[i].Sure:F2}")));
            return heard;
        }

        /// <summary>"End here": what was said still counts, then the results.</summary>
        private void StopHere()
        {
            if (_speech.Listening) { WaitForTheLastWords(Then.End); return; }
            if (_part == Part.Explain && TooShort() == null) GradeExplanation();
            else if (_part == Part.Question)
            {
                if (TooShort() == null) GradeAnswer(); else Record(_talk.End(), null);
            }
            else if (_part == Part.Source) _ctx.FaceClass(true);   // they turned round to the lectern: the board comes to where they look now
            ShowResults();
        }

        /// <summary>A student asks about the biggest gap; when there is none left to ask about, the class says thank you.</summary>
        private void NextQuestion(string first = "")
        {
            _students?.Ask();
            if (_talk.Asked == null)
            {
                _part = Part.Thanks;
                Listen("");
                PlayerInput.TextEntryActive = false;
                _lectern.Close("See how you did >");
                if (_talk.Complete) _students?.Nod();
                _lectern.Heading = _concept.Question;
                string thanks = !_talk.Complete ? "Thank you! Some of it isn't clear to me yet, but that's all we wanted to ask."
                    : _talk.Points.All(p => p.Info.IsMistake ? !p.Said : p.State == IdeaState.OnTheirOwn) ? "That makes sense! I have no questions left." : "Now I get it. Thank you!";
                Say(thanks, ClassTalk.Thank(_lastSaid, _talk.Complete));
                return;
            }
            _part = Part.Question;
            Listen("Answer in your own words. Not sure? Go back to the source.");
            _lectern.Source(true, false);
            _lectern.Heading = Live ? _talk.Asked.Info.Ask : _concept.Question;   // a student who talks freely may put it in other words
            Say(first + _talk.Asked.Info.Ask, ClassTalk.AskAbout(_lastSaid, _talk.Asked.Info.Ask));
            Debug.Log($"[FeelTheMath] The class asks about {_concept.Id}.{_talk.Asked.Info.Id}");
        }

        /// <summary>Back to the source: the learner turns to the board, where the missing idea is explained.</summary>
        private void GoToSource()
        {
            if (_part != Part.Question) return;
            Record(_talk.Review(), null);
            Listen("");
            _part = Part.Source;
            Hush();
            PlayerInput.TextEntryActive = false;
            DrawSource(_talk.Asked.Info);
            _ctx.FaceClass(false);
            _ctx.Panel.Show("Back to the source", $"The class asked:\n\"{_talk.Asked.Info.Ask}\"\n\nRead the board until you could say it in your own words. Then turn round, or press Explain it again, and say it simpler than before.", Progress);
        }

        private void BackToTheClass()
        {
            if (_part != Part.Source) return;
            _part = Part.Question;
            _picture = null;
            DrawSteps();
            _ctx.FaceClass(true);
            _ctx.Panel.Show(Title, Instructions, Progress);
            Listen("Explain it again, simpler this time, in your own words.");
            _lectern.Source(true, false);
            ChooseWay(_lectern.Current, speakNow: false);
            _students?.AskAgain();
            Say(_talk.Asked.Info.Ask, ClassTalk.Read(_talk.Asked.Info.Ask));
        }

        /// <param name="heard">What the answers go by, or null when the learner gave none.</param>
        private void Record(List<Explanation.Answer> answers, Heard[] heard)
        {
            Tutor.RecordExplanation(_concept, answers, a =>
            {
                for (int i = 0; heard != null && i < heard.Length; i++)
                    if (_talk.Points[i].Info == a.Point && heard[i].Yes) return heard[i].Picked;
                return _readySentencesOnly;
            });
        }

        private string Progress => "Calculus 1  ·  teach the class";

        // ---------------------------------------------------------------- what the class does

        /// <param name="prompt">What a student is to say when the class can really talk, or null for just the text.</param>
        private void Say(string text, ClassTalk.Prompt? prompt = null)
        {
            _ctx.Phone?.Reframe(false);   // away from the keyboard: the question is above it
            if (!Live || prompt == null) { _class?.Hush(); Show(text); TextToSpeech.Say(text, _students == null ? 1 : _students.Voice); return; }
            TextToSpeech.Hush();
            _class.Say(prompt.Value, text, _students == null ? new Vector3(0, 1.6f, -4) : _students.Asker, _students == null ? 1 : _students.Voice, Show, YourTurn);
        }

        private void Hush()
        {
            TextToSpeech.Hush();
            _class?.Hush();
        }

        /// <summary>The student has finished. Whoever has been speaking to the class can just answer.</summary>
        private void YourTurn()
        {
            if (_part != Part.Question || !_conversation || !Live || _lectern.Current != Lectern.Way.Speak || _speech.Listening || _text.Length > 0) return;
            Started();
            StartSpeech();
        }

        /// <summary>The conversation, every frame: the class says hello once the server is there, and an answer ends with a pause.</summary>
        private void Converse(float dt)
        {
            if (_class == null) return;
            _class.Tick(dt);
            if (!Live) return;
            if (!_greeted)
            {
                _greeted = true;
                if (_part == Part.Explain && !_speech.Listening && _text.Length == 0 && _picked.Count == 0) Say(Opening, ClassTalk.Read(Opening));
            }
            if (_part != Part.Question || !_speech.Listening || _speech.Finishing || _then != Then.Nothing || _class.Quiet < AnswerPause || _speech.Text.Length == 0) return;
            _text = _speech.Text;
            string why = TooShort();
            if (why == null) Finished(); else _lectern.Hint = why;
        }

        private void Show(string text)
        {
            Vector3 eye = _side.InverseTransformPoint(_ctx.Head.position);
            Vector3 speaker = _students == null ? new Vector3(0, 1.8f, 4) : _side.InverseTransformPoint(_ctx.StepRoot.TransformPoint(_students.Asker));
            if (eye.z > speaker.z - 1) eye = new Vector3(0, eye.y, 0);
            _bubble.Show(text, eye, speaker);
        }

        /// <summary>The class reacts as soon as an idea, or a mistake, comes across.</summary>
        private void React()
        {
            bool nod = false, puzzled = false;
            for (int i = 0; i < _talk.Points.Count; i++)
            {
                var p = _talk.Points[i];
                if (!_live[i].Yes || !_reacted.Add(p.Info.Id)) continue;
                if (p.Info.IsMistake) puzzled |= !_talk.PutRight(p, _live); else nod |= p.State == IdeaState.Open;
            }
            if (puzzled) _students?.Puzzled(); else if (nod) _students?.Nod();
        }

        // ---------------------------------------------------------------- speaking, typing, picking

        private void PickWay(Lectern.Way way)
        {
            BackToTheClass();   // whoever turns round to the lectern has read enough
            ChooseWay(way, speakNow: true);
        }

        private void ChooseWay(Lectern.Way way, bool speakNow)
        {
            bool stop = _speech.Listening && !_speech.Finishing;
            _then = Then.Nothing;
            if (stop)
            {
                // The recognizer may still be working on the last words. Tick adds them when they come.
                _lectern.Listening = false;
                _speech.Finish();
            }
            else if (way == Lectern.Way.Speak) StopSpeech();
            _lectern.Show(way);
            _lectern.OfferOtherWays = false;
            PlayerInput.TextEntryActive = way == Lectern.Way.Keys;
            if (way == Lectern.Way.Keys) _typed.Open();
            if (_part == Part.Explain) _lectern.Prompt = FirstPrompt;
            _lectern.Status = _speech.Listening && way == Lectern.Way.Speak ? OneMoment : Help;
            _lectern.Hint = "";
            if (way == Lectern.Way.Speak && speakNow && !stop)
            {
                Started();
                StartSpeech();
            }
            Refresh();
        }

        private void StartSpeech()
        {
            Hush();   // or the microphone hears the student's question
            _conversation = true;
            _speech.Start(_text);
            _lectern.Listening = _wasListening = true;
            _micReady = false;
            _lectern.Status = OneMoment;
        }

        private void StopSpeech()
        {
            _wasListening = false;
            if (_then != Then.Nothing && _lectern != null) _lectern.Hint = "";   // nothing to wait for any more
            _then = Then.Nothing;
            if (_speech.Listening) { _speech.Stop(); _text = _speech.Text; }
            if (_lectern != null) _lectern.Listening = false;
        }

        /// <summary>The learner begins: whoever asked puts their hand down.</summary>
        private void Started()
        {
            _students?.HandDown();
            if (_part == Part.Explain) _bubble.Hide();
        }

        /// <summary>The learner goes on by hand: the words that came in so far stay, and a new one follows.</summary>
        private void GoOnByHand()
        {
            StopSpeech();
            if (_spoken && _text.Length > 0) _text = _text.TrimEnd() + " ";
            _spoken = false;
        }

        private void PressKey(string key)
        {
            BackToTheClass();
            GoOnByHand();
            if (key == "clear") _text = "";
            else if (key == "back") { if (_text.Length > 0) _text = _text.Substring(0, _text.Length - 1); }
            else if (key == "word") _text = _text.TrimEnd().Substring(0, _text.TrimEnd().LastIndexOf(' ') + 1);
            else if (!(key == " " && (_text.Length == 0 || _text.EndsWith(" ", StringComparison.Ordinal)))) _text += key;
            Started();
            Refresh();
        }

        private void PressWord(string word)
        {
            BackToTheClass();
            GoOnByHand();
            _text = _text.Substring(0, _text.LastIndexOf(' ') + 1) + word + " ";
            Started();
            Refresh();
        }

        private void PickCard(int i)
        {
            BackToTheClass();
            if (!_picked.Remove(i)) _picked.Add(i);
            Started();
            Refresh();
        }

        /// <summary>Words to finish the one being typed, the most common ones first.</summary>
        private IReadOnlyList<string> Suggestions()
        {
            string start = _text.Substring(_text.LastIndexOf(' ') + 1).ToLowerInvariant();
            if (start.Length == 0) return FirstWords;
            var found = new List<string>();
            foreach (var w in _model.Words)
            {
                if (w.Length <= start.Length || !w.StartsWith(start, StringComparison.Ordinal)) continue;
                found.Add(w);
                if (found.Count == 5) break;
            }
            return found;
        }

        // ---------------------------------------------------------------- every frame

        public override void Tick(LessonContext ctx, float dt)
        {
            _picture?.Tick(ctx.Time);
            if (_part == Part.Source || _part == Part.Results) return;
            _students?.Tick(ctx.Head, dt);
            Converse(dt);
            if (_part == Part.Thanks) return;

            _speech.Tick(dt);
            if (_wasListening)
            {
                if (_speech.Text != _text) { _text = _speech.Text; _spoken = _dirty = true; }
                if (!_speech.Listening && _then != Then.Nothing && (_hearing != null || _heardText != _text)) _nextHear = 0;   // first the model reads the last words, on its own thread
                else if (!_speech.Listening) { SpeechEnded(); if (_part == Part.Results || _part == Part.Thanks) return; }
                else if (!_speech.Finishing && _speech.Ready != _micReady)
                {
                    _micReady = _speech.Ready;
                    _lectern.Status = !_micReady ? OneMoment : _part == Part.Question && Live ? "Listening. Just answer: when you stop talking, the class replies."
                        : $"Listening. Pauses are fine. Press Stop to fix something, or {BigButton}.";
                }
            }
            bool typing = _lectern.Current == Lectern.Way.Keys;
            if (typing && _spoken && !_wasListening) { GoOnByHand(); _dirty = true; }
            string before = _text, typed = _typed.Apply(before, typing, out bool enter);
            if (typed != before)
            {
                GoOnByHand();
                _text = typed.StartsWith(before, StringComparison.Ordinal) ? _text + typed.Substring(before.Length) : typed;
                Started();
                Refresh();
            }
            if (typing && enter) { Finished(); return; }
            bool caret = typing && (ctx.Time * 2f) % 2f < 1.2f;
            if (caret != _caret) _lectern.Caret(_caret = caret);
            HearLive(ctx.Time);
            if (_dirty) Refresh();
        }

        private void SpeechEnded()
        {
            var then = _then;
            StopSpeech();
            _lectern.Status = _speech.Problem.Length > 0 ? _speech.Problem : Help;
            if (then == Then.End) StopHere();
            else if (then == Then.Grade)
            {
                string why = TooShort();
                if (why == null) { Finished(); return; }
                if (_lectern.Current == Lectern.Way.Speak) StartSpeech();   // they can just go on
                _lectern.Hint = why;
            }
            else _lectern.OfferOtherWays = _speech.Problem.Length > 0;
            Refresh();
        }

        /// <summary>Listens along while the learner speaks or types, on another thread so that the picture stays smooth.</summary>
        private void HearLive(float time)
        {
            if (_hearing != null)
            {
                if (!_hearing.IsCompleted) return;
                if (_hearing.IsFaulted) _live = null;
                else if (_hearingText == _heardText) { (_live, _technical) = _hearing.Result; React(); _dirty = true; }
                _hearing = null;
            }
            if (time < _nextHear || _text == _heardText) return;
            _nextHear = time + 0.4f;
            string text = _heardText = _hearingText = _text, asked = Asked;
            var concept = _concept;
            var model = _model;
            _hearing = Task.Run(() => (model.Hear(concept, text, asked), model.JargonIn(concept, text)));
        }

        /// <summary>Writes the words, the ideas that came across and the state of the buttons.</summary>
        private void Refresh()
        {
            _dirty = false;
            bool cards = _lectern.Current == Lectern.Way.Cards;
            var marks = new List<(int, int, bool)>();
            var said = _talk.Ideas.Where(p => p.State != IdeaState.Open).Select(p => p.Info.Name).ToList();
            if (_live != null && !cards)
                for (int i = 0; i < _live.Length; i++)
                {
                    if (!_live[i].Yes) continue;
                    var p = _talk.Points[i];
                    if (p.Info.IsMistake && _talk.PutRight(p, _live)) continue;   // named, and put right
                    marks.Add((_live[i].From, _live[i].To, p.Info.IsMistake));
                    if (!p.Info.IsMistake && p.State == IdeaState.Open) said.Add(p.Info.Name);
                }
            _lectern.Write(_text, marks);
            _lectern.Caret(_caret && _lectern.Current == Lectern.Way.Keys);
            _lectern.Understood(said, _talk.Ideas.Count(), _technical.Select(t => (t, _model.Jargon[t])).ToList());
            if (cards) _lectern.Sentences(_cards, _picked);
            if (_lectern.Current == Lectern.Way.Keys) _lectern.Suggest(Suggestions());
            if (_part == Part.Thanks) return;
            bool enough = TooShort() == null;
            if (enough && _then == Then.Nothing && _ctx.Time >= _hintUntil) _lectern.Hint = "";
            _lectern.Done(BigButton, enough || _speech.Listening || _text.Trim().Length > 0, enough);
        }

        private string BigButton => _part == Part.Question ? "Answer" : "I'm done";

        /// <summary>The A button does what the big button on screen does.</summary>
        public override bool OnNextPressed()
        {
            switch (_part)
            {
                case Part.Results: return false;
                case Part.Source: BackToTheClass(); return true;
                default: Finished(); return true;
            }
        }

        /// <summary>B leaves only while there is nothing to lose. From the source it leads back to the class.</summary>
        public override bool OnBackPressed()
        {
            if (_part == Part.Source) { BackToTheClass(); return true; }
            bool talking = _part == Part.Question || _part == Part.Explain &&
                (_text.Trim().Length > 0 || _picked.Count > 0 || _speech.Listening || _lectern.Current == Lectern.Way.Keys);   // whoever has the keyboard open is typing
            if (!talking) return false;
            _lectern.Hint = HowToLeave;   // the panel with the Back button is behind the learner now
            _hintUntil = _ctx.Time + BackGuard.Seconds;
            return true;
        }

        public override void Exit(LessonContext ctx)
        {
            StopSpeech();
            Hush();
            _class?.Dispose();
            _class = null;
            _typed.Dispose();
            _bubble.Dispose();
            _hearing = null;
            _picture = null;
        }

        // ---------------------------------------------------------------- the board

        private Vector3 At(float x, float y) => new Vector3(x, y, -0.01f);

        /// <summary>Behind the learner while they explain: how the method goes.</summary>
        private void DrawSteps()
        {
            _ctx.Board.ClearContent();
            var c = _ctx.Board.Content;
            Draw.Text(c, "If you can't explain it simply, you don't understand it well enough yet.", At(0, 0.55f), 0.036f, Palette.Muted);
            (string, string)[] steps =
            {
                ("1. Pick one concept", _concept.Question), ("2. Explain it simply", "To the class behind you, without formulas or technical words."),
                ("3. Find the gap", "What does the class ask? What did you skip?"), ("4. Back to the source", "Read about just that, then explain it again, simpler.")
            };
            float y = 0.34f;
            foreach (var (what, how) in steps)
            {
                Draw.Text(c, what, At(-0.95f, y), 0.045f, Palette.Highlight, TextAnchor.MiddleLeft);
                Draw.Text(c, how, At(-0.95f, y - 0.075f), 0.034f, Palette.Text, TextAnchor.MiddleLeft);
                y -= 0.22f;
            }
        }

        /// <summary>The section of Calculus 1 the concept belongs to. Its key names the unit and the section: calc1.u2.s1.</summary>
        private Section Lesson()
        {
            var parts = _concept.SkillKey.Split('.');
            return Calc1Course.Course.Unit(int.Parse(parts[1].Substring(1))).Sections[int.Parse(parts[2].Substring(1))];
        }

        private void DrawSource(ExplainPoint gap)
        {
            _ctx.Board.ClearContent();
            var c = _ctx.Board.Content;
            const float left = -1.09f, width = 1.06f;
            Draw.Text(c, gap.IsMistake ? "A common mix-up" : "The idea you're after", At(left, 0.61f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            var name = Draw.Text(c, "", At(left, 0.57f), 0.05f, gap.IsMistake ? Palette.Slope : Palette.Area, TextAnchor.UpperLeft);
            float y = 0.57f - Draw.Fit(name, gap.IsMistake ? $"Not true: {char.ToLowerInvariant(gap.Name[0])}{gap.Name.Substring(1)}" : gap.Name, width, 0.05f, 0.036f, maxLines: 2) - 0.04f;
            var review = Draw.Text(c, "", At(left, y), 0.038f, Palette.Text, TextAnchor.UpperLeft);
            y -= Draw.Fit(review, gap.Review, width, 0.038f, 0.03f, maxTall: 0.5f) + 0.05f;
            var lesson = Draw.Text(c, "", At(left, y), 0.029f, Palette.Muted, TextAnchor.UpperLeft);
            Draw.Fit(lesson, $"More about it in the lesson \"{Lesson().Title}\".", width, 0.029f, 0.024f, maxLines: 2);
            _picture = SourcePicture.For(_concept.Id, _ctx);
            WorldButton.Create(c, "Explain it again >", new Vector3(0.62f, -0.585f, -0.02f), new Vector2(0.62f, 0.11f), _ctx.Palette, BackToTheClass, 0.036f).Ready = true;
        }

        // ---------------------------------------------------------------- results

        private void ShowResults()
        {
            _talk.DropNamed();
            StopSpeech();
            Hush();
            PlayerInput.TextEntryActive = false;
            _part = Part.Results;
            _picture = null;
            _lectern.Root.gameObject.SetActive(false);
            _bubble.Hide();
            _students?.HandDown();
            DrawResults();
            _ctx.FaceClass(false);
            Completed = _talk.Complete;
            string next = _talk.Started ? "\n\nTeach it again to make it stick, pick another concept, or press Next." : "\n\nTeach it now, pick another concept, or press Next.";
            _ctx.Panel.Show(_concept.Title, (!_talk.Started
                ? "You stopped before you explained anything. The board shows what the class would like to hear about."
                : _talk.Complete ? "You explained it, and the class has no questions left. Your own words are on the board."
                : _talk.Asked == null ? "The class asked everything it wanted to, but some of it isn't clear yet. The board shows what is still missing."
                : "You stopped before every gap was closed. The board shows what is still missing.") + next, Progress);
        }

        private void DrawResults()
        {
            _ctx.Board.ClearContent();
            var c = _ctx.Board.Content;
            const float left = -1.09f, width = 1.22f, right = 0.27f, rightWidth = 0.84f;
            Draw.Text(c, _talk.Started ? "What came across" : "What the class would like to hear about", At(left, 0.61f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            float y = 0.565f;
            foreach (var p in _talk.Ideas)
            {
                bool said = p.State != IdeaState.Open;
                string how = p.State == IdeaState.OnTheirOwn ? "on your own" : p.State == IdeaState.WhenAsked ? "when a student asked" : p.State == IdeaState.AfterReview ? "after going back to the source" : "still missing";
                var name = Draw.Text(c, "", At(left, y), 0.033f, said ? Palette.Area : _talk.Started ? Palette.Slope : Palette.Text, TextAnchor.UpperLeft);
                Draw.Fit(name, p.Info.Name, width, 0.033f, 0.026f, maxLines: 1);
                var words = Draw.Text(c, "", At(left, y - 0.052f), 0.025f, Palette.Text, TextAnchor.UpperLeft);
                if (_talk.Started) Draw.Fit(words, said ? $"{how}: \"{p.Words}\"" : how, width, 0.025f, 0.02f, maxLines: 2);
                y -= 0.163f;
            }
            foreach (var p in _talk.Mistakes)
            {
                var t = Draw.Text(c, "", At(left, y), 0.027f, p.Cleared ? Palette.Text : Palette.Slope, TextAnchor.UpperLeft);
                Draw.Fit(t, (p.Cleared ? "Mix-up cleared up: " : "Mix-up: ") + p.Info.Name, width, 0.027f, 0.022f, maxLines: 1);
                y -= 0.055f;
            }
            if (_technicalUsed.Count > 0)
            {
                var t = Draw.Text(c, "", At(left, y), 0.025f, Palette.Muted, TextAnchor.UpperLeft);
                Draw.Fit(t, "Plainer next time: " + string.Join("; ", _technicalUsed.Take(3).Select(w => $"\"{w}\" is {_model.Jargon[w]}")), width, 0.025f, 0.02f, maxLines: 2);
            }

            Draw.Text(c, "Do you understand it? The model's answer", At(right, 0.61f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            double after = Estimate;
            if (double.IsNaN(after)) Draw.Text(c, "The student model isn't available.", At(right, 0.5f), 0.03f, Palette.Muted, TextAnchor.MiddleLeft);
            else DrawVerdict(c, right, rightWidth, after);

            WorldButton.Create(c, _talk.Started ? "Teach it again" : "Teach it now", new Vector3(right + 0.2f, -0.585f, -0.02f), new Vector2(0.4f, 0.1f), _ctx.Palette, Again, 0.03f);
            WorldButton.Create(c, "Another concept", new Vector3(right + 0.64f, -0.585f, -0.02f), new Vector2(0.4f, 0.1f), _ctx.Palette, () => FeelTheMathApp.Instance.OpenStep(BackTo), 0.03f).Ready = _talk.Complete;
        }

        private void DrawVerdict(Transform c, float x, float width, double after)
        {
            Verdict verdict = _talk.Conclude(after), alone = Explanation.Judge(after);
            var color = verdict == Verdict.Understood ? Palette.Area : verdict == Verdict.Almost ? Palette.Highlight : Palette.Slope;
            var headline = Draw.Text(c, "", At(x, 0.55f), 0.06f, color, TextAnchor.UpperLeft);
            Draw.Fit(headline, !_talk.Started ? "Explain it first." : verdict == Verdict.Understood ? "Yes, you do." : verdict == Verdict.Almost ? "Almost there." : "Not yet.", width, 0.06f, 0.04f, maxLines: 1);

            // The estimate before and after, on a line from 0 to 100%.
            const float y = 0.31f;
            float Along(double p) => x + 0.01f + (width - 0.02f) * (float)p;
            Draw.Line(c, Palette.Grid, 0.022f, At(Along(0), y), At(Along(1), y));
            Draw.Line(c, color, 0.022f, new Vector3(Along(0), y, -0.013f), new Vector3(Along(after), y, -0.013f));
            foreach (double limit in new[] { Explanation.AlmostFrom, Explanation.UnderstoodFrom })
            {
                Draw.Line(c, Palette.Chalk, 0.004f, new Vector3(Along(limit), y - 0.028f, -0.015f), new Vector3(Along(limit), y + 0.028f, -0.015f));
                Draw.Text(c, limit == Explanation.AlmostFrom ? "almost" : "yes", At(Along(limit) + 0.01f, y + 0.05f), 0.022f, Palette.Muted, TextAnchor.MiddleLeft);
            }
            Draw.Line(c, Palette.Chalk, 0.008f, new Vector3(Along(_before), y - 0.035f, -0.016f), new Vector3(Along(_before), y + 0.035f, -0.016f));
            var text = Draw.Text(c, "", At(x, y - 0.06f), 0.03f, Palette.Text, TextAnchor.UpperLeft);
            float tall = Draw.Fit(text, _talk.Started ? $"{SmartPractice.Percent(_before)} before this, {SmartPractice.Percent(after)} now." : $"{SmartPractice.Percent(after)} so far.", width, 0.03f, 0.024f, maxLines: 1);
            var why = Draw.Text(c, "", At(x, y - 0.06f - tall - 0.03f), 0.027f, Palette.Muted, TextAnchor.UpperLeft);
            string held = !_talk.Started ? (Tutor.Learner.Answers.Count == 0 ? "It has seen no answer of yours yet, so this is only its first guess.\n\n" : "")
                : verdict == alone ? "" : verdict == Verdict.Almost ? "High enough for a yes, but the class is still missing something. Close that gap first.\n\n"
                : "High enough for more, but no idea came across to the class yet.\n\n";
            Draw.Fit(why, held + $"This is the chance it gives you on a new question about {Lesson().Title.ToLowerInvariant()}. It counts everything you answered: in lessons, in tests, and each idea you explained here." +
                          "\n\nIt learned from simulated learners, so take it as a good guess, not as a grade.", width, 0.027f, 0.022f, maxTall: 0.56f);
        }

        private void Again()
        {
            foreach (var part in new[] { _side.gameObject, _lectern.Root.gameObject, _students == null ? null : _students.gameObject })
                if (part != null) part.SetActive(false);
            Exit(_ctx);
            Draw.Clear(_ctx.StepRoot);
            Enter(_ctx);
        }
    }
}
