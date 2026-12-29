using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning.Story;
using FeelTheMath.Lessons.RealWorld;
using UnityEngine;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>
    /// The observatory as a model on the bench below the board. Every part belongs to a course: it is dark at first, gets
    /// brighter with each topic that is passed, and has its full colour, and moves, once the course is done.
    /// </summary>
    internal sealed class ObservatoryModel
    {
        private static readonly Color Dark = new Color(0.10f, 0.15f, 0.14f), Lamp = new Color(1f, 0.86f, 0.45f);
        private const float TowerTop = 0.075f, DomeSize = 0.165f, Celebration = 1.6f;

        private sealed class Part
        {
            public Transform Root;
            /// <summary>How much of the course is done, 0 to 1.</summary>
            public float Share;
            public bool Works => Share >= 1;
            public readonly List<(Renderer renderer, Color color)> Skin = new List<(Renderer, Color)>();
        }

        private readonly Palette _palette;
        private readonly Part[] _parts;
        private readonly Part _shown, _new;   // the course that is open, and one that has just been finished
        private Transform _cups, _vane, _dome, _gear, _telescope, _springs, _blink;
        private readonly Transform[] _dishes = new Transform[2];
        private float _time;

        /// <param name="course">The course whose part glows a little, or null.</param>
        public static ObservatoryModel Build(LessonContext ctx, StoryCourse course = null) => new ObservatoryModel(ctx, course);

        private ObservatoryModel(LessonContext ctx, StoryCourse course)
        {
            _palette = ctx.Palette;
            var bench = Scene.Bench(ctx);
            var courses = StoryBook.Courses.ToArray();
            var p = StoryMode.Progress;
            _parts = courses.Select(c =>
            {
                var root = new GameObject(c.Part).transform;
                root.SetParent(bench, false);
                return new Part { Root = root, Share = (float)p.PassedTopics(c) / c.TopicCount };
            }).ToArray();
            int shown = Array.IndexOf(courses, course), fresh = Array.IndexOf(courses, StoryMode.JustRepaired);
            _shown = shown < 0 ? null : _parts[shown];
            _new = fresh < 0 ? null : _parts[fresh];
            StoryMode.JustRepaired = null;

            Draw.Shape(PrimitiveType.Sphere, bench, new Vector3(0, -0.004f, 0), new Vector3(1.42f, 0.05f, 0.44f), _palette.Lit(new Color(0.11f, 0.20f, 0.14f)));   // the hill
            Tower(_parts[0]);
            WeatherStation(_parts[1]);
            Dome(_parts[2]);
            Mount(_parts[5], _parts[3], _parts[4], _parts[6]);
            Dampers(_parts[7]);
            LightsAndDishes(_parts[8]);
            foreach (var part in _parts) Paint(part, 1);
        }

        // ---------------------------------------------------------------- the parts

        private static Transform Add(Part part, Transform parent, PrimitiveType type, Vector3 at, Vector3 size, Color color)
        {
            var go = Draw.Shape(type, parent, at, size, Draw.Palette.Lit(color));
            part.Skin.Add((go.GetComponent<Renderer>(), color));
            return go.transform;
        }

        private static Transform Boxes(Part part, Transform parent, Color color, params (Vector3, Vector3)[] boxes)
        {
            var go = Draw.Boxes(parent, Draw.Palette.Lit(color), boxes);
            part.Skin.Add((go.GetComponent<Renderer>(), color));
            return go.transform;
        }

        private static Transform Sheet(Part part, Transform parent, Mesh mesh, Vector3 at, Vector3 size, Color color)
        {
            var t = Add(part, parent, PrimitiveType.Cube, at, size, color);
            t.GetComponent<MeshFilter>().sharedMesh = mesh;
            return t;
        }

        private static Transform Pivot(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        /// <summary>Pre-calculus: the round tower with its stairs and its ramp.</summary>
        private static void Tower(Part part)
        {
            var stone = new Color(0.70f, 0.62f, 0.50f);
            Add(part, part.Root, PrimitiveType.Cylinder, new Vector3(0, TowerTop / 2, 0), new Vector3(0.35f, TowerTop / 2, 0.35f), stone);
            Add(part, part.Root, PrimitiveType.Cylinder, new Vector3(0, TowerTop, 0), new Vector3(0.365f, 0.004f, 0.365f), new Color(0.80f, 0.73f, 0.62f));
            Boxes(part, part.Root, new Color(0.60f, 0.52f, 0.42f), Enumerable.Range(0, 5).Select(i =>
                (new Vector3(-0.255f + i * 0.021f, 0.018f + i * 0.0065f, -0.03f), new Vector3(0.022f, 0.026f + i * 0.013f, 0.075f))).ToArray());
            var ramp = Add(part, part.Root, PrimitiveType.Cube, new Vector3(0.215f, 0.042f, -0.03f), new Vector3(0.125f, 0.01f, 0.075f), new Color(0.60f, 0.52f, 0.42f));
            ramp.localRotation = Quaternion.Euler(0, 0, -30);
        }

        /// <summary>Statistics: a mast with cups that turn in the wind, a white box, and the forecast.</summary>
        private void WeatherStation(Part part)
        {
            var at = Pivot(part.Root, "Station", new Vector3(-0.47f, 0.012f, 0));
            var white = new Color(0.90f, 0.90f, 0.86f);
            Add(part, at, PrimitiveType.Cylinder, new Vector3(0, 0.1f, 0), new Vector3(0.009f, 0.1f, 0.009f), white);
            Boxes(part, at, white, (new Vector3(-0.085f, 0.075f, 0.01f), new Vector3(0.062f, 0.055f, 0.055f)), (new Vector3(-0.11f, 0.025f, 0.01f), new Vector3(0.006f, 0.05f, 0.006f)), (new Vector3(-0.06f, 0.025f, 0.01f), new Vector3(0.006f, 0.05f, 0.006f)));
            Boxes(part, at, new Color(0.45f, 0.47f, 0.46f), (new Vector3(-0.085f, 0.085f, -0.02f), new Vector3(0.052f, 0.005f, 0.006f)), (new Vector3(-0.085f, 0.075f, -0.02f), new Vector3(0.052f, 0.005f, 0.006f)), (new Vector3(-0.085f, 0.065f, -0.02f), new Vector3(0.052f, 0.005f, 0.006f)));
            _cups = Pivot(at, "Cups", new Vector3(0, 0.205f, 0));
            for (int i = 0; i < 3; i++)
            {
                var arm = Pivot(_cups, "Arm", Vector3.zero);
                arm.localRotation = Quaternion.Euler(0, i * 120, 0);
                Add(part, arm, PrimitiveType.Cube, new Vector3(0.02f, 0, 0), new Vector3(0.04f, 0.004f, 0.004f), white);
                Add(part, arm, PrimitiveType.Sphere, new Vector3(0.042f, 0, 0), Vector3.one * 0.022f, Palette.Slope);
            }
            _vane = Pivot(at, "Vane", new Vector3(0, 0.155f, 0));
            Boxes(part, _vane, new Color(0.75f, 0.33f, 0.28f), (new Vector3(0, 0, 0), new Vector3(0.085f, 0.005f, 0.005f)), (new Vector3(0.036f, 0.004f, 0), new Vector3(0.024f, 0.022f, 0.003f)));
            if (!part.Works) return;
            Draw.Text(at, "Thursday:\nclear", new Vector3(0.03f, 0.06f, -0.04f), 0.02f, Palette.Area, TextAnchor.MiddleLeft).transform.localRotation = Quaternion.Euler(20, 0, 0);
        }

        /// <summary>Calculus 1: the dome, open toward the learner so that the telescope can be seen.</summary>
        private void Dome(Part part)
        {
            _dome = Pivot(part.Root, "Dome", new Vector3(0, TowerTop + 0.004f, 0));
            Sheet(part, _dome, Shell, Vector3.zero, Vector3.one * DomeSize, new Color(0.62f, 0.72f, 0.80f));
            foreach (int side in new[] { -1, 1 })   // the rails of the opening
            {
                var rail = Pivot(_dome, "Rail", Vector3.zero);
                rail.localRotation = Quaternion.Euler(0, side * OpenHalf, 0);
                for (int i = 0; i < 6; i++)
                {
                    float a = (i + 0.5f) * 15 * Mathf.Deg2Rad;
                    var piece = Add(part, rail, PrimitiveType.Cube, new Vector3(0, Mathf.Sin(a), -Mathf.Cos(a)) * DomeSize, new Vector3(0.007f, 0.0445f, 0.007f), new Color(0.45f, 0.54f, 0.62f));
                    piece.localRotation = Quaternion.Euler((i + 0.5f) * 15, 0, 0);
                }
            }
        }

        /// <summary>
        /// Linear Algebra 1: the fork and the frame of the telescope, with what is fixed to them: the clock drive's wheel
        /// (Calculus 2), the mirror at the bottom (Calculus 3) and the camera where its light meets (Linear Algebra 2).
        /// </summary>
        private void Mount(Part mount, Part drive, Part mirror, Part camera)
        {
            const float floor = TowerTop + 0.034f, pivot = floor + 0.072f;
            var steel = new Color(0.30f, 0.50f, 0.68f);
            Add(mount, mount.Root, PrimitiveType.Cylinder, new Vector3(0, floor, 0), new Vector3(0.15f, 0.005f, 0.15f), steel);
            Boxes(mount, mount.Root, steel, (new Vector3(-0.065f, floor + 0.04f, 0), new Vector3(0.012f, 0.08f, 0.034f)), (new Vector3(0.065f, floor + 0.04f, 0), new Vector3(0.012f, 0.08f, 0.034f)));
            _telescope = Pivot(mount.Root, "Telescope", new Vector3(0, pivot, 0));
            const float r = 0.045f, bottom = -0.045f, top = 0.115f;
            float middle = (bottom + top) / 2, tall = top - bottom;
            var frame = new List<(Vector3, Vector3)>();
            foreach (float y in new[] { bottom, 0f, top })
            foreach (int side in new[] { -1, 1 })
            {
                frame.Add((new Vector3(side * r, y, 0), new Vector3(0.007f, 0.007f, 2 * r + 0.007f)));
                frame.Add((new Vector3(0, y, side * r), new Vector3(2 * r, 0.007f, 0.007f)));
            }
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) frame.Add((new Vector3(x * r, middle, z * r), new Vector3(0.006f, tall, 0.006f)));
            Boxes(mount, _telescope, new Color(0.40f, 0.62f, 0.80f), frame.ToArray());

            Add(mirror, _telescope, PrimitiveType.Cylinder, new Vector3(0, bottom + 0.006f, 0), new Vector3(0.08f, 0.004f, 0.08f), new Color(0.86f, 0.95f, 1f));
            Boxes(camera, _telescope, Palette.Solid, (new Vector3(0, top - 0.012f, 0), new Vector3(0.028f, 0.034f, 0.028f)), (new Vector3(0, top, 0), new Vector3(2 * r, 0.004f, 0.004f)));
            if (mirror.Works)   // its light meets in one point
                foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                    Draw.Line(_telescope, Palette.Highlight, 0.0025f, new Vector3(x * 0.026f, bottom + 0.012f, z * 0.026f), new Vector3(0, top - 0.03f, 0));
            if (camera.Works) _blink = Draw.Shape(PrimitiveType.Sphere, _telescope, new Vector3(0, top + 0.012f, -0.008f), Vector3.one * 0.011f, _palette.Unlit(Palette.Area)).transform;

            var brass = new Color(0.88f, 0.66f, 0.26f);
            _gear = Pivot(drive.Root, "Wheel", new Vector3(0.088f, floor + 0.03f, -0.02f));
            var disc = Add(drive, _gear, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.052f, 0.005f, 0.052f), brass);
            disc.localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 4; i++) Add(drive, _gear, PrimitiveType.Cube, Vector3.zero, new Vector3(0.066f, 0.009f, 0.007f), brass).localRotation = Quaternion.Euler(0, 0, i * 45 + 22.5f);
            Add(drive, _gear, PrimitiveType.Sphere, new Vector3(0, 0, -0.006f), Vector3.one * 0.014f, new Color(0.55f, 0.38f, 0.16f));
        }

        /// <summary>Differential Equations: springs under the telescope.</summary>
        private void Dampers(Part part)
        {
            _springs = Pivot(part.Root, "Springs", new Vector3(0, TowerTop + 0.004f, 0));
            foreach (float x in new[] { -0.052f, 0f, 0.052f })
            {
                Add(part, _springs, PrimitiveType.Cylinder, new Vector3(x, 0.014f, -0.045f), new Vector3(0.008f, 0.014f, 0.008f), new Color(0.55f, 0.57f, 0.60f));
                for (int k = 0; k < 4; k++) Add(part, _springs, PrimitiveType.Cylinder, new Vector3(x, 0.004f + k * 0.0068f, -0.045f), new Vector3(0.024f, 0.0014f, 0.024f), Palette.Slope).localRotation = Quaternion.Euler(0, 0, 8);
            }
        }

        /// <summary>Applied Electromagnetism: windows, lamps, and the two dishes that listen.</summary>
        private void LightsAndDishes(Part part)
        {
            for (int i = -2; i <= 2; i++)
            {
                float a = i * 26 * Mathf.Deg2Rad;
                Light(part, part.Root, PrimitiveType.Cube, new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a)) * 0.1745f + new Vector3(0, 0.046f, 0), new Vector3(0.022f, 0.028f, 0.004f)).localRotation = Quaternion.Euler(0, -i * 26, 0);
            }
            foreach (float x in new[] { -0.33f, -0.62f, 0.31f, 0.47f, 0.63f })
            {
                float z = -0.13f + 0.09f * Mathf.Abs(x);
                Add(part, part.Root, PrimitiveType.Cylinder, new Vector3(x, 0.035f, z), new Vector3(0.005f, 0.03f, 0.005f), new Color(0.35f, 0.36f, 0.38f));
                Light(part, part.Root, PrimitiveType.Sphere, new Vector3(x, 0.069f, z), Vector3.one * 0.017f);
            }
            var white = new Color(0.86f, 0.88f, 0.90f);
            for (int i = 0; i < 2; i++)
            {
                var foot = Pivot(part.Root, "Dish", new Vector3(0.40f + i * 0.17f, 0.015f, 0.04f - i * 0.03f));
                Add(part, foot, PrimitiveType.Cylinder, new Vector3(0, 0.05f, 0), new Vector3(0.016f, 0.05f, 0.016f), new Color(0.50f, 0.52f, 0.55f));
                _dishes[i] = Pivot(foot, "Head", new Vector3(0, 0.105f, 0));
                Sheet(part, _dishes[i], Bowl, Vector3.zero, Vector3.one * (0.068f - i * 0.01f), white);
                Add(part, _dishes[i], PrimitiveType.Cube, new Vector3(0, 0.028f, 0), new Vector3(0.003f, 0.05f, 0.003f), white);
                Add(part, _dishes[i], PrimitiveType.Sphere, new Vector3(0, 0.054f, 0), Vector3.one * 0.011f, Palette.Curve);
            }
        }

        /// <summary>Something that shines when the power is on.</summary>
        private Transform Light(Part part, Transform parent, PrimitiveType type, Vector3 at, Vector3 size) =>
            Draw.Shape(type, parent, at, size, part.Works ? _palette.Unlit(Lamp) : _palette.Lit(new Color(0.05f, 0.07f, 0.07f))).transform;

        // ---------------------------------------------------------------- light and motion

        /// <param name="glow">1 as it is; more is brighter.</param>
        private void Paint(Part part, float glow)
        {
            float share = part.Works ? 1 : 0.1f + 0.45f * part.Share;
            foreach (var (renderer, color) in part.Skin)
            {
                var c = Color.Lerp(Dark, color, share) * glow;
                c.a = 1;
                renderer.sharedMaterial = _palette.Lit(c);
            }
        }

        private int _glowStep = -1;

        public void Tick(float dt)
        {
            _time += dt;
            float t = _time;
            if (_parts[1].Works)
            {
                _cups.localRotation = Quaternion.Euler(0, t * 150 + 40 * Mathf.Sin(t * 0.7f), 0);
                _vane.localRotation = Quaternion.Euler(0, 25 * Mathf.Sin(t * 0.5f) + 8 * Mathf.Sin(t * 1.9f), 0);
            }
            if (_parts[2].Works) _dome.localRotation = Quaternion.Euler(0, 28 * Mathf.Sin(t * 0.25f), 0);
            if (_parts[3].Works) _gear.localRotation = Quaternion.Euler(0, 0, -Mathf.Floor(t * 2) * 7.5f - 7.5f * Mathf.SmoothStep(0, 1, Mathf.Min(1, t * 2 % 1 * 4)));   // tick, tick
            _telescope.localRotation = _parts[5].Works ? Quaternion.Euler(-32 - 8 * Mathf.Sin(t * 0.31f), 0, 16 * Mathf.Sin(t * 0.25f)) : Quaternion.Euler(-32, 0, 0);
            if (_blink) _blink.gameObject.SetActive(t % 1.6f < 0.8f);
            if (_parts[7].Works)
            {
                float since = t % 6;   // a push of the wind, and the swing dies away
                _springs.localScale = new Vector3(1, 1 - 0.16f * Mathf.Exp(-since * 1.3f) * Mathf.Cos(since * 7), 1);
            }
            for (int i = 0; i < 2; i++) _dishes[i].localRotation = Quaternion.Euler(-38, _parts[8].Works ? 30 * Mathf.Sin(t * 0.3f + i * 0.5f) : 0, 0);

            // A finished part jumps for joy; the part of the open course breathes.
            if (_new != null) _new.Root.localScale = Vector3.one * (1 + (t < Celebration ? 0.22f * Mathf.Sin(Mathf.PI * t / Celebration) : 0));
            if (_shown == null || _shown.Works) return;
            int step = Mathf.RoundToInt((Mathf.Sin(t * 2.2f) + 1) * 6);   // few steps: each is a material of its own
            if (step == _glowStep) return;
            _glowStep = step;
            Paint(_shown, 1.2f + step * 0.09f);
        }

        // ---------------------------------------------------------------- shapes

        private const float OpenHalf = 78;   // degrees to each side of the learner that the dome is open
        private static Mesh _shell, _bowl;

        /// <summary>Half a ball of radius 1 on the ground, without the part that faces the learner.</summary>
        private static Mesh Shell => _shell ? _shell : _shell = Surface("Dome", 26, 9, (u, v) =>
        {
            float around = Mathf.Lerp(OpenHalf, 360 - OpenHalf, u) * Mathf.Deg2Rad, up = v * Mathf.PI / 2;
            return new Vector3(-Mathf.Sin(around) * Mathf.Cos(up), Mathf.Sin(up), -Mathf.Cos(around) * Mathf.Cos(up));
        });

        /// <summary>A dish of radius 1 that opens upward: a paraboloid, so what comes from above meets in one point.</summary>
        private static Mesh Bowl => _bowl ? _bowl : _bowl = Surface("Dish", 20, 5, (u, v) =>
            new Vector3(-Mathf.Sin(u * 2 * Mathf.PI) * v, 0.38f * v * v, -Mathf.Cos(u * 2 * Mathf.PI) * v));

        /// <summary>A thin sheet that can be seen from both sides.</summary>
        private static Mesh Surface(string name, int nu, int nv, Func<float, float, Vector3> at)
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int side = 0; side < 2; side++)
            {
                int first = points.Count;
                for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++) points.Add(at((float)i / nu, (float)j / nv));
                for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    int a = first + i * (nv + 1) + j, b = a + 1, c = b + nv + 1, d = a + nv + 1;
                    triangles.AddRange(side == 0 ? new[] { a, b, c, a, c, d } : new[] { a, c, b, a, d, c });
                }
            }
            var mesh = new Mesh { name = name, vertices = points.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
