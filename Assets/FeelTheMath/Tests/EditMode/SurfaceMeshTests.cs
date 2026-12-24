using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning.Graphing;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>The 3D calculator's surfaces: they must fill the cube right up to a smooth edge.</summary>
    public class SurfaceMeshTests
    {
        private const int Cells = 40, WireEvery = 5;   // as the calculator draws them

        private static SurfaceMesh Mesh(string text, double range) => new SurfaceMesh(GraphEntry.Parse(text).Height, range, Cells, WireEvery);

        private static IEnumerable<(int a, int b, int c)> Triangles(SurfaceMesh m)
        {
            for (int k = 0; k < m.Triangles.Count; k += 3) yield return (m.Triangles[k], m.Triangles[k + 1], m.Triangles[k + 2]);
        }

        /// <summary>The points on the surface's edge: those on a triangle side that no second triangle shares.</summary>
        private static HashSet<int> Edge(SurfaceMesh m)
        {
            var uses = new Dictionary<(int, int), int>();
            foreach (var (a, b, c) in Triangles(m))
            foreach (var (p, q) in new[] { (a, b), (b, c), (c, a) })
            {
                var side = p < q ? (p, q) : (q, p);
                uses[side] = uses.TryGetValue(side, out int n) ? n + 1 : 1;
            }
            Assert.IsTrue(uses.Values.All(n => n <= 2), "a triangle side is shared by more than two triangles");
            var edge = new HashSet<int>();
            foreach (var kv in uses) if (kv.Value == 1) { edge.Add(kv.Key.Item1); edge.Add(kv.Key.Item2); }
            return edge;
        }

        /// <summary>Area of the surface's shadow on the floor. Every triangle must turn the same way, or its shading flips.</summary>
        private static double Shadow(SurfaceMesh m)
        {
            double total = 0;
            foreach (var (a, b, c) in Triangles(m))
            {
                var (ax, ay, _) = m.Vertices[a]; var (bx, by, _) = m.Vertices[b]; var (cx, cy, _) = m.Vertices[c];
                double area = ((cx - ax) * (by - ay) - (bx - ax) * (cy - ay)) / 2;
                Assert.GreaterOrEqual(area, -1e-12, "a triangle is turned over");
                total += area;
            }
            return total;
        }

        private static double Reach((double x, double y, double z) v) => Math.Max(Math.Abs(v.x), Math.Max(Math.Abs(v.y), Math.Abs(v.z)));

        [TestCase("z = x^2 - y^2", 5)]
        [TestCase("z = x^2 - y^2", 2)]
        [TestCase("z = x^2 - y^2", 20)]
        [TestCase("z = x^2 - y^2", 50)]
        [TestCase("z = x^2 + y^2", 5)]
        [TestCase("z = x y", 5)]
        [TestCase("z = 3x + 2y", 5)]
        [TestCase("z = 1/x", 5)]
        [TestCase("z = tan x", 5)]
        [TestCase("z = e^x", 5)]
        public void EdgeRunsAlongTheCubeWithoutSteps(string text, double range)
        {
            var m = Mesh(text, range);
            var e = GraphEntry.Parse(text);
            foreach (var v in m.Vertices)
            {
                Assert.LessOrEqual(Reach(v), range * 1.000001);
                Assert.AreEqual(e.Height(v.x, v.y), v.z, 0.002 * range, $"({v.x}, {v.y}) is off the surface");
            }
            var edge = Edge(m);
            Assert.IsNotEmpty(edge);
            foreach (int k in edge)
                Assert.AreEqual(range, Reach(m.Vertices[k]), 0.01 * range, $"{m.Vertices[k]} is on the edge but inside the cube: a saw-tooth");
        }

        [TestCase("z = x^2 - y^2", 5)]
        [TestCase("z = x^2 - y^2", 20)]
        [TestCase("z = x^2 + y^2", 5)]
        [TestCase("z = 4sin(x) + 3cos(2y)", 5)]
        [TestCase("z = sqrt(9 - x^2 - y^2)", 5)]
        [TestCase("z = ln(x^2 + y^2)", 5)]
        [TestCase("z = 1/x", 5)]
        public void NothingInsideTheCubeIsMissing(string text, double range)
        {
            var e = GraphEntry.Parse(text);
            const int fine = 700;
            int inside = 0;
            for (int i = 0; i < fine; i++)
            for (int j = 0; j < fine; j++)
                if (Math.Abs(e.Height(-range + 2 * range * (i + 0.5) / fine, -range + 2 * range * (j + 0.5) / fine)) <= range) inside++;
            double expected = 4 * range * range * inside / fine / fine;
            Assert.AreEqual(expected, Shadow(Mesh(text, range)), 0.01 * expected);
        }

        /// <summary>Where a surface bends steeply on its way out of the cube, the drawn one must bend with it.</summary>
        [TestCase("z = ln x", 5)]
        [TestCase("z = ln x", 10)]
        [TestCase("z = 1/x", 5)]
        [TestCase("z = 1/x", 10)]
        [TestCase("z = tan x", 5)]
        [TestCase("z = e^x", 5)]
        [TestCase("z = ln(x) + ln(y)", 5)]
        [TestCase("z = sqrt(9 - x^2 - y^2)", 5)]
        public void DrawnSurfaceFollowsTheTrueOne(string text, double range)
        {
            var e = GraphEntry.Parse(text);
            var m = Mesh(text, range);
            double off = 0, all = 0, worst = 0;
            foreach (var (a, b, c) in Triangles(m))
            {
                var (ax, ay, az) = m.Vertices[a]; var (bx, by, bz) = m.Vertices[b]; var (cx, cy, cz) = m.Vertices[c];
                double height = e.Height((ax + bx + cx) / 3, (ay + by + cy) / 3);
                if (double.IsNaN(height)) continue;
                double ux = bx - ax, uy = by - ay, uz = bz - az, vx = cx - ax, vy = cy - ay, vz = cz - az;
                double nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
                double area = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (area < 1e-12) continue;
                double miss = Math.Abs(height - (az + bz + cz) / 3) * Math.Abs(nz) / area / range;   // across the surface, not straight up
                all += area; worst = Math.Max(worst, miss);
                if (miss > 0.01) off += area;
            }
            TestContext.WriteLine($"{text} at {range}: {m.Vertices.Count} points, worst {worst:P1}, over 1% off on {off / all:P2} of it");
            Assert.LessOrEqual(off / all, 0.02);
        }

        [Test]
        public void TallDomeHasNoGapsAtItsRim()
        {
            // Only a thin ring of it is in the cube: from the top face, at radius sqrt(8), down to the floor at radius 3.
            var m = Mesh("z = 5sqrt(9 - x^2 - y^2)", 5);
            Assert.IsNotEmpty(m.Triangles);
            foreach (int k in Edge(m))
            {
                var (x, y, z) = m.Vertices[k];
                Assert.IsTrue(z > 4.95 || Math.Abs(Math.Sqrt(x * x + y * y) - 3) < 1e-3, $"a gap at {m.Vertices[k]}");
            }
        }

        [Test]
        public void SteepPlaneIsCutExactly()
        {
            // |z| <= 5 where x is in [0.05, 0.15]: it passes right through the cube inside one grid square.
            var m = Mesh("z = 100(x - 0.1)", 5);
            Assert.AreEqual(0.1 * 10, Shadow(m), 1e-9);
            foreach (int k in Edge(m)) Assert.AreEqual(5, Reach(m.Vertices[k]), 1e-9);
        }

        [TestCase("z = x^2 - y^2", 50)]
        [TestCase("z = 100(x - 0.1)", 5)]
        public void SteepSurfaceStaysInOnePiece(string text, double range)
        {
            var m = Mesh(text, range);
            var group = Enumerable.Range(0, m.Vertices.Count).ToArray();
            int Root(int k) { while (group[k] != k) k = group[k] = group[group[k]]; return k; }
            foreach (var (a, b, c) in Triangles(m)) { group[Root(a)] = Root(b); group[Root(b)] = Root(c); }
            Assert.AreEqual(1, m.Triangles.Select(Root).Distinct().Count());
        }

        [Test]
        public void HemisphereEndsInARoundRimOnTheFloor()
        {
            var m = Mesh("z = sqrt(9 - x^2 - y^2)", 5);
            foreach (int k in Edge(m))
            {
                var (x, y, z) = m.Vertices[k];
                Assert.AreEqual(3, Math.Sqrt(x * x + y * y), 1e-3);
                Assert.Less(z, 0.05);
            }
        }

        [TestCase("z = 1/x", 0)]
        [TestCase("z = 1/(x - 0.1)", 0.1)]
        [TestCase("z = tan x", Math.PI / 2)]
        public void NoSheetAcrossAJump(string text, double jump)
        {
            var m = Mesh(text, 5);
            Assert.IsNotEmpty(m.Triangles);
            foreach (var (a, b, c) in Triangles(m))
            {
                var xs = new[] { m.Vertices[a].x, m.Vertices[b].x, m.Vertices[c].x };
                Assert.IsFalse(xs.Min() < jump && xs.Max() > jump, $"a triangle spans x = {jump}");
            }
        }

        [Test]
        public void WiresReachTheEdge()
        {
            var m = Mesh("z = x^2 - y^2", 5);
            Assert.IsNotEmpty(m.Wires);
            foreach (var wire in m.Wires)
            {
                Assert.GreaterOrEqual(wire.Count, 2);
                Assert.AreEqual(5, Reach(m.Vertices[wire[0]]), 0.05);
                Assert.AreEqual(5, Reach(m.Vertices[wire[wire.Count - 1]]), 0.05);
                for (int i = 1; i < wire.Count; i++)
                {
                    var (x0, y0, _) = m.Vertices[wire[i - 1]]; var (x1, y1, _) = m.Vertices[wire[i]];
                    Assert.LessOrEqual(Math.Abs(x1 - x0) + Math.Abs(y1 - y0), 10.0 / Cells + 1e-9, "a wire jumps over a gap");
                }
            }
        }

        [Test]
        public void SurfaceThatNeverLeavesTheCubeIsAPlainGrid()
        {
            var m = Mesh("z = 3", 5);
            Assert.AreEqual((Cells + 1) * (Cells + 1), m.Vertices.Count);
            Assert.AreEqual(Cells * Cells * 2 * 3, m.Triangles.Count);
            Assert.AreEqual(2 * (Cells / WireEvery + 1), m.Wires.Count);
            Assert.IsTrue(m.Wires.All(w => w.Count == Cells + 1));
        }

        [Test]
        public void SurfaceOutsideTheCubeDrawsNothing()
        {
            var m = Mesh("z = 100", 5);
            Assert.IsEmpty(m.Triangles);
            Assert.IsEmpty(m.Wires);
        }
    }
}
