using System;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// The shape of the lecture hall, as meshes with the lamps' light already in them. The learner stands at the front,
    /// at (0, 0, 0), facing the chalkboard (+z). Rows of desks climb in a horseshoe behind and beside them, and tall
    /// windows look out on a landscape of green grid lines.
    /// </summary>
    internal static class LectureHall
    {
        /// <summary>Half the hall's width, its front and back walls (z) and its height, metres.</summary>
        public const float HalfWidth = 7.5f, Front = 5f, Back = -10f, Ceiling = 5.2f;

        /// <summary>Where someone who teaches the class stands (z): in front of the first row, with everyone in view.</summary>
        public const float TeacherZ = -1.2f;

        /// <summary>The rows are arcs around this point (z). The first starts well outside the area the learner can walk in.</summary>
        private const float ArcZ = 0.5f, FirstRow = 4.8f, RowDepth = 1.05f, RowRise = 0.3f;
        public const int Rows = 5;
        private const float ArcEnd = 112f * Mathf.Deg2Rad, Aisle = 38f * Mathf.Deg2Rad, AisleHalf = 0.5f;

        // Windows: left edge, bottom, width, height along the wall as seen from inside, metres.
        private static readonly Rect[] FrontWindows = { new Rect(0.6f, 1f, 4.4f, 3.3f), new Rect(10f, 1f, 4.4f, 3.3f) };
        private static readonly Rect[] SideWindows = { new Rect(0.7f, 1.9f, 2.6f, 2.3f), new Rect(4.1f, 1.9f, 2.6f, 2.3f), new Rect(7.5f, 1.9f, 2.6f, 2.3f), new Rect(10.9f, 1.9f, 2.6f, 2.3f) };

        private static readonly Color WallPaint = new Color(0.52f, 0.52f, 0.53f), CeilingPaint = new Color(0.38f, 0.42f, 0.50f), FloorPaint = new Color(0.40f, 0.41f, 0.46f);
        private static readonly Color StepPaint = new Color(0.42f, 0.42f, 0.46f), Wood = new Color(0.72f, 0.53f, 0.34f), DarkWood = new Color(0.55f, 0.39f, 0.26f), FramePaint = new Color(0.68f, 0.66f, 0.62f);
        private static readonly Color SeatPaint = new Color(0.20f, 0.46f, 0.47f);

        public static Mesh Build()
        {
            var b = new MeshBuilder();
            const float w = 2 * HalfWidth, d = Front - Back;
            Surface(b, new Vector3(-HalfWidth, 0, Back), Vector3.right * w, Vector3.forward * d, FloorPaint, 0.9f, 1.2f, 0.04f, _ => 1f);
            Surface(b, new Vector3(-HalfWidth, Ceiling, Front), Vector3.right * w, Vector3.back * d, CeilingPaint, 0.36f, 0.5f, 0.12f, _ => 1f);

            // Walls get darker toward the floor. The front one is darkest in the middle, behind the board and the 3D graph,
            // so thin graph lines stay clear against it.
            float High(Vector3 p) => Mathf.SmoothStep(0.35f, 1f, p.y / Ceiling);
            Wall(b, new Vector3(-HalfWidth, 0, Front), Vector3.right, w, FrontWindows, p => High(p) * Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0, 1, (Mathf.Abs(p.x) - 2f) / 4.5f)));
            Wall(b, new Vector3(HalfWidth, 0, Front), Vector3.back, d, SideWindows, High);
            Wall(b, new Vector3(HalfWidth, 0, Back), Vector3.left, w, Array.Empty<Rect>(), High);
            var mirrored = Array.ConvertAll(SideWindows, r => new Rect(d - r.xMax, r.y, r.width, r.height));
            Array.Reverse(mirrored);
            Wall(b, new Vector3(-HalfWidth, 0, Back), Vector3.forward, d, mirrored, High);

            for (int i = 0; i < Rows; i++) Row(b, i);
            return b.ToMesh("Lecture hall");
        }

        // ---------------------------------------------------------------- flat parts

        /// <summary>One wall with holes for its windows, and a frame in each hole.</summary>
        private static void Wall(MeshBuilder b, Vector3 corner, Vector3 right, float width, Rect[] windows, Func<Vector3, float> shade)
        {
            void Part(float x0, float x1, float y0, float y1)
            {
                if (x1 - x0 > 1e-3f && y1 - y0 > 1e-3f)
                    Surface(b, corner + right * x0 + Vector3.up * y0, right * (x1 - x0), Vector3.up * (y1 - y0), WallPaint, 0.9f, 0.3f, 0.04f, shade, x0, y0);
            }
            float x = 0;
            foreach (var hole in windows)   // from left to right
            {
                Part(x, hole.xMin, 0, Ceiling);
                Part(hole.xMin, hole.xMax, 0, hole.yMin);
                Part(hole.xMin, hole.xMax, hole.yMax, Ceiling);
                x = hole.xMax;

                const float bar = 0.07f, thin = 0.04f;
                void Bar(float cx, float cy, float sx, float sy, float depth) =>
                    Box(b, corner + right * cx + Vector3.up * cy, right, new Vector3(sx, sy, depth), FramePaint);
                Bar(hole.center.x, hole.yMin, hole.width + 2 * bar, bar, 0.3f);   // the sill sticks out
                Bar(hole.center.x, hole.yMax, hole.width + 2 * bar, bar, 0.16f);
                Bar(hole.xMin, hole.center.y, bar, hole.height, 0.16f);
                Bar(hole.xMax, hole.center.y, bar, hole.height, 0.16f);
                int panes = Mathf.RoundToInt(hole.width / 1.3f);
                for (int i = 1; i < panes; i++) Bar(hole.xMin + hole.width * i / panes, hole.center.y, thin, hole.height, 0.1f);
                Bar(hole.center.x, hole.yMin + hole.height * 0.68f, hole.width, thin, 0.1f);
            }
            Part(x, width, 0, Ceiling);
        }

        private static void Surface(MeshBuilder b, Vector3 corner, Vector3 right, Vector3 up, Color paint, float exposure, float grid, float ambient,
                                    Func<Vector3, float> shade, float u0 = 0, float v0 = 0)
        {
            const float cell = 0.3f;
            int nx = Mathf.CeilToInt(right.magnitude / cell), ny = Mathf.CeilToInt(up.magnitude / cell);
            var normal = Vector3.Cross(up, right).normalized;
            int first = b.Points.Count;
            for (int y = 0; y <= ny; y++)
            for (int x = 0; x <= nx; x++)
            {
                float u = (float)x / nx, v = (float)y / ny;
                var p = corner + right * u + up * v;
                b.Point(p, Lit(p, normal, paint, exposure, ambient, shade(p), grid), new Vector2(u0 + u * right.magnitude, v0 + v * up.magnitude));
            }
            for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++)
            {
                int a = first + y * (nx + 1) + x;
                b.Quad(a, a + nx + 1, a + nx + 2, a + 1);
            }
        }

        /// <summary>A box in a wall: x along the wall, z through it.</summary>
        private static void Box(MeshBuilder b, Vector3 center, Vector3 right, Vector3 size, Color paint)
        {
            var turn = Quaternion.LookRotation(Vector3.Cross(right, Vector3.up), Vector3.up);
            foreach (var side in new[] { Vector3.back, Vector3.left, Vector3.right, Vector3.up, Vector3.down })   // nobody sees the outside
            {
                Vector3 n = turn * side, up = turn * (side.y == 0 ? Vector3.up : Vector3.forward), along = Vector3.Cross(n, up);
                Vector3 local = Vector3.Scale(size, new Vector3(0.5f, 0.5f, 0.5f));
                float Reach(Vector3 dir) { var l = Quaternion.Inverse(turn) * dir; return Mathf.Abs(l.x) * local.x + Mathf.Abs(l.y) * local.y + Mathf.Abs(l.z) * local.z; }
                Vector3 face = center + n * Reach(n), u = along * Reach(along), v = up * Reach(up);
                int At(Vector3 p) => b.Point(p, Lit(p, n, paint, 0.9f, 0.06f, 1f, 0f), Vector2.zero);
                b.Quad(At(face - u - v), At(face - u + v), At(face + u + v), At(face + u - v));
            }
        }

        // ---------------------------------------------------------------- rows

        /// <summary>One raised floor with its desks and seats. They also look right from behind, for a camera that films from the rows.</summary>
        private static void Row(MeshBuilder b, int i)
        {
            float r = FirstRow + i * RowDepth, h = (i + 1) * RowRise;
            float outer = i == Rows - 1 ? 14f : r + RowDepth + 0.02f;   // a little under the next row; the last floor runs on to the wall
            Arc(b, r, -ArcEnd, ArcEnd, r, h - RowRise, r, h, StepPaint, 0.8f, 1f);
            Arc(b, r, -ArcEnd, ArcEnd, r, h, outer, h, StepPaint, 0.8f, 0.8f);
            foreach (int side in new[] { -1, 1 }) Cap(b, side * ArcEnd, side, r, 14f, h - RowRise, h, StepPaint);

            // Desks stand between the aisles and the ends of the arc.
            float gap = AisleHalf / r;
            foreach (var (from, to) in new[] { (-ArcEnd + 0.03f, -Aisle - gap), (-Aisle + gap, Aisle - gap), (Aisle + gap, ArcEnd - 0.03f) })
            {
                Arc(b, r, from, to, r + 0.08f, h, r + 0.08f, h + 0.70f, DarkWood, 0.45f, 1f);   // front panel
                Arc(b, r, from, to, r + 0.08f, h + 0.70f, r + 0.03f, h + 0.70f, DarkWood, 4f, 4f);   // under the desk top's edge: no lamp reaches it, only light from the floor
                Arc(b, r, from, to, r + 0.03f, h + 0.70f, r + 0.03f, h + 0.74f, Wood, 1.3f, 1.3f);
                Arc(b, r, from, to, r + 0.03f, h + 0.74f, r + 0.48f, h + 0.74f, Wood, 1f, 1f);
                Arc(b, r, from, to, r + 0.48f, h + 0.74f, r + 0.48f, h + 0.70f, Wood, 1.3f, 1.3f);
                Arc(b, r, from, to, r + 0.10f, h + 0.70f, r + 0.10f, h, DarkWood, 1f, 0.45f);   // the front panel, from the seats
                foreach (int side in new[] { -1, 1 })
                {
                    Cap(b, from, side, r + 0.03f, r + 0.48f, h, h + 0.74f, DarkWood);
                    Cap(b, to, side, r + 0.03f, r + 0.48f, h, h + 0.74f, DarkWood);
                }

                // Seats, whose backs show above the desks.
                const float seat = 0.5f;
                int seats = SeatsIn(from, to, r);
                for (int s = 0; s < seats; s++)
                {
                    float middle = Mathf.Lerp(from, to, (s + 0.5f) / seats), half = seat / 2 / (r + 0.95f), a1 = middle - half, a2 = middle + half;
                    if (Outside(a1, r + 1f) || Outside(a2, r + 1f)) continue;   // no half seats at the walls
                    Arc(b, r, a1, a2, r + 0.90f, h + 0.42f, r + 0.95f, h + 1.02f, SeatPaint, 0.35f, 1f);
                    Arc(b, r, a1, a2, r + 0.95f, h + 1.02f, r + 1.0f, h + 1.02f, SeatPaint, 1.2f, 1.2f);
                    Arc(b, r, a1, a2, r + 1.0f, h + 1.02f, r + 1.0f, h + 0.42f, SeatPaint, 1f, 0.35f);
                    Arc(b, r, a1, a2, r + 0.55f, h + 0.44f, r + 0.92f, h + 0.44f, SeatPaint, 1f, 1f);
                    Cap(b, a1, -1, r + 0.92f, r + 1.0f, h + 0.42f, h + 1.02f, SeatPaint);
                    Cap(b, a2, 1, r + 0.92f, r + 1.0f, h + 0.42f, h + 1.02f, SeatPaint);
                }
            }

            // Half steps up the aisles.
            foreach (int side in new[] { -1, 1 })
            {
                float from = side * Aisle - gap, to = side * Aisle + gap, y = h - RowRise / 2;
                Arc(b, r, from, to, r - 0.3f, h - RowRise, r - 0.3f, y, FramePaint, 0.7f, 0.8f);
                Arc(b, r, from, to, r - 0.3f, y, r, y, FramePaint, 0.8f, 0.6f);
                Cap(b, from, -1, r - 0.3f, r, h - RowRise, y, StepPaint);
                Cap(b, to, 1, r - 0.3f, r, h - RowRise, y, StepPaint);
            }
        }

        private static int SeatsIn(float from, float to, float r) => Mathf.FloorToInt((to - from) * (r + 0.95f) / 0.64f);

        /// <summary>
        /// Where someone sits in the block of seats between the aisles: the raised floor under them, facing the front.
        /// Seats are counted from the learner's left as they face the board.
        /// </summary>
        internal static Pose MiddleSeat(int row, int seat)
        {
            float r = FirstRow + row * RowDepth, gap = AisleHalf / r, from = -Aisle + gap, to = Aisle - gap;
            float angle = Mathf.Lerp(from, to, (seat + 0.5f) / SeatsIn(from, to, r));
            return new Pose(OnArc(angle, r + 0.74f, (row + 1) * RowRise), Quaternion.LookRotation(new Vector3(-Mathf.Sin(angle), 0, Mathf.Cos(angle))));
        }

        /// <summary>A point on an arc: angle 0 is straight behind the learner, positive angles are on their right.</summary>
        private static Vector3 OnArc(float angle, float r, float y)
        {
            const float limit = HalfWidth - 0.02f;
            return new Vector3(Mathf.Clamp(r * Mathf.Sin(angle), -limit, limit), y, Mathf.Clamp(ArcZ - r * Mathf.Cos(angle), Back + 0.02f, Front - 0.02f));
        }

        /// <summary>
        /// A strip between two arcs, facing the learner or up. The rows stop where they reach the walls. The strips of one
        /// desk are cut at the same angles, set by the row's radius, so their edges meet without gaps.
        /// </summary>
        private static void Arc(MeshBuilder b, float row, float from, float to, float r1, float y1, float r2, float y2, Color paint, float shade1, float shade2)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt((to - from) * row / 0.3f)), m = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(r2 - r1) / 0.6f));
            int first = b.Points.Count;
            for (int k = 0; k <= n; k++)
            {
                float t = Mathf.Lerp(to, from, (float)k / n);
                Vector3 outward = new Vector3(Mathf.Sin(t), 0, -Mathf.Cos(t)), right = new Vector3(-Mathf.Cos(t), 0, -Mathf.Sin(t));
                var normal = Vector3.Cross(outward * (r2 - r1) + Vector3.up * (y2 - y1), right).normalized;
                for (int j = 0; j <= m; j++)
                {
                    float v = (float)j / m;
                    var p = OnArc(t, Mathf.Lerp(r1, r2, v), Mathf.Lerp(y1, y2, v));
                    b.Point(p, Lit(p, normal, paint, 1f, 0.05f, Mathf.Lerp(shade1, shade2, v), 0f), Vector2.zero);
                }
            }
            for (int k = 0; k < n; k++)
            {
                float a1 = Mathf.Lerp(to, from, (float)k / n), a2 = Mathf.Lerp(to, from, (k + 1f) / n);
                if (Outside(a1, r1) && Outside(a2, r1)) continue;
                for (int j = 0; j < m; j++)
                {
                    int a = first + k * (m + 1) + j;
                    b.Quad(a, a + 1, a + m + 2, a + m + 1);
                }
            }
        }

        private static bool Outside(float angle, float r) => r * Mathf.Abs(Mathf.Sin(angle)) > HalfWidth || r * Mathf.Cos(angle) > ArcZ - Back;

        /// <summary>Closes the end of a desk or a raised floor; <paramref name="side"/> 1 faces larger angles.</summary>
        private static void Cap(MeshBuilder b, float angle, int side, float r1, float r2, float y1, float y2, Color paint)
        {
            if (Outside(angle, r1)) return;
            var normal = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * side;
            int At(float r, float y) { var p = OnArc(angle, r, y); return b.Point(p, Lit(p, normal, paint, 1f, 0.05f, 0.8f, 0f), Vector2.zero); }
            int a = At(r1, y1), c = At(r1, y2), d = At(r2, y2), e = At(r2, y1);
            if (side > 0) b.Quad(e, d, c, a); else b.Quad(a, c, d, e);
        }

        // ---------------------------------------------------------------- light

        /// <summary>The colour of a painted point in the lamps' light, for the room's shader.</summary>
        internal static Color Lit(Vector3 p, Vector3 normal, Color paint, float exposure, float ambient, float dim, float grid)
        {
            var light = RoomLights.LightAt(p, normal) * exposure;
            var c = paint.linear;
            // Bright spots level off instead of clipping.
            return new Color(c.r * (Soft(light.r) + ambient) * dim, c.g * (Soft(light.g) + ambient) * dim, c.b * (Soft(light.b) + ambient) * dim, grid);
        }

        private static float Soft(float light) => light / (1f + light);

        // ---------------------------------------------------------------- outside

        private const float Far = 150f, Ground = -1.2f;

        /// <summary>Height of the land: flat around the hall, then hills h = cos(x) cos(z), high enough to be seen over the boards.</summary>
        private static float Land(float x, float z)
        {
            float away = Mathf.Sqrt(x * x + z * z);
            return Ground + 17f * Mathf.SmoothStep(0, 1, (away - 12f) / 42f) * Mathf.Cos(x / 12f) * Mathf.Cos(z / 12f);
        }

        /// <summary>What the windows show: rolling land (uv in metres for the grid lines, alpha 1) under a sky (alpha 0).</summary>
        public static Mesh Outdoors()
        {
            var b = new MeshBuilder();
            // Rings that get wider with distance.
            const int around = 120, rings = 48;
            for (int k = 0; k <= rings; k++)
            for (int s = 0; s <= around; s++)
            {
                float t = (float)k / rings, r = Mathf.Lerp(5f, Far, t * t), angle = 2 * Mathf.PI * s / around;
                float x = r * Mathf.Sin(angle), z = r * Mathf.Cos(angle);
                b.Point(new Vector3(x, Land(x, z), z), new Color(0, 0, 0, 1), new Vector2(x, z));
            }
            for (int k = 0; k < rings; k++)
            for (int s = 0; s < around; s++)
            {
                int a = k * (around + 1) + s;
                b.Quad(a, a + around + 1, a + around + 2, a + 1);
            }
            int first = b.Points.Count;
            const int bands = 12;
            for (int k = 0; k <= bands; k++)
            for (int s = 0; s <= around; s++)
            {
                float up = Mathf.Lerp(-6f, 80f, (float)k / bands) * Mathf.Deg2Rad, angle = 2 * Mathf.PI * s / around;
                b.Point(new Vector3(Mathf.Cos(up) * Mathf.Sin(angle), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Cos(angle)) * (Far * 1.05f), Color.clear, Vector2.zero);
            }
            for (int k = 0; k < bands; k++)
            for (int s = 0; s < around; s++)
            {
                int a = first + k * (around + 1) + s;
                b.Quad(a, a + around + 1, a + around + 2, a + 1);
            }
            return b.ToMesh("Outdoors");
        }
    }
}
