using System;
using FeelTheMath.Core;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>A long explanation survives what speech recognizers do: stopping at every pause, hearing nothing, and failing now and then.</summary>
    public class LongSpeechTests
    {
        /// <summary>A recognizer that does what the test says.</summary>
        internal sealed class Scripted : IPhraseListener
        {
            public Action<string> Partial, Final, Error;
            public int Starts;
            public bool FinishAsked;

            public SpeechToText.State Current { get; set; } = SpeechToText.State.Idle;
            public bool CanRetry { get; private set; }

            public void Begin(Action<string> onPartial, Action<string> onFinal, Action<string> onError, bool patient)
            {
                Partial = onPartial; Final = onFinal; Error = onError;
                Starts++;
                Current = SpeechToText.State.Listening;
                Assert.IsTrue(patient);
            }

            public void Finish() => FinishAsked = true;
            public void Cancel() { Partial = Final = Error = null; Current = SpeechToText.State.Idle; }

            public void Hears(string text) { var f = Final; Current = SpeechToText.State.Idle; f(text); }
            public void Fails(string message, bool passing) { var e = Error; Current = SpeechToText.State.Idle; CanRetry = passing; e(message); }
        }

        private Scripted _ear;
        private LongSpeech _speech;

        [SetUp]
        public void Speak()
        {
            _ear = new Scripted();
            _speech = new LongSpeech(_ear);
            _speech.Start("");
        }

        private void Wait(float seconds) { for (float t = 0; t < seconds; t += 0.02f) _speech.Tick(0.02f); }

        [Test]
        public void ItGoesOnAfterEveryPause()
        {
            _ear.Partial("it is how"); _ear.Hears("it is how fast you go");
            Wait(0.05f);
            Assert.AreEqual(2, _ear.Starts, "the next phrase follows at once");
            _ear.Partial("right this second");
            Assert.AreEqual("it is how fast you go right this second", _speech.Text);
            _ear.Hears("");
            Assert.AreEqual("it is how fast you go right this second", _speech.Text, "an empty result doesn't take the words away");
            Assert.IsTrue(_speech.Listening);
        }

        [Test]
        public void TheLastWordsAreWaitedFor()
        {
            _ear.Partial("like the speedometer");
            _speech.Finish();
            Assert.IsTrue(_ear.FinishAsked);
            Assert.IsTrue(_speech.Listening && _speech.Finishing);
            _ear.Hears("like the speedometer in a car right now");
            Assert.IsFalse(_speech.Listening || _speech.Finishing);
            Assert.AreEqual("like the speedometer in a car right now", _speech.Text);
            Assert.AreEqual("", _speech.Problem);
            Wait(1);
            Assert.AreEqual(1, _ear.Starts, "nobody is talking any more");
        }

        [Test]
        public void FinishingBetweenTwoPhrasesNeedsNoWaiting()
        {
            _ear.Hears("it is a slope");
            _speech.Finish();
            Assert.IsFalse(_speech.Listening);
            Assert.AreEqual("it is a slope", _speech.Text);
        }

        [Test]
        public void APassingFaultDoesNotEndIt()
        {
            _ear.Partial("the smaller the step");
            _ear.Fails("Speech-to-text failed (error 11).", passing: true);
            Assert.AreEqual("the smaller the step", _speech.Text);
            Wait(1);
            Assert.AreEqual(2, _ear.Starts);
            _ear.Hears("the better");
            Assert.AreEqual("the smaller the step the better", _speech.Text);
        }

        [Test]
        public void AFaultThatStaysEndsItWithTheReason()
        {
            _ear.Partial("the smaller");
            _ear.Fails("This headset has no speech-to-text service. Type your answer instead.", passing: false);
            Assert.IsFalse(_speech.Listening);
            Assert.AreEqual("the smaller", _speech.Text);
            StringAssert.Contains("Use the keyboard or the ready sentences instead.", _speech.Problem);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ItStopsWhenNobodySaysAnything(bool asError)
        {
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(_speech.Listening, $"after {i} silences");
                if (asError) _ear.Fails("I didn't hear anything. Press Speak and try again.", passing: true); else _ear.Hears("");
                Wait(2);
            }
            Assert.IsFalse(_speech.Listening);
            Assert.AreEqual(5, _ear.Starts);
            StringAssert.StartsWith("I didn't hear anything", _speech.Problem);
        }

        [Test]
        public void WordsInANoisyRoomAreNoSilence()
        {
            for (int i = 0; i < 8; i++)
            {
                _ear.Partial("more");
                _ear.Fails("I couldn't make that out. Press Speak and try again.", passing: true);
                Wait(1);
            }
            Assert.IsTrue(_speech.Listening);
            Assert.AreEqual("more more more more more more more more", _speech.Text);
        }

        [Test]
        public void ItSaysWhenTheMicrophoneIsNotOpenYet()
        {
            _ear.Current = SpeechToText.State.Starting;
            Wait(0.1f);
            Assert.IsFalse(_speech.Ready);
            _ear.Current = SpeechToText.State.Listening;
            Wait(0.1f);
            Assert.IsTrue(_speech.Ready);
            _ear.Hears("a phrase");
            Wait(0.1f);
            Assert.IsTrue(_speech.Ready, "the moment between two phrases is too short to mention");
        }

        [Test]
        public void StoppingKeepsTheWords()
        {
            _ear.Hears("one");
            Wait(0.1f);
            _ear.Partial("two");
            _speech.Stop();
            Assert.AreEqual("one two", _speech.Text);
            Assert.AreEqual(SpeechToText.State.Idle, _ear.Current);
            _speech.Start(_speech.Text);
            _ear.Hears("three");
            Assert.AreEqual("one two three", _speech.Text);
        }
    }
}
