using System;
using FeelTheMath.Maths;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    public class CalculusTests
    {
        [Test]
        public void DerivativeOfSineIsCosine()
        {
            for (double x = 0; x < 6; x += 0.5)
                Assert.AreEqual(Math.Cos(x), Calculus.Derivative(Math.Sin, x), 1e-6);
        }

        [Test]
        public void RiemannSumApproachesIntegral()
        {
            Func<double, double> f = x => x * x;
            double exact = 9.0; // integral of x^2 on [0, 3]
            double prevGap = double.MaxValue;
            foreach (int n in new[] { 2, 4, 8, 16, 32, 64 })
            {
                double gap = Math.Abs(Calculus.RiemannSum(f, 0, 3, n) - exact);
                Assert.Less(gap, prevGap, $"n={n} should be closer than the previous count");
                prevGap = gap;
            }
            Assert.Less(prevGap, 0.01);
        }

        [Test]
        public void LeftAndRightRulesBracketAnIncreasingFunction()
        {
            Func<double, double> f = x => Math.Exp(x);
            double exact = Math.E - 1;
            Assert.Less(Calculus.RiemannSum(f, 0, 1, 10, RiemannRule.Left), exact);
            Assert.Greater(Calculus.RiemannSum(f, 0, 1, 10, RiemannRule.Right), exact);
        }

        [Test]
        public void SimpsonIsExactForCubics()
        {
            Assert.AreEqual(4.0, Calculus.Integrate(x => x * x * x, 0, 2, 4), 1e-12);
        }

        [Test]
        public void CylinderVolume()
        {
            // radius 0.5, length 2  ->  pi * 0.25 * 2
            Assert.AreEqual(Math.PI * 0.5, Calculus.VolumeOfRevolution(_ => 0.5, 0, 2), 1e-9);
        }

        [Test]
        public void ConeVolume()
        {
            // r = x on [0, 1]  ->  pi / 3
            Assert.AreEqual(Math.PI / 3, Calculus.VolumeOfRevolution(x => x, 0, 1), 1e-9);
        }

        [Test]
        public void SweptVolumeIsAFractionOfTheFullSolid()
        {
            double full = Calculus.VolumeOfRevolution(_ => 1, 0, 1);
            Assert.AreEqual(full / 2, Calculus.SweptVolume(_ => 1, 0, 1, Math.PI), 1e-9);
            Assert.AreEqual(full, Calculus.SweptVolume(_ => 1, 0, 1, 10), 1e-9);
            Assert.AreEqual(0, Calculus.SweptVolume(_ => 1, 0, 1, -1), 1e-12);
        }

        [Test]
        public void SlopeEstimatorRecoversSpeed()
        {
            var s = new SlopeEstimator(1.0);
            for (int i = 0; i <= 100; i++)
            {
                double t = i * 0.02;
                s.Add(t, 3.0 - 0.8 * t + (i % 2 == 0 ? 0.002 : -0.002)); // walking toward the board at 0.8 m/s, jittery
            }
            Assert.AreEqual(-0.8, s.Slope, 0.02);
        }

        [Test]
        public void SlopeEstimatorDropsOldSamples()
        {
            var s = new SlopeEstimator(0.5);
            for (int i = 0; i < 100; i++) s.Add(i * 0.1, i < 50 ? i * 0.1 : 5.0);
            Assert.AreEqual(0, s.Slope, 1e-9, "Standing still for the whole window means zero speed");
        }

        [Test]
        public void CoverageCountsBins()
        {
            var c = new CoverageTracker(0, 10, 10);
            c.Visit(0.5); c.Visit(0.7); c.Visit(9.99); c.Visit(10); c.Visit(42);
            Assert.AreEqual(0.2, c.Fraction, 1e-12);
        }

        [Test]
        public void FindRootsFindsFlatSpotsOfTheTangentCurve()
        {
            // The tangent step's curve f(x) = sin x + 0.3x - 0.9 is flat where cos x = -0.3.
            var roots = Calculus.FindRoots(x => Math.Cos(x) + 0.3, 0, 6.2);
            Assert.AreEqual(2, roots.Count);
            Assert.AreEqual(Math.Acos(-0.3), roots[0], 1e-6);
            Assert.AreEqual(2 * Math.PI - Math.Acos(-0.3), roots[1], 1e-6);
        }

        [Test]
        public void LeftBlocksUnderestimateARisingCurve()
        {
            Func<double, double> g = x => 0.3 + 0.08 * x * x;
            Assert.Less(Calculus.RiemannSum(g, 0, 4, 4, RiemannRule.Left), Calculus.Integrate(g, 0, 4));
        }

        [Test]
        public void DoublingEveryRadiusQuadruplesTheVolume()
        {
            Func<double, double> r = u => 0.1 + 0.05 * Math.Sin(4 * u);
            Assert.AreEqual(4.0, Calculus.VolumeOfRevolution(u => 2 * r(u), 0, 0.8) / Calculus.VolumeOfRevolution(r, 0, 0.8), 1e-9);
        }    }
}
