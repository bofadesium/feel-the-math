using System;
using FeelTheMath.Learning.Graphing;
using FeelTheMath.Learning.Precalc;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>The ride-the-slope numbers: the track really has the slope, steeper is faster, and motion is smooth.</summary>
    public class SlopeRideTests
    {
        [TestCase(-0.5)]
        [TestCase(2.0)]
        [TestCase(0.25)]
        public void TrackDropOverRunIsTheSlopeSize(double m)
        {
            Assert.AreEqual(Math.Abs(m), SlopeRide.Drop(m) / SlopeRide.Run(m), 1e-9);
            Assert.AreEqual(SlopeRide.TrackLength, Math.Sqrt(Math.Pow(SlopeRide.Run(m), 2) + Math.Pow(SlopeRide.Drop(m), 2)), 1e-9);
        }

        [Test]
        public void SteeperIsFasterAndTheSignDoesNotMatter()
        {
            Assert.Greater(SlopeRide.CruiseSpeed(2), SlopeRide.CruiseSpeed(-0.5));
            Assert.Less(SlopeRide.Duration(2), SlopeRide.Duration(-0.5));
            Assert.AreEqual(SlopeRide.CruiseSpeed(0.5), SlopeRide.CruiseSpeed(-0.5), 1e-12);
            Assert.LessOrEqual(SlopeRide.CruiseSpeed(1000), SlopeRide.MaxSpeed);
        }

        [Test]
        public void FlatDoesNotMoveAndVerticalCannotBeRidden()
        {
            Assert.AreEqual(0, SlopeRide.CruiseSpeed(0));
            Assert.AreEqual(0, SlopeRide.Duration(0));
            Assert.AreEqual(0, SlopeRide.Distance(0, 5));
            Assert.IsFalse(SlopeRide.CanRide(0));
            Assert.IsTrue(SlopeRide.CanRide(2));
        }

        [TestCase(-0.5)]
        [TestCase(2.0)]
        public void RideStartsAtRestEndsAtTheBottomAndNeverJumps(double m)
        {
            double total = SlopeRide.Duration(m);
            Assert.AreEqual(0, SlopeRide.Distance(m, 0), 1e-12);
            Assert.AreEqual(SlopeRide.TrackLength, SlopeRide.Distance(m, total), 1e-9);
            Assert.AreEqual(0, SlopeRide.Speed(m, 0), 1e-12);
            Assert.AreEqual(0, SlopeRide.Speed(m, total), 1e-12);

            // Distance only grows, with no jump bigger than top speed allows in one 72 Hz frame.
            double dt = 1.0 / 72, prev = 0;
            for (double t = dt; t <= total + dt; t += dt)
            {
                double d = SlopeRide.Distance(m, t);
                Assert.GreaterOrEqual(d, prev - 1e-12);
                Assert.LessOrEqual(d - prev, SlopeRide.MaxSpeed * dt + 1e-9);
                prev = d;
            }
        }

        [Test]
        public void LessonGraphsAllParse()
        {
            Assert.LessOrEqual(LessonGraphs.SecantHill3D.Length, 4, "the calculator has 4 graph slots");
            foreach (var line in LessonGraphs.SecantHill3D) Assert.DoesNotThrow(() => GraphEntry.Parse(line), line);
            // The tangent really touches the hill at P with the hill's slope there.
            double f(double x) => 4 - 0.4 * (x - 3) * (x - 3);
            Assert.AreEqual(f(1.5), 1.2 * 1.5 + 1.3, 1e-12);
            Assert.AreEqual(1.2, (f(1.5 + 1e-6) - f(1.5 - 1e-6)) / 2e-6, 1e-6);
        }
    }
}
