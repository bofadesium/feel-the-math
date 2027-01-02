using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Lessons.Graphing;
using NUnit.Framework;
using UnityEngine;

namespace FeelTheMath.Tests
{
    /// <summary>The phone version's screens. Like the others, these need Unity.</summary>
    public partial class ScreenTests
    {
        private void BuildPhoneRoom()
        {
            PhoneMode.On = true;   // ClearRoom switches it off
            BuildRoom();
        }

        /// <summary>A phone has no trigger, no B and no headset, so nothing on the screen may ask for them. Taps take other words, which must fit, too.</summary>
        [Test]
        public void OnAPhoneEveryStepFitsAndAsksForFingers()
        {
            BuildPhoneRoom();
            _app.ShowMenu();
            Check("Menu");
            CheckWords("Menu");
            foreach (var module in new List<ILessonModule>(ModuleCatalog.Modules))
            {
                Wipe();
                _app.StartModule(module);
                var steps = Get<IReadOnlyList<LessonStep>>(_app, "_steps");
                for (int i = 0; i < steps.Count; i++)
                {
                    if (i > 0) { Wipe(); Call(_app, "GoTo", i); }
                    Call(_app, "Update");
                    string screen = $"{module.Id} step {i + 1}, {steps[i].Title}";
                    CheckWords(screen);
                    Check(screen);
                }
            }
            NoProblems();
        }

        /// <summary>The grapher's upright console: its keys, graphs and sliders fit the phone's left column, whatever is drawn.</summary>
        [Test]
        public void OnAPhoneTheGraphersConsoleFits()
        {
            BuildPhoneRoom();
            var step = Open(new GrapherStep());
            Check("Empty calculator");
            foreach (var (label, text) in GrapherStep.Examples)
            {
                Call(step, "TryExample", text);
                Call(step, "ShowReadout");
                Check("Calculator, " + label);
                CheckWords("Calculator, " + label);
            }
            NoProblems();
        }

        /// <summary>The left column is the picture of a camera that hangs on the page it shows. It must outlive the calculator, or the column stays black.</summary>
        [Test]
        public void OnAPhoneTheColumnComesBackAfterTheCalculator()
        {
            BuildPhoneRoom();
            var side = Get<Camera>(_ctx.Phone, "_side");
            var step = Open(new GrapherStep());
            Call(_ctx.Phone, "LayOut", false);
            Assert.IsTrue(side.transform.IsChildOf(_ctx.StepRoot), "it shows the calculator");
            step.Exit(_ctx);
            Wipe();
            Assert.IsTrue(side, "the camera is gone with the calculator");
            Call(_ctx.Phone, "LayOut", false);
            Assert.AreSame(_ctx.Panel.Root, side.transform.parent, "it shows the lesson's text again");
        }

        /// <summary>Zoom to keys makes the calculator's keys larger, and all of them stay in the column.</summary>
        [Test]
        public void OnAPhoneTheCalculatorsKeysComeCloser()
        {
            BuildPhoneRoom();
            var side = Get<Camera>(_ctx.Phone, "_side");
            Open(new GrapherStep());
            var keys = Awake(_ctx.StepRoot.GetComponentInChildren<PhoneCloseUp>());
            Call(_ctx.Phone, "LayOut", false);
            float whole = side.orthographicSize;
            Set(_ctx.Phone, "_close", true);
            Call(_ctx.Phone, "LayOut", false);
            Assert.Less(side.orthographicSize, whole / 1.3f);
            for (int i = 0; i < 4; i++)
            {
                var corner = side.WorldToViewportPoint(keys.transform.TransformPoint(keys.Area.min + Vector2.Scale(keys.Area.size, new Vector2(i % 2, i / 2))));
                Assert.That(corner.x, Is.InRange(-0.01f, 1.01f));
                Assert.That(corner.y, Is.InRange(-0.01f, 1.01f));
            }
        }

        /// <summary>Who reads the board has the lectern with its keys behind them: there is nothing to zoom to.</summary>
        [Test]
        public void OnAPhoneOnlyKeysInFrontComeCloser()
        {
            BuildPhoneRoom();
            var lectern = new GameObject("Lectern").transform;
            lectern.SetParent(_ctx.StepRoot, false);
            var keys = Awake(PhoneCloseUp.Mark(lectern, new Rect(-0.5f, -0.2f, 1, 0.4f)));
            lectern.position = _ctx.Head.position + new Vector3(0, -0.4f, 0.6f);
            Assert.AreSame(keys, PhoneCloseUp.Current(null, _ctx.Head.position));
            lectern.position = _ctx.Head.position + new Vector3(0, -0.4f, -0.6f);
            Assert.IsNull(PhoneCloseUp.Current(null, _ctx.Head.position));
        }

        /// <summary>After a walk the next page is straight ahead again on a phone. In the headset everyone stays where they stand.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void AfterAWalkOnlyAPhoneStartsInTheMiddle(bool phone)
        {
            if (phone) BuildPhoneRoom(); else BuildRoom();
            _app.StartModule(ModuleCatalog.Modules[0]);
            _ctx.Input.Rig.position += new Vector3(0.6f, 0, 0.9f);
            _app.ShowMenu();
            var at = _ctx.Stage.InverseTransformPoint(_ctx.Head.position);
            Assert.AreEqual(phone ? 0 : 0.6f, at.x, 1e-3f);
            Assert.AreEqual(phone ? 0 : 0.9f, at.z, 1e-3f);
        }

        /// <summary>Outside Play mode Unity doesn't tell a new component that it is on.</summary>
        private static PhoneCloseUp Awake(PhoneCloseUp mark)
        {
            Call(mark, "OnEnable");
            return mark;
        }

        private void CheckWords(string screen)
        {
            foreach (var root in new[] { _ctx.Board.Root, _ctx.Panel.Root, _ctx.StepRoot })
            foreach (var t in root.GetComponentsInChildren<TextMesh>())
            {
                var word = PhoneTests.HeadsetOnly.Match(t.text);
                if (word.Success) _problems.Add($"{screen}: \"{word.Value}\" on a phone: {t.text.Replace("\n", " ")}");
            }
        }
    }
}
