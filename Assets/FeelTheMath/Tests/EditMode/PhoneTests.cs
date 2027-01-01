using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using FeelTheMath.Learning.Phone;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>The phone version's own rules: what fingers do, where its camera looks, and that no lesson asks for a trigger it doesn't have.</summary>
    public class PhoneTests
    {
        // ------------------------------------------------------------------ words

        private static string Scripts([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here), "..", "..", "Scripts");

        /// <summary>Every text in a source file, with the pieces of a long one put together.</summary>
        private static IEnumerable<string> Texts(string source)
        {
            source = Regex.Replace(source, @"^\s*///?.*$", "", RegexOptions.Multiline);
            source = Regex.Replace(source, "\"\\s*\\+\\s*(//[^\\n]*)?\\s*\\$?\"", "");
            foreach (Match m in Regex.Matches(source, "\"((?:[^\"\\\\\\n]|\\\\.)*)\""))
                yield return m.Groups[1].Value.Replace("\\n", "\n").Replace("\\\"", "\"");
        }

        /// <summary>Words that make no sense without a headset and its controllers.</summary>
        internal static readonly Regex HeadsetOnly = new Regex(
            @"\btrigger|\b(right|left) stick|(?<!round )[Ss]tick (up|down|left|right)|[Ee]mulator|[Cc]ontroller|[Hh]eadset|W A S D|W and S|[Pp]oint (anywhere |on |at (a|an|the|it|one|Back)\b)|\(B\)|[Pp]ress [AB]\b|\bB (stops|puts|leaves|goes)|\b[AB] = [Nnb]|[Ww]rist|[Tt]urn to the class|turn round|class behind you");

        [Test]
        public void NoLessonAsksAPhoneForATrigger()
        {
            var left = new List<string>();
            int changed = 0;
            foreach (var file in Directory.GetFiles(Path.Combine(Scripts(), "Runtime"), "*.cs", SearchOption.AllDirectories))
            foreach (var text in Texts(File.ReadAllText(file)))
            {
                if (text.StartsWith("[FeelTheMath]", StringComparison.Ordinal)) continue;   // the log
                string phone = PhoneWords.For(text);
                if (phone != text) changed++;
                if (HeadsetOnly.IsMatch(phone)) left.Add($"{Path.GetFileName(file)}: {phone}");
            }
            CollectionAssert.IsEmpty(left);
            Assert.Greater(changed, 35, "the sources were read");
        }

        /// <summary>A lesson that is changed later must not leave a sentence here that nobody says any more.</summary>
        [Test]
        public void EverySentenceForThePhoneIsStillSaid()
        {
            var all = Directory.GetFiles(Path.Combine(Scripts(), "Runtime"), "*.cs", SearchOption.AllDirectories).SelectMany(f => Texts(File.ReadAllText(f))).ToList();
            CollectionAssert.IsEmpty(PhoneWords.Sentences.Where(s => !all.Any(t => t.Contains(s))));
        }

        [Test]
        public void MathKeepsItsWords()
        {
            foreach (var text in new[]
                     { "The slope at the point at x = 2", "A plane needs a point and a normal", "[A x B] = 1 A + 2 B", "The rectangles stick out.", "f(x) = x^2 has its lowest point at 0.", "Press Next to go on." })
                Assert.AreEqual(text, PhoneWords.For(text));
            Assert.IsNull(PhoneWords.For(null));
        }

        [Test]
        public void SentencesReadWellOnAPhone()
        {
            Assert.AreEqual("Answer the question on the board: tap an answer.", PhoneWords.For("Answer the question on the board: point at an answer and pull the trigger."));
            Assert.AreEqual("Tap the board to add the next term. After the last one it starts over.\n\nLeft:",
                PhoneWords.For("Pull the trigger (or push the right stick up) to add the next term. Stick down takes one away.\n\nLeft:"));
            Assert.AreEqual("Riding. Tap Back to stop.", PhoneWords.For("Riding. Press B to stop."));
            Assert.AreEqual("Explain it as if nobody in the class has had calculus.", PhoneWords.For("Turn to the class and explain it as if nobody there has had calculus."));
            Assert.AreEqual("Then press Explain it again and say it simpler than before.", PhoneWords.For("Then turn round, or press Explain it again, and say it simpler than before."));
        }

        // ------------------------------------------------------------------ fingers

        private const float Frame = 1 / 60f;
        private TouchGestures _touch;

        [SetUp]
        public void Untouched() => _touch = new TouchGestures { StickMiddleX = 130, StickMiddleY = 12 };

        /// <summary>A screen of 150 by 68 mm: the column on the left 60, the round stick at the bottom right, buttons along the top.</summary>
        private static TouchZone Zone(float x, float y) => y > 60 ? TouchZone.Hud : x < 60 ? TouchZone.Side : x > 118 && y < 24 ? TouchZone.Stick : TouchZone.View;

        private void Touch(params Finger[] fingers) => _touch.Update(fingers, Frame, Zone, (x, _) => (int)(x / 20));

        [Test]
        public void AQuickTapIsOnePress()
        {
            Touch(new Finger(1, 90, 40));
            Assert.IsFalse(_touch.Held, "a second finger may follow");
            Touch(new Finger(1, 90.4f, 40, lifted: true));
            Assert.IsTrue(_touch.Held);
            Assert.AreEqual(90, _touch.X);
            Touch();
            Assert.IsFalse(_touch.Held);
            Assert.IsTrue(_touch.Tapped && _touch.Released);
            Touch();
            Assert.IsFalse(_touch.Tapped || _touch.Released || _touch.Held);
        }

        [Test]
        public void ADragGrabsWhereTheFingerLanded()
        {
            Touch(new Finger(1, 90, 40));
            Touch(new Finger(1, 92, 40));
            Assert.IsTrue(_touch.Held);
            Assert.AreEqual(90, _touch.X, "the press is where it landed");
            Touch(new Finger(1, 97, 41));
            Assert.AreEqual(97, _touch.X);
            Touch(new Finger(1, 99, 41, lifted: true));
            Assert.IsTrue(_touch.Released && !_touch.Tapped && !_touch.Held);
            Assert.IsFalse(_touch.Moving, "one finger leaves the picture alone");
        }

        [Test]
        public void AFingerThatRestsPresses()
        {
            for (int i = 0; i < 4; i++) Touch(new Finger(1, 90, 40));
            Assert.IsFalse(_touch.Held);
            for (int i = 0; i < 2; i++) Touch(new Finger(1, 90, 40));
            Assert.IsTrue(_touch.Held);
        }

        [Test]
        public void APinchNeverPresses()
        {
            Touch(new Finger(1, 80, 30));
            Touch(new Finger(1, 80, 30), new Finger(2, 100, 30));
            for (int i = 1; i <= 10; i++)
            {
                Touch(new Finger(1, 80 - i, 30), new Finger(2, 100 + i, 30));
                Assert.IsFalse(_touch.Held);
                Assert.IsTrue(_touch.Moving);
                Assert.Greater(_touch.Spread, 1);
            }
            Touch(new Finger(1, 70, 30, lifted: true), new Finger(2, 110, 30));
            for (int i = 0; i < 20; i++) { Touch(new Finger(2, 110 - i, 30)); Assert.IsFalse(_touch.Held || _touch.Moving, "the last finger does nothing until it is up"); }
            Touch(new Finger(2, 90, 30, lifted: true));
            Touch();
            Assert.IsFalse(_touch.Released || _touch.Tapped);
            Touch(new Finger(3, 90, 30));
            Touch(new Finger(3, 90, 30, lifted: true));
            Assert.IsTrue(_touch.Held, "and the next one presses again");
        }

        [Test]
        public void ASecondFingerLetsGoOfWhatIsHeld()
        {
            Touch(new Finger(1, 90, 40));
            Touch(new Finger(1, 95, 40));
            Assert.IsTrue(_touch.Held);
            Touch(new Finger(1, 95, 40), new Finger(2, 110, 40));
            Assert.IsFalse(_touch.Held || _touch.Released, "nothing is thrown or pressed by it");
        }

        /// <summary>Types keys as fast as two thumbs do: the next one goes down before the last one is up.</summary>
        [TestCase(20f, Description = "the calculator in the column")]
        [TestCase(80f, Description = "a keypad on the board")]
        public void TwoThumbsLoseNoKey(float left)
        {
            var pressed = new List<float>();
            void Next(params Finger[] fingers)
            {
                bool before = _touch.Held;
                Touch(fingers);
                if (_touch.Held && !before) pressed.Add(_touch.X);
            }
            for (int i = 0; i < 6; i++) Next(new Finger(1, left, 30));
            for (int i = 0; i < 3; i++) Next(new Finger(1, left, 30), new Finger(2, left + 20, 30));
            Next(new Finger(1, left, 30, lifted: true), new Finger(2, left + 20, 30));
            Next(new Finger(2, left + 20, 30));
            Next(new Finger(2, left + 20, 30, lifted: true));
            for (int i = 0; i < 2; i++) Next();
            for (int i = 0; i < 6; i++) Next(new Finger(3, left, 20));
            Next(new Finger(3, left, 20, lifted: true), new Finger(4, left + 10, 20));   // up and down in the same frame
            for (int i = 0; i < 6; i++) Next(new Finger(4, left + 10, 20));
            Next(new Finger(4, left + 10, 20, lifted: true));
            Next();
            CollectionAssert.AreEqual(new[] { left, left + 20, left, left + 10 }, pressed);
        }

        [Test]
        public void TheRoundStickWorksBesideAnotherFinger()
        {
            Touch(new Finger(1, 130, 16));
            Assert.AreEqual(0.5f, _touch.StickY, 1e-4f);
            Touch(new Finger(1, 130, 60), new Finger(2, 90, 40));
            Assert.AreEqual(1f, _touch.StickY, 1e-4f, "it stays held outside its circle, and goes no further than its edge");
            Touch(new Finger(1, 130, 60), new Finger(2, 96, 40));
            Assert.IsTrue(_touch.Held);
            Touch(new Finger(1, 130, 60, lifted: true), new Finger(2, 96, 40));
            Assert.AreEqual(0, _touch.StickY);
            Assert.IsTrue(_touch.Held);
        }

        [Test]
        public void WhileCarriedOneFingerLooksAroundAndATapStillPresses()
        {
            _touch.DragLooks = true;
            Touch(new Finger(1, 90, 40));
            for (int i = 0; i < 10; i++) Touch(new Finger(1, 90, 40));
            Assert.IsFalse(_touch.Held, "a slow finger may still begin to drag");
            Touch(new Finger(1, 95, 40));
            Assert.IsTrue(_touch.Moving && !_touch.Held);
            Assert.AreEqual((90f, 95f), (_touch.FromX, _touch.ToX));
            Touch(new Finger(1, 95, 40, lifted: true));
            Touch();
            Assert.IsFalse(_touch.Held || _touch.Released);
            Touch(new Finger(2, 90, 40));
            Touch(new Finger(2, 90, 40, lifted: true));
            Assert.IsTrue(_touch.Held);
        }

        [Test]
        public void FlatButtonsArePressedAtOnceAndOnce()
        {
            Touch(new Finger(1, 45, 64));
            Assert.AreEqual(2, _touch.HudPressed);
            Touch(new Finger(1, 45, 64));
            Assert.AreEqual(-1, _touch.HudPressed);
            Assert.IsFalse(_touch.Held);
        }

        // ------------------------------------------------------------------ the picture

        private static readonly PhoneFrame[] Frames = { PhoneFrame.Whole, new PhoneFrame(0.02, 0.02, 0.98, 0.86), new PhoneFrame(0.17, 0.03, 0.80, 0.97) };

        /// <summary>The board, the board with a bench below it, the lectern with the class behind it, and a narrow tower to the side.</summary>
        private static readonly double[][] Things = { new[] { -0.49, -0.39, 0.62, 0.36 }, new[] { -0.5, -0.72, 0.62, 0.36 }, new[] { -0.66, -0.47, 0.66, 0.42 }, new[] { 0.6, -0.2, 0.8, 0.9 } };

        [Test]
        public void TheLessonFillsTheFreePartOfThePicture()
        {
            foreach (var t in Things)
            foreach (var free in Frames)
            foreach (double aspect in new[] { 1.2, 1.31, 1.78, 2.22 })
            {
                var look = PhoneFraming.Fit(t[0], t[1], t[2], t[3], aspect, free, 10, 100);
                double tan = Math.Tan(look.Fov * Math.PI / 360), x0 = 9, x1 = -9, y0 = 9, y1 = -9;
                for (int c = 0; c < 4; c++)
                {
                    Assert.IsTrue(PhoneFraming.Project(look, t[c % 2 * 2], t[c / 2 * 2 + 1], 1, out double x, out double y));
                    x = (x / tan / aspect + 1) / 2; y = (y / tan + 1) / 2;
                    x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
                }
                string at = $"{string.Join(" ", t)} at {aspect}: {x0:F3} {y0:F3} {x1:F3} {y1:F3}";
                Assert.That(x0, Is.GreaterThan(free.Left - 0.002), at); Assert.That(x1, Is.LessThan(free.Right + 0.002), at);
                Assert.That(y0, Is.GreaterThan(free.Bottom - 0.002), at); Assert.That(y1, Is.LessThan(free.Top + 0.002), at);
                double used = Math.Max((x1 - x0) / (free.Right - free.Left), (y1 - y0) / (free.Top - free.Bottom));
                Assert.That(used, Is.GreaterThan(0.99), "as large as it can be: " + at);
            }
        }

        [Test]
        public void ThePictureFollowsTheFingers()
        {
            var look = new PhoneLook(4, 2, 50);
            const double aspect = 1.8;
            // What is under the finger, as a direction, before and after.
            (double x, double y, double z) Under(PhoneLook l, double u, double v)
            {
                double tan = Math.Tan(l.Fov * Math.PI / 360), a = Math.Atan((2 * u - 1) * tan * aspect) + l.Yaw * Math.PI / 180, b = Math.Atan((2 * v - 1) * tan) - l.Pitch * Math.PI / 180;
                return (Math.Sin(a), b, Math.Cos(a));
            }
            foreach (double spread in new[] { 1, 1.4, 0.8 })
            {
                var after = PhoneFraming.Drag(look, 0.7, 0.6, 0.5, 0.55, spread, aspect, 8, 90);
                var p = Under(look, 0.7, 0.6); var q = Under(after, 0.5, 0.55);
                Assert.AreEqual(p.x, q.x, 1e-9); Assert.AreEqual(p.y, q.y, 1e-9); Assert.AreEqual(p.z, q.z, 1e-9);
                Assert.AreEqual(spread, Math.Tan(25 * Math.PI / 180) / Math.Tan(after.Fov * Math.PI / 360), 1e-9);
            }
            for (int i = 0; i < 100; i++) look = PhoneFraming.Drag(look, 0.5, 0.2, 0.5, 0.8, 1.2, aspect, 8, 90);
            Assert.That(look.Fov, Is.EqualTo(8).Within(1e-6));
            Assert.That(look.Pitch, Is.InRange(-80.0, 80.0));
        }
    }
}
