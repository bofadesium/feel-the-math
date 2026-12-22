using System;
using System.Collections.Generic;

namespace FeelTheMath.Learning.Graphing
{
    /// <summary>
    /// The triangles and wire lines of z = f(x, y) inside the cube [-range, range]^3. A grid square that the surface only
    /// partly fills is cut where the surface leaves the cube or stops having a real value. Keeping or dropping whole
    /// triangles there would give the surface a saw-tooth edge. Pure C#, so it can be tested without Unity.
    /// </summary>
    public sealed class SurfaceMesh
    {
        /// <summary>Halvings of a grid edge when looking for the place where the surface ends.</summary>
        private const int MaxHalvings = 16;
        /// <summary>A cut this close to a grid point, as a share of the edge, uses the grid point: no sliver triangles.</summary>
        private const double Snap = 0.001;

        private enum Place { NoValue, Below, Inside, Above }

        /// <summary>Points on the surface, in math coordinates.</summary>
        public readonly List<(double x, double y, double z)> Vertices = new List<(double x, double y, double z)>();
        /// <summary>Three indices into <see cref="Vertices"/> per triangle, all turning the same way seen from above.</summary>
        public readonly List<int> Triangles = new List<int>();
        /// <summary>Unbroken wire lines over the surface, each a list of indices into <see cref="Vertices"/>.</summary>
        public readonly List<List<int>> Wires = new List<List<int>>();

        private readonly Func<double, double, double> _f;
        private readonly double _range;
        private readonly int _n;
        private readonly double[] _z;       // height at each grid point
        private readonly int[] _vertex;     // its index in Vertices, or -1 if it isn't inside the cube
        private readonly Dictionary<long, (int first, int second)> _cuts = new Dictionary<long, (int first, int second)>();
        private readonly List<int> _outline = new List<int>();

        /// <param name="height">z = f(x, y); NaN where there is no real value.</param>
        /// <param name="range">Half the cube's edge in math units.</param>
        /// <param name="n">Grid squares along each side.</param>
        /// <param name="wireEvery">A wire line on every this many grid lines.</param>
        public SurfaceMesh(Func<double, double, double> height, double range, int n, int wireEvery)
        {
            _f = height; _range = range; _n = n;
            int cols = n + 1;
            _z = new double[cols * cols];
            _vertex = new int[cols * cols];
            for (int k = 0; k < _z.Length; k++)
            {
                var (x, y) = At(k, k, 0);
                _z[k] = height(x, y);
                _vertex[k] = PlaceOf(_z[k]) == Place.Inside ? Add(x, y, _z[k]) : -1;
            }

            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                int a = i * cols + j, b = a + cols, c = a + 1, d = b + 1;
                Fill(a, c, d);
                Fill(a, d, b);
            }

            for (int line = 0; line <= n; line += wireEvery)
            {
                Wire(line, cols);          // along x at a fixed y
                Wire(line * cols, 1);      // along y at a fixed x
            }
        }

        // ------------------------------------------------------------------ grid

        private Place PlaceOf(double z) =>
            double.IsNaN(z) ? Place.NoValue : z > _range * 1.0000001 ? Place.Above : z < -_range * 1.0000001 ? Place.Below : Place.Inside;

        /// <summary>The (x, y) a share s of the way from grid point p to grid point q.</summary>
        private (double x, double y) At(int p, int q, double s)
        {
            int cols = _n + 1;
            double i = p / cols + s * (q / cols - p / cols), j = p % cols + s * (q % cols - p % cols);
            return (-_range + 2 * _range * i / _n, -_range + 2 * _range * j / _n);
        }

        private double Height(int p, int q, double s)
        {
            var (x, y) = At(p, q, s);
            return _f(x, y);
        }

        private int Add(double x, double y, double z)
        {
            Vertices.Add((x, y, z));
            return Vertices.Count - 1;
        }

        // ------------------------------------------------------------------ triangles and wire

        /// <summary>Adds the part of one grid triangle that is inside the cube.</summary>
        private void Fill(int a, int b, int c)
        {
            _outline.Clear();
            Side(_outline, a, b);
            Side(_outline, b, c);
            Side(_outline, c, a);
            while (_outline.Count > 1 && _outline[_outline.Count - 1] == _outline[0]) _outline.RemoveAt(_outline.Count - 1);
            // The outline runs around the edge of a triangle, so it bulges outward everywhere and a fan fills it.
            for (int k = 2; k < _outline.Count; k++)
            {
                Triangles.Add(_outline[0]); Triangles.Add(_outline[k - 1]); Triangles.Add(_outline[k]);
            }
        }

        /// <summary>Adds the first grid point if it is inside, then the cuts on the way to the second.</summary>
        private void Side(List<int> path, int p, int q)
        {
            if (_vertex[p] >= 0) Append(path, _vertex[p]);
            if (_vertex[p] >= 0 && _vertex[q] >= 0) return;
            var (first, second) = Cuts(p, q);
            if (first >= 0) Append(path, first);
            if (second >= 0) Append(path, second);
        }

        private static void Append(List<int> path, int vertex)
        {
            if (path.Count == 0 || path[path.Count - 1] != vertex) path.Add(vertex);
        }

        private void Wire(int start, int stride)
        {
            var run = new List<int>();
            for (int s = 0; s <= _n; s++)
            {
                int p = start + s * stride, q = p + stride;
                if (s < _n) Side(run, p, q);
                else if (_vertex[p] >= 0) Append(run, _vertex[p]);
                if (s < _n && _vertex[q] >= 0) continue;
                if (run.Count > 1) Wires.Add(run);
                run = new List<int>();
            }
        }

        // ------------------------------------------------------------------ cuts

        /// <summary>
        /// Where the surface enters or leaves the cube between two neighbouring grid points, in order from p to q; -1 for none.
        /// Each edge is worked out once, so the triangles on both sides of it share its vertices.
        /// </summary>
        private (int first, int second) Cuts(int p, int q)
        {
            if (p > q) { var (a, b) = Cuts(q, p); return b >= 0 ? (b, a) : (a, b); }
            long key = (long)p * _z.Length + q;
            if (_cuts.TryGetValue(key, out var cuts)) return cuts;

            Place atP = PlaceOf(_z[p]), atQ = PlaceOf(_z[q]);
            if (atP == Place.Inside) cuts = (Cut(p, q, 0, _z[p], 1, _z[q]), -1);
            else if (atQ == Place.Inside) cuts = (Cut(p, q, 1, _z[q], 0, _z[p]), -1);
            else if (atP != Place.NoValue && atQ != Place.NoValue && atP != atQ) cuts = CutTwice(p, q, atP);
            else cuts = (-1, -1);
            _cuts[key] = cuts;
            return cuts;
        }

        /// <summary>
        /// The last point still inside the cube, going from an inside point (share s, height z) to an outside one.
        /// </summary>
        private int Cut(int p, int q, double inS, double inZ, double outS, double outZ)
        {
            double close = 0.05 * _range;   // near enough for a straight line between the two to be exact
            for (int k = 0; k < MaxHalvings && !(Math.Abs(outZ - inZ) < close); k++)
            {
                double s = (inS + outS) / 2, z = Height(p, q, s);
                if (PlaceOf(z) == Place.Inside) { inS = s; inZ = z; } else { outS = s; outZ = z; }
            }
            // Still far apart means the height jumps there, and NaN that it has no value: end at the last good point.
            if (Math.Abs(outZ - inZ) < close)
            {
                double face = outZ > 0 ? _range : -_range;
                inS += (outS - inS) * (face - inZ) / (outZ - inZ);
                inZ = face;
            }
            if (inS < Snap && _vertex[p] >= 0) return _vertex[p];
            if (inS > 1 - Snap && _vertex[q] >= 0) return _vertex[q];
            var (x, y) = At(p, q, inS);
            return Add(x, y, inZ);
        }

        /// <summary>
        /// The two cuts of an edge that goes from above the cube to below it (or back) through the inside. A surface this steep
        /// would otherwise fall apart into separate patches. None if the height jumps past the cube, as 1/x does at 0.
        /// </summary>
        private (int first, int second) CutTwice(int p, int q, Place atP)
        {
            double s0 = 0, z0 = _z[p], s1 = 1, z1 = _z[q];
            for (int k = 0; k < MaxHalvings; k++)
            {
                double s = (s0 + s1) / 2, z = Height(p, q, s);
                var place = PlaceOf(z);
                if (place == Place.Inside) return (Cut(p, q, s, z, s0, z0), Cut(p, q, s, z, s1, z1));
                if (place == Place.NoValue) break;
                if (place == atP) { s0 = s; z0 = z; } else { s1 = s; z1 = z; }
            }
            return (-1, -1);
        }
    }
}
