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
