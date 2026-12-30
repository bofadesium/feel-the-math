using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Lessons.Teaching;
using NUnit.Framework;
using UnityEngine;

namespace FeelTheMath.Tests
{
    /// <summary>The spoken conversation with the class, against a speech server that does what the test says.</summary>
    public class ClassTalkTests
    {
        internal sealed class Line : ITextLine
        {
            private readonly Queue<string> _in = new Queue<string>();
            public readonly List<string> Sent = new List<string>();
            public bool Connecting => false;
            public bool Open { get; set; } = true;
            public void Send(string text) => Sent.Add(text);
            public bool Next(out string text) { bool any = _in.Count > 0; text = any ? _in.Dequeue() : null; return any; }
            public void Dispose() => Open = false;

            public void Says(string json) => _in.Enqueue(json.Replace('\'', '"'));
            public void Connects() { Says("{'type':'session.created','session':{'id':'s'}}"); Says("{'type':'session.updated','session':{'id':'s'}}"); }
            public void Hears(string words)
            {
                Says("{'type':'input_audio_buffer.speech_started','item_id':'i'}");
                Says("{'type':'input_audio_buffer.speech_stopped','item_id':'i'}");
                Says($"{{'type':'conversation.item.input_audio_transcription.completed','item_id':'i','transcript':'{words}'}}");
            }
            public void Begins(string id) => Says($"{{'type':'response.created','response':{{'id':'{id}','status':'in_progress'}}}}");
            public void Speaks(string id, string words)
            {
                Says($"{{'type':'response.output_audio_transcript.delta','response_id':'{id}','delta':'{words}'}}");
                Says($"{{'type':'response.output_audio.delta','response_id':'{id}','delta':'AAD/fwCA'}}");
            }
            public void Ends(string id, string status = "completed") => Says($"{{'type':'response.done','response':{{'id':'{id}','status':'{status}'}}}}");
            public void Answers(string id, string words) { Begins(id); Speaks(id, words); Ends(id); }
            public int Asked => Sent.Count(s => s.Contains("response.create\""));
            public string LastAsked => Sent.Last(s => s.Contains("response.create\""));
        }

        internal sealed class Mic : ISoundSource
        {
            public int Pieces, Opened;
            public bool On;
            public string Problem { get; set; }
            public void Open() { On = true; Opened++; Pieces = 1; }
            public void Close() => On = false;
            public bool Read(float[] piece) => On && Pieces-- > 0;
        }

        internal sealed class Voice : IVoice
        {
            public readonly List<float> Heard = new List<float>();
            public bool Silent { get; set; } = true;
            public void Begin(Vector3 where, float pitch) => Heard.Clear();
            public void Add(float[] sound) => Heard.AddRange(sound);
            public void Stop() { }
        }

        private Line _line;
        private SpeechServer _server;
        private Mic _mic;
        private LongSpeechTests.Scripted _own;
        private ServerEar _ear;
        private LongSpeech _speech;

        [SetUp]
        public void Connect()
        {
            _line = new Line();
            _server = new SpeechServer(_line);
            _mic = new Mic();
            _own = new LongSpeechTests.Scripted();
            _ear = new ServerEar(_server, _mic, () => _own);
            _speech = new LongSpeech(_ear);
            _line.Connects();
            _server.Tick();
        }

        private void Wait(float seconds) { for (float t = 0; t < seconds; t += 0.05f) { _server.Tick(); _ear.Tick(0.05f); _speech.Tick(0.05f); } }

        [Test]
        public void TheServerOnlyAnswersWhenAsked()
        {
            Assert.IsTrue(_server.Ready);
            StringAssert.Contains("\"create_response\":false", _line.Sent.Single());
        }

        [Test]
        public void PhrasesJoinAndTheMicrophoneStaysOpenBetweenThem()
        {
            _speech.Start("");
            Wait(0.1f);
            Assert.IsTrue(_speech.Ready);
            Assert.IsTrue(_line.Sent.Any(s => s.Contains("input_audio_buffer.append")), "the server gets the sound");
            _line.Hears("it is how fast you go"); Wait(0.2f);
            _line.Hears("right this second"); Wait(0.2f);
            Assert.AreEqual("it is how fast you go right this second", _speech.Text);
            Assert.AreEqual(1, _mic.Opened);
            _speech.Stop();
            Assert.IsFalse(_mic.On);
        }

        [Test]
        public void TheLastWordsStillComeAfterTheButton()
        {
            _speech.Start("");
            _line.Says("{'type':'input_audio_buffer.speech_started'}");
            Wait(0.2f);
            _speech.Finish();
            Assert.IsFalse(_mic.On, "nothing more is recorded");
            Wait(2);
            Assert.IsTrue(_speech.Listening, "the server is still writing");
            _line.Says("{'type':'input_audio_buffer.speech_stopped'}");
            _line.Says("{'type':'conversation.item.input_audio_transcription.completed','transcript':'at one instant'}");
            Wait(0.2f);
            Assert.IsFalse(_speech.Listening);
            Assert.AreEqual("at one instant", _speech.Text);
        }

        [Test]
        public void TheAppsOwnRecognizerTakesOverWhenTheServerGoes()
        {
            _speech.Start("");
            Wait(0.1f);
            _line.Hears("it is how fast you go"); Wait(0.2f);
            _line.Open = false;
            Wait(1);
            Assert.IsFalse(_mic.On);
            Assert.AreEqual(1, _own.Starts);
            _own.Hears("right this second");
            Assert.AreEqual("it is how fast you go right this second", _speech.Text);
        }

        [Test]
        public void WithoutAServerTheAppsOwnRecognizerListens()
        {
            _line.Open = false;
            _server.Tick();
            _speech.Start("");
            Assert.AreEqual(1, _own.Starts);
            Assert.AreEqual(0, _mic.Opened);
        }

        [Test]
        public void NobodyHearsAReplyThatWasDropped()
        {
            string words = ""; int done = 0; var sound = new List<float>();
            _server.ReplyWords = w => words += w; _server.ReplyDone = _ => done++; _server.ReplySound = s => sound.AddRange(s);
            _server.Ask("you", new[] { "one \"quoted\"\nline" });
            StringAssert.Contains("one \\\"quoted\\\"\\nline", _line.LastAsked);
            _server.Ask("you", new[] { "two", "three", "four" });   // before the server has begun the first
            Assert.AreEqual(1, _line.Sent.Count(s => s.Contains("response.cancel")));
            StringAssert.Contains("{\"type\":\"message\",\"role\":\"assistant\",\"content\":[{\"type\":\"output_text\",\"text\":\"three\"}]}", _line.LastAsked);
            _line.Begins("a"); _line.Speaks("a", "old"); _line.Ends("a", "cancelled");
            _line.Answers("b", "new");
            _server.Tick();
            Assert.AreEqual("new", words);
            Assert.AreEqual(1, done);
            Assert.AreEqual(3, sound.Count);
            Assert.AreEqual(1f, sound[1], 0.001f); Assert.AreEqual(-1f, sound[2], 0.001f);
        }

        [Test]
        public void TheBubbleShowsOnlyWhatFits()
        {
            Assert.AreEqual("Wow, that's neat.", ClassTalk.Tidy(" *Wow*, that\u2019s neat. \U0001F600"));
            Assert.AreEqual("You haven't moved. It isn't far.", ClassTalk.Tidy("You haven' t moved. It isn'nt far."));
            string last = "So what happens if the hill gets steeper?";
            string tidy = ClassTalk.Tidy(string.Concat(Enumerable.Repeat("I really like the example with the car. ", 6)) + last);
            Assert.LessOrEqual(tidy.Length, 190);
            StringAssert.EndsWith(last, tidy);
        }
    }

    public partial class ScreenTests
    {
        private (ClassTalkTests.Line line, ClassTalkTests.Mic mic) TalkTo(TeachStep step)
        {
            var line = new ClassTalkTests.Line();
            var mic = new ClassTalkTests.Mic();
            var server = new SpeechServer(line);
            Call(step, "Join", new ClassTalk(server, new ServerEar(server, mic, () => new LongSpeechTests.Scripted()), new ClassTalkTests.Voice()));
            return (line, mic);
        }

        [Test]
        public void ALearnerTalksWithTheClass() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var step = Teach("derivative");
            var talk = Get<Explanation>(step, "_talk");
            var (line, mic) = TalkTo(step);
            line.Connects();
            Wait(step, 0.2f);
            Assert.AreEqual(1, line.Asked, "the class says hello");
            line.Answers("r1", "What is a derivative?");
            Wait(step, 0.3f);
            Assert.AreEqual("What is a derivative?", Bubble);
            Assert.AreEqual(0, mic.Opened, "the learner opens the microphone the first time");

            PressButton("Speak");
            line.Hears("it is what your speedometer reads at one exact instant and it is how steep the curve is at that point");
            Wait(step, 4);
            Assert.IsNull(talk.Asked, "an explanation may have pauses");
            PressButton("I'm done");
            WaitFor(step, () => talk.Asked != null, "the class asks");
            Assert.AreEqual("shrink", talk.Asked.Info.Id);
            WaitFor(step, () => line.Asked == 2, "out loud");
            StringAssert.Contains("speedometer", line.LastAsked);
            StringAssert.Contains(SpeechServer.Quote(talk.Asked.Info.Ask).Trim('"'), line.LastAsked);
            Assert.IsFalse(mic.On, "the microphone doesn't hear the student");

            line.Answers("r2", "My speedometer! But how do you get it?");
            WaitFor(step, () => mic.On, "the learner can just answer");
            Assert.IsTrue(Lines("Console").Contains(talk.Asked.Info.Ask), "the question itself stays on the lectern");
            line.Hears("you measure the distance over a smaller and smaller bit of time");
            WaitFor(step, () => line.Asked == 3, "a pause ends the answer");
            CollectionAssert.AreEqual(new[] { "instant 1 Explain", "slope 1 Explain", "shrink 1 Explain" }, Recorded);
            PressButton("End here");
            Assert.IsFalse(mic.On);
            NoProblems();
        });

        [Test]
        public void AStudentWhoCantSpeakAsksInWriting() => ForgetfulTutor(() =>
        {
            BuildRoom();
            foreach (bool gone in new[] { false, true })
            {
                var step = Teach("derivative");
                var talk = Get<Explanation>(step, "_talk");
                var (line, _) = TalkTo(step);
                line.Connects();
                Wait(step, 0.1f);
                line.Answers("r1", "Hello!");
                Wait(step, 0.2f);
                Set(step, "_text", "it is what your speedometer reads at one exact instant");
                PressButton("Keyboard");
                Wait(step, 0.1f);
                PressButton("I'm done");
                Assert.AreEqual(2, line.Asked);
                if (gone) line.Open = false;
                Wait(step, gone ? 0.2f : 12.5f);
                Assert.AreEqual(talk.Asked.Info.Ask, Bubble, gone ? "the server went away" : "it never answered");
            }
            NoProblems();
        });
    }
}
