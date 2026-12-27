using System;
using FeelTheMath.Learning.Graphing;
using FeelTheMath.Learning.Precalc;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>Graph world's numbers: walking stays on the surface at a calm speed, and balls roll downhill.</summary>
    public class SurfaceMotionTests
    {
        private static double Hill(double x, double y) => 4 - 0.4 * (x - 3) * (x - 3) - 0.3 * y * y;

        [Test]
        public void WalkingUpASlopeCoversLessFloorButTheSameGround()
        {
            Func<double, double, double> plane = (x, y) => x;   // slope 1 along x
            double px = 0, py = 0;
            Assert.IsTrue(SurfaceMotion.Walk(plane, ref px, ref py, 1, 0, 1.0, 0.1, 5));
            Assert.AreEqual(0.1 / Math.Sqrt(2), px, 1e-6);   // 0.1 along the ground = 0.0707 of floor
            Assert.AreEqual(0, py, 1e-12);
        }

        [Test]
        public void YouCannotWalkOffTheEdgeIntoAGapOrUpAWall()
        {
            Func<double, double, double> flat = (x, y) => 0;
            double x0 = 4.99, y0 = 0;
            Assert.IsFalse(SurfaceMotion.Walk(flat, ref x0, ref y0, 1, 0, 1, 0.1, 5));
            Assert.AreEqual(4.99, x0, 1e-12);

            Func<double, double, double> root = (x, y) => Math.Sqrt(x);   // no value for x < 0
            double x1 = 0.02, y1 = 0;
            Assert.IsFalse(SurfaceMotion.Walk(root, ref x1, ref y1, -1, 0, 1, 0.1, 5));

            Func<double, double, double> wall = (x, y) => 10 * x;
            double x2 = 0, y2 = 0;
            Assert.IsFalse(SurfaceMotion.Walk(wall, ref x2, ref y2, 1, 0, 1, 0.1, 5));
        }

        [Test]
        public void TheWayUpEndsWhereItGetsTooSteepButTheWayDownStaysOpen()
        {
            Func<double, double, double> valley = (x, y) => x * x;   // slope 2x, a wall from x = 1.5
            double px = 1, py = 0;
            for (int i = 0; i < 600; i++) SurfaceMotion.Walk(valley, ref px, ref py, 1, 0, 1, 1 / 60.0, 5);
            Assert.AreEqual(1.5, px, 0.01);
            for (int i = 0; i < 600; i++) SurfaceMotion.Walk(valley, ref px, ref py, -1, 0, 1, 1 / 60.0, 5);
            Assert.AreEqual(-1.5, px, 0.01, "down, and up the other side");
            px = 2;   // your own steps can take you onto the wall
            Assert.IsFalse(SurfaceMotion.Walk(valley, ref px, ref py, 1, 0, 1, 1 / 60.0, 5));
            Assert.IsTrue(SurfaceMotion.Walk(valley, ref px, ref py, -1, 0, 1, 1 / 60.0, 5));
        }

        [Test]
        public void TheHillLessonIsWalkableAtPointP()
        {
            Assert.IsTrue(SurfaceMotion.Walkable(Hill, 1.5, 0, 5));
            Assert.IsTrue(SurfaceMotion.Walkable(Hill, LessonGraphs.HillStartX, LessonGraphs.HillStartY, 5));
            var (gx, gy) = SurfaceMotion.Gradient(Hill, 1.5, 0);
            Assert.AreEqual(1.2, gx, 1e-6);   // the tangent's slope in the secant lesson
            Assert.AreEqual(0, gy, 1e-6);
        }

        [Test]
        public void ABallOnASlopeRollsStraightDownhill()
        {
            Func<double, double, double> plane = (x, y) => 0.5 * x;
            var ball = new RollingBall(2, 1, 5);
            ball.Step(plane, 1.0);
            Assert.Less(ball.X, 2 - 0.1);
            Assert.AreEqual(1, ball.Y, 1e-9);
        }

        [Test]
        public void ABallSettlesAtTheBottomOfABowl()
        {
            Func<double, double, double> bowl = (x, y) => 0.2 * (x * x + y * y);
            var ball = new RollingBall(3, -2, 5);
            for (int i = 0; i < 40 * 60 && !ball.Stopped; i++) ball.Step(bowl, 1.0 / 60);
            Assert.IsTrue(ball.Stopped);
            Assert.AreEqual(0, ball.X, 0.1);
            Assert.AreEqual(0, ball.Y, 0.1);
        }

        [Test]
        public void ABallOnFlatGroundStaysPut()
        {
            var ball = new RollingBall(1, 1, 5);
            ball.Step((x, y) => 0, 0.5);
            Assert.IsTrue(ball.Stopped);
            Assert.AreEqual(1, ball.X, 1e-12);
        }

        [Test]
        public void ABallOnTheHillEndsLowerThanItStarted()
        {
            var ball = new RollingBall(1.5, 0.5, 5);
            double start = Hill(ball.X, ball.Y);
            for (int i = 0; i < 10 * 60 && !ball.Stopped; i++) ball.Step(Hill, 1.0 / 60);
            Assert.Less(Hill(ball.X, ball.Y), start);
            Assert.LessOrEqual(Math.Abs(ball.X), 5);
            Assert.LessOrEqual(Math.Abs(ball.Y), 5);
        }

        [Test]
        public void ABallStopsAtTheEdgeOfTheBox()
        {
            var ball = new RollingBall(4, 0, 5);
            for (int i = 0; i < 20 * 60 && !ball.Stopped; i++) ball.Step((x, y) => x, 1.0 / 60);
            Assert.IsTrue(ball.Stopped);
            Assert.GreaterOrEqual(ball.X, -5);
        }

        [Test]
        public void TheHillLessonGraphsPassThroughP()
        {
            // The outline and tangent lie in the hill's own plane (y = 0), and P is on the hill.
            var lines = LessonGraphs.SecantHill3D;
            var outline = GraphEntry.Parse(lines[1]).At(1.5);
            var tangent = GraphEntry.Parse(lines[2]).At(1.5);
            var p = GraphEntry.Parse(lines[3]).At(0);
            foreach (var q in new[] { outline, tangent, p })
            {
                Assert.AreEqual(1.5, q.x, 1e-9);
                Assert.AreEqual(0, q.y, 1e-9);
                Assert.AreEqual(Hill(1.5, 0), q.z, 1e-9);
            }
        }
    }
}
