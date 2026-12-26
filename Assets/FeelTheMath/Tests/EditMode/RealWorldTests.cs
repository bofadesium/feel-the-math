using System;
using FeelTheMath.Maths;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>The numbers behind the real-world scenarios, checked against plain calculus.</summary>
    public class RealWorldTests
    {
        [Test]
        public void MotionEstimatorFindsVelocityAndAcceleration()
        {
            // x = 1 + 0.5 t - 0.3 t^2: velocity 0.5 - 0.6 t, acceleration -0.6.
            var m = new MotionEstimator(0.8);
            for (double t = 0; t <= 2; t += 0.05) m.Add(t, 1 + 0.5 * t - 0.3 * t * t);
            Assert.IsTrue(m.Ready);
            Assert.AreEqual(1 + 0.5 * m.Time - 0.3 * m.Time * m.Time, m.Position, 1e-6);
            Assert.AreEqual(0.5 - 0.6 * m.Time, m.Velocity, 1e-6);
            Assert.AreEqual(-0.6, m.Acceleration, 1e-6);
        }

        [Test]
        public void MotionEstimatorIsCalmWhenAPersonStandsStill()
        {
            // 2 mm of tracking noise must not look like walking.
            var m = new MotionEstimator(0.8);
            var noise = new Random(1);
            for (double t = 0; t <= 5; t += 0.05)
            {
                m.Add(t, 1 + 0.002 * (2 * noise.NextDouble() - 1));
                if (!m.Ready) continue;
                Assert.Less(Math.Abs(m.Velocity), 0.05);
                Assert.Less(Math.Abs(m.Acceleration), 0.2);
            }
        }

        [Test]
        public void StoppingDistanceIsTheAreaUnderVelocity()
        {
            foreach (double speed in new[] { 5.0, 16.7, 33.3 })
            foreach (double brakes in new[] { 3.0, 9.0 })
            foreach (double reaction in new[] { 0.0, 1.5 })
            {
                var car = new Braking(speed, brakes, reaction);
                Assert.AreEqual(car.StopDistance, Calculus.Integrate(car.Velocity, 0, car.StopTime, 20000), 1e-3);
                Assert.AreEqual(car.StopDistance, car.Position(car.StopTime), 1e-9);
                Assert.AreEqual(car.StopDistance * 0.6, car.Position(car.TimeAt(car.StopDistance * 0.6)), 1e-9);
                Assert.IsTrue(double.IsInfinity(car.TimeAt(car.StopDistance + 1)));
            }
        }

        [Test]
        public void TwiceTheSpeedNeedsFourTimesTheBrakingDistance()
        {
            Assert.AreEqual(4 * new Braking(10, 7, 1).BrakingDistance, new Braking(20, 7, 1).BrakingDistance, 1e-9);
        }

        [Test]
        public void TheBestCutMakesTheBiggestBox()
        {
            foreach (var (length, width) in new[] { (40.0, 30.0), (30.0, 30.0), (30.0, 20.0) })
            {
                var box = new FoldedBox(length, width);
                Assert.AreEqual(0, box.Slope(box.BestCut), 1e-9);
                for (double x = 0; x <= box.MaxCut; x += 0.1) Assert.LessOrEqual(box.Volume(x), box.Volume(box.BestCut) + 1e-9);
                Assert.AreEqual(Calculus.Derivative(box.Volume, 3), box.Slope(3), 1e-4);
            }
        }

        [Test]
        public void DosesAddUpToAGeometricSeries()
        {
            var plan = new Dosing(200, 6, 6);
            Assert.AreEqual(0.5, plan.Kept, 1e-12);
            Assert.AreEqual(200 + 100 + 50, plan.Peak(3), 1e-9);
            Assert.AreEqual(400, plan.HighestPeak, 1e-9);
            Assert.AreEqual(200, plan.SteadyLow, 1e-9);
            Assert.AreEqual(plan.HighestPeak, plan.Peak(60), 1e-6);
            Assert.AreEqual(100, plan.Amount(6 - 1e-6), 1e-3);   // just before the second dose
            Assert.AreEqual(300, plan.Amount(6), 1e-9);          // and right after it
        }
    }
}
