using System.Collections.Generic;
using FeelTheMath.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace FeelTheMath.Lessons.Teaching
{
    /// <summary>
    /// The class the learner explains things to: fifteen students in the middle of the rows. They watch the learner, look
    /// at their notes now and then, nod when something makes sense, tilt their heads when it doesn't, and raise a hand to
    /// ask. Like the hall, they carry the lamps' light in their meshes, so there is no real-time lighting to pay for: the
    /// bodies are one draw call, and each head and each arm that can move is one more.
    /// </summary>
    public sealed class Students : MonoBehaviour
    {
        /// <summary>Row, seat, and how each one looks: shirt, skin, hair, hair style.</summary>
        private static readonly (int row, int seat, int shirt, int skin, int hair, Hair style)[] Seating =
        {
            (0, 1, 0, 3, 0, Hair.Bun), (0, 3, 1, 0, 2, Hair.Short), (0, 6, 2, 4, 0, Hair.Curly), (0, 8, 3, 1, 1, Hair.Long),
            (1, 2, 4, 1, 3, Hair.Short), (1, 5, 5, 2, 0, Hair.Long), (1, 7, 6, 5, 4, Hair.Bun), (1, 9, 7, 3, 0, Hair.Short),
            (2, 2, 8, 0, 5, Hair.Short), (2, 5, 9, 4, 0, Hair.Bun), (2, 8, 0, 2, 1, Hair.Short), (2, 11, 2, 0, 4, Hair.Long),
            (3, 4, 3, 5, 2, Hair.Curly), (3, 8, 7, 1, 0, Hair.Long), (3, 11, 5, 3, 0, Hair.Short),
        };
        private const int CanAsk = 8;   // the first two rows: close enough to see who has a question

        private enum Hair { Short, Long, Bun, Curly }

        // Clothes keep away from the colours that mean something on the board.
        private static readonly Color[] Shirts =
        {
            new Color(0.62f, 0.60f, 0.56f), new Color(0.50f, 0.22f, 0.24f), new Color(0.24f, 0.28f, 0.40f), new Color(0.72f, 0.66f, 0.52f), new Color(0.32f, 0.38f, 0.32f),
            new Color(0.46f, 0.42f, 0.52f), new Color(0.80f, 0.80f, 0.78f), new Color(0.38f, 0.31f, 0.27f), new Color(0.27f, 0.27f, 0.29f), new Color(0.62f, 0.44f, 0.42f)
        };
        private static readonly Color[] Skins =
        {
            new Color(0.93f, 0.76f, 0.65f), new Color(0.85f, 0.65f, 0.51f), new Color(0.72f, 0.52f, 0.39f), new Color(0.55f, 0.38f, 0.28f), new Color(0.41f, 0.28f, 0.21f), new Color(0.90f, 0.71f, 0.57f)
        };
        private static readonly Color[] Hairs =
        {
            new Color(0.10f, 0.08f, 0.08f), new Color(0.23f, 0.15f, 0.11f), new Color(0.38f, 0.25f, 0.16f), new Color(0.66f, 0.50f, 0.30f), new Color(0.46f, 0.21f, 0.11f), new Color(0.55f, 0.55f, 0.56f)
        };
        private static readonly Color Eyes = new Color(0.07f, 0.06f, 0.07f), Lips = new Color(0.50f, 0.24f, 0.22f), Paper = new Color(0.86f, 0.86f, 0.83f);

        private const float NeckHeight = 1.07f, NeckAhead = 0.03f, HeadHeight = 0.135f;   // the head turns about the top of the neck

        private sealed class Student
        {
            public Transform Head;
            public GameObject Rest, Raised;   // the right arm, on the desk or up; null for those who never ask
            public Quaternion Facing;
            public Vector3 Look;              // where the head is turned: down, to its right, tilted (degrees)
            public float NodIn = -1, Nodding = -1, PuzzledFor, NotesFor, NotesIn, Up;
        }

        private readonly List<Student> _all = new List<Student>();
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly System.Random _rng = new System.Random(5);
        private RoomLights _room;
        private Material _material;
        private int _asking = -1, _askedLast = -1;

        /// <summary>Seats the class. Returns null when the room's shader is missing.</summary>
        public static Students Build(Transform parent, RoomLights room)
        {
            if (room == null) return null;
            var go = new GameObject("Class");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<Students>();
            s._room = room;
            s._material = room.Borrow();
            var bodies = new MeshBuilder();
            for (int i = 0; i < Seating.Length; i++) s.Seat(i, bodies);
            s.Part("Bodies", bodies, Vector3.zero);
            return s;
        }

        private void OnDestroy()
        {
            if (_room != null) _room.GiveBack(_material); else Draw.Discard(_material);
            foreach (var m in _meshes) Draw.Discard(m);
        }

        // ---------------------------------------------------------------- what they do

        /// <summary>Most of them nod: that made sense.</summary>
        public void Nod()
        {
            foreach (var s in _all) if (_rng.NextDouble() < 0.75) s.NodIn = 0.35f * (float)_rng.NextDouble();
        }

        /// <summary>A few tilt their heads: that didn't sound right.</summary>
        public void Puzzled()
        {
            foreach (var s in _all) if (_rng.NextDouble() < 0.45) s.PuzzledFor = 2f + (float)_rng.NextDouble();
        }

        /// <summary>Someone in the first two rows raises a hand, never the same one twice in a row.</summary>
        public void Ask()
        {
            int next;
            do next = _rng.Next(CanAsk); while (next == _askedLast);
            HandUp(next);
        }

        /// <summary>Whoever asked last raises their hand again: the answer didn't help.</summary>
        public void AskAgain()
        {
            if (_askedLast < 0) Ask(); else if (_asking < 0) HandUp(_askedLast);
        }

        private void HandUp(int who)
        {
            HandDown();
            _asking = _askedLast = who;
            _all[who].Raised.SetActive(true);
            _all[who].Rest.SetActive(false);
            _all[who].Up = 0;
        }

        public void HandDown()
        {
            if (_asking < 0) return;
            _all[_asking].Raised.SetActive(false);
            _all[_asking].Rest.SetActive(true);
            _asking = -1;
        }

        /// <summary>The top of the head of whoever asked last, in the room's own space (stage metres); of someone in the middle when nobody has.</summary>
        public Vector3 Asker => _all[_askedLast < 0 ? 1 : _askedLast].Head.localPosition + Vector3.up * 0.28f;

        /// <summary>How high the voice of whoever asked last is: 1 is the device's own.</summary>
        public float Voice => _askedLast < 0 ? 1 : 0.86f + 0.44f * (_askedLast * 5 % CanAsk) / (CanAsk - 1f);

        /// <param name="learner">The learner's head, which they look at.</param>
        public void Tick(Transform learner, float dt)
        {
            Vector3 eyes = transform.InverseTransformPoint(learner.position);
            float soon = 1 - Mathf.Exp(-6 * dt);
            for (int i = 0; i < _all.Count; i++)
            {
                var s = _all[i];
                Vector3 to = Quaternion.Inverse(s.Facing) * (eyes - s.Head.localPosition - Vector3.up * HeadHeight);
                float right = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -65, 65), down = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                float sway = Time.time * 0.31f + i * 17.3f;
                var look = new Vector3(down + 5f * (Mathf.PerlinNoise(sway, 3.1f) - 0.5f), right + 9f * (Mathf.PerlinNoise(sway, 8.7f) - 0.5f), 6f * (Mathf.PerlinNoise(sway, 5.3f) - 0.5f));

                // Now and then someone writes something down. Whoever asks keeps looking at the learner.
                s.NotesIn -= dt;
                if (s.NotesIn < 0) { s.NotesFor = 1.5f + 2.5f * (float)_rng.NextDouble(); s.NotesIn = s.NotesFor + 4 + 10 * (float)_rng.NextDouble(); }
                if (s.NotesFor > 0)
                {
                    s.NotesFor -= dt;
                    if (i != _asking && s.PuzzledFor <= 0 && s.Nodding < 0) look = new Vector3(33, 4, 3);
                }
                if (s.PuzzledFor > 0) { s.PuzzledFor -= dt; look.z = i % 2 == 0 ? 15 : -15; }
                s.Look = Vector3.Lerp(s.Look, look, soon);

                float nod = 0;
                if (s.NodIn >= 0) { s.NodIn -= dt; if (s.NodIn < 0) s.Nodding = 0; }
                if (s.Nodding >= 0)
                {
                    const float seconds = 1.1f;
                    s.Nodding += dt;
                    float t = s.Nodding / seconds;
                    if (t >= 1) s.Nodding = -1; else nod = 11 * Mathf.Sin(t * 2 * Mathf.PI * 2) * (1 - t);
                }
                s.Head.localRotation = s.Facing * Quaternion.Euler(s.Look.x + nod, s.Look.y, s.Look.z);

                if (i == _asking && s.Up < 1)
                {
                    s.Up = Mathf.Min(1, s.Up + dt / 0.35f);
                    s.Raised.transform.localRotation = s.Facing * Quaternion.Euler(Mathf.Lerp(70, 0, Mathf.SmoothStep(0, 1, s.Up)), 0, 0);   // up from the desk
                }
            }
        }

        // ---------------------------------------------------------------- how they are built

        private void Seat(int i, MeshBuilder bodies)
        {
            var who = Seating[i];
            var seat = LectureHall.MiddleSeat(who.row, who.seat);
            Color shirt = Shirts[who.shirt], skin = Skins[who.skin], hair = Hairs[who.hair];
            float build = 0.96f + 0.08f * (i * 7 % 5) / 4f;   // shoulders differ a little
            var body = new Figure(bodies, seat);

            body.Tube(shirt, new[] { P(0, 0.42f, 0), P(0, 0.55f, 0), P(0, 0.72f, 0.012f), P(0, 0.86f, 0.024f), P(0, 0.945f, 0.03f), P(0, 1.0f, 0.03f), P(0, 1.035f, 0.03f) },
                      new[] { R(0.165f, 0.12f), R(0.155f, 0.115f), R(0.165f * build, 0.108f), R(0.192f * build, 0.108f), R(0.19f * build, 0.092f), R(0.125f, 0.076f), R(0.058f, 0.056f) }, 14);
            body.Tube(skin, new[] { P(0, 1.0f, NeckAhead), P(0, 1.13f, NeckAhead + 0.005f) }, new[] { R(0.05f, 0.05f), R(0.047f, 0.05f) }, 10);
            float shoulder = 0.185f * build;
            var left = new Figure(bodies, seat);
            RestingArm(left, -1, shoulder, shirt, skin);
            // Notes on the desk, at the angle people write at.
            if (i % 5 != 3) body.Sheet(Paper, P(i % 2 == 0 ? 0.03f : -0.05f, 0.744f, 0.47f), 0.21f, 0.28f, i % 2 == 0 ? 14 : -9);

            var s = new Student { Facing = seat.rotation, NotesIn = 3 + 14 * (float)_rng.NextDouble() };
            if (i < CanAsk)
            {
                Vector3 pivot = P(shoulder, 0.93f, 0.02f);
                var rest = new MeshBuilder();
                RestingArm(new Figure(rest, seat, pivot), 1, shoulder, shirt, skin);
                s.Rest = Part("Arm", rest, seat.position + seat.rotation * pivot, seat.rotation);
                var up = new MeshBuilder();
                RaisedArm(new Figure(up, seat, pivot), shoulder, shirt, skin);
                s.Raised = Part("Raised arm", up, seat.position + seat.rotation * pivot, seat.rotation);
                s.Raised.SetActive(false);
            }
            else RestingArm(body, 1, shoulder, shirt, skin);

            var neck = P(0, NeckHeight, NeckAhead);
            var head = new MeshBuilder();
            Head(new Figure(head, seat, neck), skin, hair, who.style);
            s.Head = Part("Head", head, seat.position + seat.rotation * neck, seat.rotation).transform;
            _all.Add(s);
        }

        private static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        private static Vector2 R(float side, float ahead) => new Vector2(side, ahead);

        private static void RestingArm(Figure f, int side, float shoulder, Color shirt, Color skin)
        {
            f.Tube(shirt, new[] { P(side * (shoulder - 0.03f), 0.96f, 0.02f), P(side * (shoulder + 0.012f), 0.91f, 0.03f), P(side * (shoulder + 0.045f), 0.80f, 0.14f), P(side * (shoulder + 0.02f), 0.782f, 0.25f), P(side * (shoulder - 0.075f), 0.778f, 0.37f) },
                   new[] { R(0.042f, 0.042f), R(0.052f, 0.052f), R(0.043f, 0.043f), R(0.038f, 0.038f), R(0.030f, 0.030f) }, 8);
            f.Ball(skin, P(side * (shoulder - 0.10f), 0.772f, 0.405f), P(0.032f, 0.024f, 0.048f), 8, 6);
        }

        private static void RaisedArm(Figure f, float shoulder, Color shirt, Color skin)
        {
            f.Tube(shirt, new[] { P(shoulder - 0.03f, 0.92f, 0.02f), P(shoulder + 0.015f, 0.965f, 0.025f), P(shoulder + 0.055f, 1.15f, 0.05f), P(shoulder + 0.045f, 1.28f, 0.055f), P(shoulder + 0.03f, 1.40f, 0.05f) },
                   new[] { R(0.045f, 0.045f), R(0.052f, 0.052f), R(0.044f, 0.044f), R(0.038f, 0.038f), R(0.030f, 0.030f) }, 8);
            f.Ball(skin, P(shoulder + 0.027f, 1.455f, 0.05f), P(0.036f, 0.056f, 0.022f), 8, 6);   // an open hand
        }

        private static void Head(Figure f, Color skin, Color hair, Hair style)
        {
            var middle = P(0, NeckHeight + HeadHeight, NeckAhead + 0.012f);
            var size = P(0.083f, 0.113f, 0.097f);
            f.Ball(skin, middle, size, 14, 10);
            f.Ball(skin, middle + P(0, -0.018f, size.z - 0.002f), P(0.011f, 0.015f, 0.014f), 6, 5);   // nose
            foreach (int side in new[] { -1, 1 })
            {
                f.Ball(Eyes, middle + P(side * 0.031f, 0.012f, size.z * 0.925f), P(0.0105f, 0.0145f, 0.007f), 8, 5);
                f.Ball(skin, middle + P(side * size.x, -0.005f, -0.005f), P(0.012f, 0.024f, 0.016f), 6, 5);   // ears
            }
            // A small smile, a strip bent round the face.
            f.Strip(Lips, 6, 0.007f, t =>
            {
                float x = Mathf.Lerp(0.024f, -0.024f, t), y = -0.057f + 7f * x * x;
                float z = size.z * Mathf.Sqrt(Mathf.Max(0, 1 - x * x / (size.x * size.x) - y * y / (size.y * size.y)));
                return middle + P(x, y, z + 0.002f);
            });
            // Hair: a cap over the top and the back, down to a line across the forehead.
            float puff = style == Hair.Curly ? 1.24f : 1.09f;
            f.Cap(hair, middle + P(0, 0.004f, -0.004f), size * puff, new Vector3(0, 0.78f, -0.62f), style == Hair.Curly ? 98 : 103, 14, 7);
            if (style == Hair.Long) f.Ball(hair, middle + P(0, -0.075f, -0.05f), P(0.098f, 0.155f, 0.062f), 12, 8);
            if (style == Hair.Bun) f.Ball(hair, middle + P(0, 0.095f, -0.085f), P(0.046f, 0.044f, 0.046f), 10, 7);
        }

        private GameObject Part(string name, MeshBuilder b, Vector3 at, Quaternion turn = default)
        {
            var mesh = b.ToMesh(name);
            _meshes.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            if (turn != default) go.transform.localRotation = turn;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        /// <summary>
        /// Rounded shapes for one person, given in their own space: x to their right, y up from the floor they sit on, z
        /// the way they face. The light on each point is that of the place in the hall where they sit.
        /// </summary>
        private readonly struct Figure
        {
            private readonly MeshBuilder _b;
            private readonly Pose _seat;
            private readonly bool _moves;
            private readonly Vector3 _pivot;

            /// <summary>Part of the mesh of all bodies.</summary>
            public Figure(MeshBuilder b, Pose seat) { _b = b; _seat = seat; _moves = false; _pivot = Vector3.zero; }
            /// <summary>A mesh of its own that turns about <paramref name="pivot"/>.</summary>
            public Figure(MeshBuilder b, Pose seat, Vector3 pivot) { _b = b; _seat = seat; _moves = true; _pivot = pivot; }

            private int Point(Vector3 p, Vector3 normal, Color paint)
            {
                Vector3 at = _seat.position + _seat.rotation * p;
                var c = LectureHall.Lit(at, _seat.rotation * normal, paint, 1.15f, 0.09f, 1f, 0f);
                return _b.Point(_moves ? p - _pivot : at, c, Vector2.zero);
            }

            /// <summary>A tube along a line of points, with its two radii at each (across, and the other way).</summary>
            public void Tube(Color paint, Vector3[] line, Vector2[] radii, int sides)
            {
                int first = _b.Points.Count, n = line.Length;
                Vector3 along = (line[n - 1] - line[0]).normalized, reference = Mathf.Abs(along.y) > 0.8f ? Vector3.forward : Vector3.up;
                for (int k = 0; k < n; k++)
                {
                    Vector3 t = (line[Mathf.Min(k + 1, n - 1)] - line[Mathf.Max(k - 1, 0)]).normalized;
                    Vector3 side = Vector3.Cross(t, reference).normalized, other = Vector3.Cross(side, t);
                    for (int j = 0; j < sides; j++)
                    {
                        float a = 2 * Mathf.PI * j / sides, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        Point(line[k] + side * (c * radii[k].x) + other * (s * radii[k].y), (side * (c / radii[k].x) + other * (s / radii[k].y)).normalized, paint);
                    }
                }
                for (int k = 0; k < n - 1; k++)
                for (int j = 0; j < sides; j++)
                {
                    int a = first + k * sides + j, d = first + k * sides + (j + 1) % sides;
                    _b.Quad(a, a + sides, d + sides, d);
                }
            }

            public void Ball(Color paint, Vector3 center, Vector3 size, int around, int up) => Cap(paint, center, size, Vector3.up, 180, around, up);

            /// <summary>The part of an egg shape within <paramref name="degrees"/> of a direction.</summary>
            public void Cap(Color paint, Vector3 center, Vector3 size, Vector3 toward, float degrees, int around, int up)
            {
                int first = _b.Points.Count;
                var turn = Quaternion.FromToRotation(Vector3.up, toward.normalized);
                for (int k = 0; k <= up; k++)
                {
                    float a = degrees * Mathf.Deg2Rad * (1 - (float)k / up);   // from the edge to the middle
                    for (int j = 0; j <= around; j++)
                    {
                        float b = 2 * Mathf.PI * j / around;
                        Vector3 n = turn * new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                        Point(center + Vector3.Scale(n, size), new Vector3(n.x / size.x, n.y / size.y, n.z / size.z).normalized, paint);
                    }
                }
                for (int k = 0; k < up; k++)
                for (int j = 0; j < around; j++)
                {
                    int a = first + k * (around + 1) + j;
                    _b.Quad(a, a + around + 1, a + around + 2, a + 1);
                }
            }

            /// <summary>A thin strip that faces ahead, from the person's right (t = 0) to their left.</summary>
            public void Strip(Color paint, int pieces, float width, System.Func<float, Vector3> line)
            {
                int first = _b.Points.Count;
                for (int k = 0; k <= pieces; k++)
                {
                    float t = (float)k / pieces, half = width / 2 * Mathf.Sqrt(Mathf.Max(0.15f, 1 - Mathf.Pow(2 * t - 1, 4)));
                    Vector3 p = line(t);
                    Point(p + Vector3.down * half, Vector3.forward, paint);
                    Point(p + Vector3.up * half, Vector3.forward, paint);
                }
                for (int k = 0; k < pieces; k++) { int a = first + 2 * k; _b.Quad(a, a + 1, a + 3, a + 2); }
            }

            /// <summary>A sheet of paper lying flat.</summary>
            public void Sheet(Color paint, Vector3 center, float width, float depth, float degrees)
            {
                var turn = Quaternion.Euler(0, degrees, 0);
                Vector3 x = turn * Vector3.right * (width / 2), z = turn * Vector3.forward * (depth / 2);
                _b.Quad(Point(center - x - z, Vector3.up, paint), Point(center - x + z, Vector3.up, paint), Point(center + x + z, Vector3.up, paint), Point(center + x - z, Vector3.up, paint));
            }
        }
    }
}
