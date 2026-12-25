using System.Collections.Generic;
using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.RealWorld
{
    /// <summary>
    /// Everyday situations to play with: each has something to look at, numbers to change, a graph that answers at once
    /// and a goal to reach. The first page is a list; Next and Back go through them in order.
    /// </summary>
    [LessonModule]
    public sealed class RealWorldModule : ILessonModule
    {
        public string Id => "world.scenarios";
        public string Title => "Real-world math";
        public string Subject => "Calculus 1 and 2";
        public string Summary => "Your own walk, a braking car, a box, a tank, medicine: change the numbers and see.";
        public int Order => 10;

        public IReadOnlyList<LessonStep> CreateSteps() => new LessonStep[]
        {
            new ScenarioListStep(
                ("Walk it", "Calculus 1", "Your displacement, velocity and acceleration, live as you move."),
                ("Stop the car", "Calculus 1", "Speed, brakes, reaction time: will it stop before the crossing?"),
                ("Fold a box", "Calculus 1", "Cut the corners of a sheet of card to hold as much as you can."),
                ("Fill a tank", "Calculus 1", "Work the tap: the area under the flow is the water in the tank."),
                ("Time the doses", "Calculus 2", "Repeated doses are a geometric series. Keep it in the safe range.")),
            new WalkStep(), new StopTheCarStep(), new FoldABoxStep(), new FillATankStep(), new TimeTheDosesStep(),
        };
    }

    /// <summary>The list of scenarios. The button in row i opens step i + 1 of the lesson.</summary>
    public sealed class ScenarioListStep : LessonStep
    {
        private readonly (string title, string course, string about)[] _rows;
        public ScenarioListStep(params (string, string, string)[] rows) { _rows = rows; Completed = true; }

        public override string Title => "Pick a situation";
        public override string Instructions =>
            "Calculus is how we describe things that change: a walk, a braking car, water filling a tank.\n\n" +
            "Each situation has numbers you can change and a goal to reach. Point at one and pull the trigger, or press Next to go through them all.";

        public override void Enter(LessonContext ctx)
        {
            var c = ctx.Board.Content;
            float y = 0.5f;
            for (int i = 0; i < _rows.Length; i++)
            {
                int step = i + 1;
                var (title, course, about) = _rows[i];
                WorldButton.Create(c, title, new Vector3(-0.76f, y, -0.02f), new Vector2(0.64f, 0.14f), ctx.Palette, () => FeelTheMathApp.Instance.OpenStep(step), 0.036f);
                Draw.Text(c, course, new Vector3(-0.38f, y + 0.035f, -0.01f), 0.024f, Palette.Highlight, TextAnchor.MiddleLeft);
                Draw.Text(c, about, new Vector3(-0.38f, y - 0.025f, -0.01f), 0.029f, Palette.Text, TextAnchor.MiddleLeft);
                y -= 0.24f;
            }
        }
    }
}
