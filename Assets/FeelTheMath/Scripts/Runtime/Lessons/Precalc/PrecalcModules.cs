using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Learning.Precalc;
using FeelTheMath.Lessons.Calc1;
using FeelTheMath.Lessons.Graphing;

namespace FeelTheMath.Lessons.Precalc
{
    /// <summary>
    /// Pre-calculus as a mastery course, aimed at one thing: being ready for Calculus 1. Listed before Calculus 1
    /// on the menu, but Calculus 1 stays open to anyone. The final exam is the Calc 1 readiness check.
    /// </summary>
    [Course]
    public sealed class PrecalcMasteryCourse : MasteryCourse
    {
        public PrecalcMasteryCourse() : base(PrecalcCourse.Course, Activities) { }

        public override string Tagline => "Get ready for Calculus 1, one skill at a time.";
        public override int Order => 0;
        public override string ChallengeName => "Calc 1 readiness check";
        public override IReadOnlyList<string> PlannedUnits => PrecalcCourse.PlannedUnits;
        // While Unit 1 is the only unit, the readiness check uses its whole exam pool (6 questions) rather than 3.
        public override int ExamQuestionsPerUnit => UnitCount == 1 ? 6 : base.ExamQuestionsPerUnit;

        /// <summary>Hands-on steps after a section's idea, keyed by (unit, section index).</summary>
        private static readonly Dictionary<(int unit, int section), Func<LessonStep[]>> Activities = new Dictionary<(int, int), Func<LessonStep[]>>
        {
            [(1, 0)] = () => new LessonStep[] { new SlopeRampStep(), new RideTheSlopeStep() },
            [(1, 1)] = () => new LessonStep[] { new LineMatchStep() },
            [(1, 3)] = () => new LessonStep[] { new WalkTheGraphStep() },
            [(1, 4)] = () => new LessonStep[] { new SecantStep(squeeze: false) },
            [(1, 5)] = () => new LessonStep[] { new SecantStep(squeeze: true), PrecalcSteps.HillIn3D() },
        };
    }

    /// <summary>
    /// The pre-calc demo (about 5 minutes): the hands-on steps of Unit 1 back to back, from the slope of a
    /// ramp to the slope at a single point, which is exactly where Calculus 1 begins.
    /// </summary>
    [LessonModule]
    public sealed class PrecalcIntroModule : ILessonModule
    {
        public string Id => "precalc.intro";
        public string Title => "Lines in your hands";
        public string Subject => "Pre-calculus";
        public string Summary => "Tilt a ramp, ride a slope, match lines to stars and walk a graph, up to the edge of calculus.";
        public int Order => -1;

        public IReadOnlyList<LessonStep> CreateSteps() => new LessonStep[]
        {
            new TextStep("Ready for calculus?",
                "Calculus is the math of change, and it's built on one pre-calc idea: slope.\n\n" +
                "In the next few minutes you'll feel slope with your hands, then push it one step further, into calculus.\n\n" +
                "Controls: point with the controller and hold the trigger to grab things on the board. A = Next, B = Back. " +
                "The left stick walks.\n\nIn the PICO Emulator: the mouse points, a click is the trigger, Delete = A, Space = B, and W A S D walk."),
            new SlopeRampStep(),
            new RideTheSlopeStep(),
            new LineMatchStep(),
            new WalkTheGraphStep(),
            new SecantStep(squeeze: false),
            new SecantStep(squeeze: true),
            PrecalcSteps.HillIn3D(),
            new TextStep("What you just felt",
                "1. Slope is rise over run.\n" +
                "2. In y = mx + b, m tilts the line and b slides it.\n" +
                "3. On a curve, a secant's slope is the average rate of change.\n" +
                "4. Squeeze the secant into the tangent: its slope is the derivative.\n\n" +
                "That's where Calculus 1 begins. For practice with these ideas, open Unit 1 of Pre-calculus on the menu."),
        };
    }

    /// <summary>Steps shared by the Pre-calculus unit and the intro.</summary>
    internal static class PrecalcSteps
    {
        /// <summary>"Explore in 3D": the secant lesson's hill opened in the graphing calculator.</summary>
        public static LessonStep HillIn3D() => new GrapherStep("The hill in 3D",
            "The hill from the secant lesson, now in 3D: the blue surface is the hill, the orange curve runs along its ridge, and the green line is the tangent at P (slope 1.2).\n\n" +
            "Press Step inside to stand on it. Walk up to P, follow the arrow uphill, and drop balls to see which way is down: slope in 3D is where calculus goes next.",
            LessonGraphs.SecantHill3D)
        {
            WorldStart = (LessonGraphs.HillStartX, LessonGraphs.HillStartY),
            WorldFacing = (0, 1),
        };
    }
}
