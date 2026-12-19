using System;
using System.Linq;
using FeelTheMath.Learning.Graphing;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    public class GraphingTests
    {
        [TestCase("z = x^2 - y^2", GraphKind.Surface)]
        [TestCase("x^2 + y^2", GraphKind.Surface)]
        [TestCase("x^2 + y^2 = z", GraphKind.Surface)]
        [TestCase("z = 3", GraphKind.Surface)]
        [TestCase("y = sin x", GraphKind.PlaneCurve)]
        [TestCase("sin x = y", GraphKind.PlaneCurve)]
        [TestCase("(cos t, sin t, t/4)", GraphKind.SpaceCurve)]
        [TestCase("cos t, sin t, t/4", GraphKind.SpaceCurve)]
        [TestCase("(t, t^2)", GraphKind.SpaceCurve)]
        [TestCase("(1, 2, 3)", GraphKind.Point)]
        [TestCase("(sqrt(4), -1, pi)", GraphKind.Point)]
        public void Kinds(string text, GraphKind kind)
        {
            Assert.IsTrue(GraphEntry.TryParse(text, out var e, out var error), error);
            Assert.AreEqual(kind, e.Kind);
        }

        [TestCase("")]
        [TestCase("z = ")]
        [TestCase("x = y = 2")]
        [TestCase("x^2 + y^2 + z^2 = 9")]
        [TestCase("z = x + z")]
        [TestCase("y = x + y")]
        [TestCase("x = y^2")]
        [TestCase("(x, y, 1)")]
        [TestCase("(1, 2, 3, 4)")]
        [TestCase("(1, , 3)")]
        [TestCase("z = sqrt(-1 - x^2)")]
        [TestCase("z = (x + 1")]
        [TestCase("z = a + b + d + f + g + h")]
        public void Rejects(string text)
        {
            Assert.IsFalse(GraphEntry.TryParse(text, out _, out var error));
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }

        [Test]
        public void ImplicitEquationSuggestsSolvingForZ()
        {
            GraphEntry.TryParse("x^2 + y^2 + z^2 = 9", out _, out var error);
            StringAssert.Contains("Solve for z", error);
        }

        [Test]
        public void SurfaceHeightAndSlopes()
        {
            var e = GraphEntry.Parse("z = x^2 - y^2");
            Assert.AreEqual(-5, e.Height(2, 3), 1e-12);
            var (sx, sy) = e.Slopes(2, 3);
            Assert.AreEqual(4, sx, 1e-6);
            Assert.AreEqual(-6, sy, 1e-6);
        }

        [Test]
        public void BracketedProductIsNotATuple()
        {
            var e = GraphEntry.Parse("(x+1)(y-1)");
            Assert.AreEqual(GraphKind.Surface, e.Kind);
            Assert.AreEqual(3 * 1, e.Height(2, 2), 1e-12);
        }

        [Test]
        public void ParametersBecomeSlidersStartingAtOne()
        {
            var e = GraphEntry.Parse("z = a sin(x) + k");
            CollectionAssert.AreEqual(new[] { "a", "k" }, e.Parameters.ToArray());
            Assert.AreEqual(Math.Sin(2) + 1, e.Height(2, 0), 1e-12);
            e.SetParameter("a", 3);
            e.SetParameter("k", 50);   // clamped
            Assert.AreEqual(3 * Math.Sin(2) + GraphEntry.ParameterMax, e.Height(2, 0), 1e-12);
        }

        [Test]
        public void UnknownParameterIsNaN() => Assert.IsNaN(GraphEntry.Parse("z = a x").GetParameter("b"));

        [Test]
        public void EditingKeepsSliderValues()
        {
            var old = GraphEntry.Parse("z = a x");
            old.SetParameter("a", 2.5);
            var edited = GraphEntry.Parse("z = a x^2 + b");
            edited.CopyParametersFrom(old);
            Assert.AreEqual(2.5, edited.GetParameter("a"), 1e-12);
            Assert.AreEqual(GraphEntry.ParameterDefault, edited.GetParameter("b"), 1e-12);
        }

        [Test]
        public void SpaceCurveAndPoint()
        {
            var helix = GraphEntry.Parse("(cos t, sin t, t/4)");
            var p = helix.At(Math.PI);
            Assert.AreEqual(-1, p.x, 1e-12);
            Assert.AreEqual(0, p.y, 1e-12);
            Assert.AreEqual(Math.PI / 4, p.z, 1e-12);

            var flat = GraphEntry.Parse("(t, t^2)");
            Assert.AreEqual(0, flat.At(2).z, 1e-12);
            Assert.AreEqual("(t, t^2, 0)", flat.Pretty);

            var point = GraphEntry.Parse("(1, 2, 3)");
            Assert.AreEqual((1.0, 2.0, 3.0), point.At(0));
        }

        [Test]
        public void SurfaceSamplesLeaveGapsOutsideTheCube()
        {
            var e = GraphEntry.Parse("z = x^2 + y^2");
            var h = e.SampleSurface(5, 10);
            Assert.AreEqual(11, h.GetLength(0));
            Assert.AreEqual(0, h[5, 5], 1e-12);        // the origin
            Assert.IsNaN(h[0, 0]);                      // z = 50 is above the cube
            Assert.AreEqual(4, h[7, 5], 1e-12);        // x = 2, y = 0
        }

        [Test]
        public void SurfaceSamplesHaveGapsWhereThereIsNoRealValue()
        {
            var e = GraphEntry.Parse("z = sqrt(9 - x^2 - y^2)");
            var h = e.SampleSurface(5, 10);
            Assert.AreEqual(3, h[5, 5], 1e-12);
            Assert.IsNaN(h[0, 0]);
        }

        [Test]
        public void CurvesBreakWhereTheyLeaveTheCube()
        {
            // tan x leaves the cube near every pi/2 + k pi: the runs must not join across those jumps.
            var e = GraphEntry.Parse("y = tan x");
            var runs = e.SampleCurve(5, 400);
            Assert.GreaterOrEqual(runs.Count, 3);
            foreach (var run in runs)
            foreach (var (x, y, z) in run)
            {
                Assert.LessOrEqual(Math.Abs(x), 5 + 1e-9);
                Assert.LessOrEqual(Math.Abs(y), 5 + 1e-9);
                Assert.AreEqual(0, z);
            }
        }

        [Test]
        public void HelixStaysInOneRun()
        {
            var runs = GraphEntry.Parse("(3cos t, 3sin t, t/2)").SampleCurve(5, 300);
            Assert.AreEqual(1, runs.Count);
            Assert.AreEqual(301, runs[0].Count);
        }

        [TestCase("z = x^2 - y^2", "z = x^2 - y^2")]
        [TestCase("x^2+y^2=z", "z = x^2 + y^2")]
        [TestCase("y=2x+1", "y = 2*x + 1")]
        public void Pretty(string text, string pretty) => Assert.AreEqual(pretty, GraphEntry.Parse(text).Pretty);
    }
}
