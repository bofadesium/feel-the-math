using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Learning.Graphing;
using UnityEngine;

namespace FeelTheMath.Lessons.Graphing
{
    /// <summary>
    /// A floating cube of 3D space: the axes, a floor grid, and every graph drawn inside it. The cube shows
    /// [-Range, Range] on all three axes. Math z is up; math x is to the right and math y is away from you, the way
    /// a room's east, north and up are. Turn it with <see cref="Rotate"/>; text labels always face the viewer.
    /// </summary>
    public sealed class GraphSpace
    {
        /// <summary>Half the desk-size cube's edge, metres.</summary>
        public const float HalfSize = 0.28f;
        private const int CurveSamples = 480;
        /// <summary>Thinner lines than this flicker in the headset.</summary>
        private const float MinLine = 0.003f;

        /// <summary>Half this cube's edge, metres: <see cref="HalfSize"/> on the desk, metres wide in Graph world.</summary>
        public readonly float Half;
        // Line widths and text sizes grow with the cube; a room-size surface gets a finer mesh, wire every unit.
        private readonly float _k;
        // Text and the point marker stop growing at 4x: at room size full scaling made labels half a metre tall, right in your face.
        private readonly float _t;
        private readonly int _cells, _wireEvery;
        public const float DefaultYaw = -30f, DefaultPitch = -18f;   // seen a little from above
        public const float MinPitch = -45f, MaxPitch = 80f;

        public readonly Transform Root;
        public readonly Transform Pivot;
        public double Range { get; private set; } = 5;
        public float Yaw { get; private set; } = DefaultYaw;
        public float Pitch { get; private set; } = DefaultPitch;

        private readonly Palette _palette;
        private readonly Transform _frame;
        private readonly Transform[] _slots;
        private readonly List<Mesh>[] _meshes;
        private readonly GraphEntry[] _entries;
        private readonly Dictionary<Collider, int> _surfaceSlot = new Dictionary<Collider, int>();
        private readonly List<Transform> _labels = new List<Transform>();

        public GraphSpace(Transform parent, Vector3 worldPosition, Quaternion worldRotation, Palette palette, int slots, float half = HalfSize)
        {
            Half = half;
            _k = half / HalfSize;
            _t = Mathf.Min(_k, 4f);
            bool big = half > HalfSize * 2;
            _cells = big ? 90 : 40;
            _wireEvery = big ? 9 : 5;
            _palette = palette;
            Root = new GameObject("GraphSpace").transform;
            Root.SetParent(parent, false);
            Root.SetPositionAndRotation(worldPosition, worldRotation);
            Pivot = new GameObject("Pivot").transform;
            Pivot.SetParent(Root, false);
            _frame = new GameObject("Frame").transform;
            _frame.SetParent(Pivot, false);
            _slots = new Transform[slots];
            _meshes = new List<Mesh>[slots];
            _entries = new GraphEntry[slots];
            for (int i = 0; i < slots; i++)
            {
                _slots[i] = new GameObject("Graph " + (i + 1)).transform;
                _slots[i].SetParent(Pivot, false);
                _meshes[i] = new List<Mesh>();
            }
            ApplyRotation();
            BuildFrame();
        }

        private float Scale => Half / (float)Range;

        /// <summary>Math (x, y, z) to the pivot's local space.</summary>
        public Vector3 ToLocal(double x, double y, double z) => new Vector3((float)x, (float)z, (float)y) * Scale;

        /// <summary>Math (x, y, z) to a world position.</summary>
        public Vector3 ToWorld(double x, double y, double z) => Pivot.TransformPoint(ToLocal(x, y, z));

        /// <summary>A world position to math (x, y, z).</summary>
        public (double x, double y, double z) ToMath(Vector3 world)
        {
            var l = Pivot.InverseTransformPoint(world) / Scale;
            return (l.x, l.z, l.y);
        }

        /// <summary>A world direction to math (x, y, z) components (no scaling).</summary>
        public (double x, double y, double z) DirectionToMath(Vector3 world)
        {
            var l = Pivot.InverseTransformDirection(world);
            return (l.x, l.z, l.y);
        }

        // ------------------------------------------------------------------ view

        public void Rotate(float yawDegrees, float pitchDegrees)
        {
            Yaw = Mathf.Repeat(Yaw + yawDegrees + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(Pitch + pitchDegrees, MinPitch, MaxPitch);
            ApplyRotation();
        }

        /// <summary>Sets the view outright: Graph world uses (0, 0) so the floor is level.</summary>
        public void SetView(float yaw, float pitch)
        {
            Yaw = yaw; Pitch = pitch;
            ApplyRotation();
        }

        public void ResetView()
        {
            Yaw = DefaultYaw; Pitch = DefaultPitch;
            ApplyRotation();
        }

        private void ApplyRotation() => Pivot.localRotation = Quaternion.Euler(Pitch, Yaw, 0);

        /// <summary>Changes how much of space the cube shows, and redraws everything at the new scale.</summary>
        public void SetRange(double range)
        {
            Range = range;
            BuildFrame();
            for (int i = 0; i < _slots.Length; i++) Render(i, _entries[i]);
        }

        /// <summary>Turns every label toward the viewer so it stays readable however the cube is turned.</summary>
        public void FaceLabels(Vector3 viewer)
        {
            foreach (var t in _labels)
            {
                if (t == null) continue;
                var d = t.position - viewer;
                if (d.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(d, Vector3.up);
            }
        }

        /// <summary>True if the ray passes through the cube (with a little margin to make it easy to grab).</summary>
        public bool RayHitsCube(Ray worldRay)
        {
            var local = new Ray(Pivot.InverseTransformPoint(worldRay.origin), Pivot.InverseTransformDirection(worldRay.direction));
            return new Bounds(Vector3.zero, Vector3.one * Half * 2.3f).IntersectRay(local);
        }

        /// <summary>Where the ray first meets a surface graph: its slot, the spot (in the pivot's space) and the math (x, y) there.</summary>
        public bool TryTrace(Ray worldRay, out int slot, out Vector3 spot, out double x, out double y)
        {
            slot = -1; x = y = 0; spot = default;
            if (!Physics.Raycast(worldRay, out var hit, 10f * Mathf.Max(1f, _k))) return false;
            if (!_surfaceSlot.TryGetValue(hit.collider, out slot)) { slot = -1; return false; }
            spot = Pivot.InverseTransformPoint(hit.point);
            x = spot.x / Scale;
            y = spot.z / Scale;
            return true;
        }

        // ------------------------------------------------------------------ frame

        private void BuildFrame()
        {
            _labels.RemoveAll(t => t == null || t.IsChildOf(_frame));
            Draw.Clear(_frame);
            float h = Half;

            // Cube edges.
            var c = new[]
            {
                new Vector3(-h, -h, -h), new Vector3(h, -h, -h), new Vector3(h, -h, h), new Vector3(-h, -h, h),
                new Vector3(-h, h, -h), new Vector3(h, h, -h), new Vector3(h, h, h), new Vector3(-h, h, h),
            };
            int[,] edges = { { 0, 1 }, { 1, 2 }, { 2, 3 }, { 3, 0 }, { 4, 5 }, { 5, 6 }, { 6, 7 }, { 7, 4 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
            for (int e = 0; e < edges.GetLength(0); e++) Line3D(_frame, Palette.Grid, 0.0018f * _k, c[edges[e, 0]], c[edges[e, 1]]);

            // Floor grid on z = 0, ten squares a side.
            for (int k = -5; k <= 5; k++)
            {
                if (k == 0) continue;
                float g = h * k / 5f;
                Line3D(_frame, Palette.Grid, 0.0009f * _k, new Vector3(g, 0, -h), new Vector3(g, 0, h));
                Line3D(_frame, Palette.Grid, 0.0009f * _k, new Vector3(-h, 0, g), new Vector3(h, 0, g));
            }

            // Axes through the origin, with their letters past the positive end and the range at both ends.
            string r = Draw.F(Range, Range < 1 ? 1 : 0);
            Axis(new Vector3(1, 0, 0), "x", r);
            Axis(new Vector3(0, 0, 1), "y", r);
            Axis(new Vector3(0, 1, 0), "z", r);
        }

        private void Axis(Vector3 dir, string name, string range)
        {
            float h = Half;
            Line3D(_frame, Palette.Axis, 0.003f * _k, -dir * h, dir * h);
            Label(_frame, name, dir * (h + 0.04f * _t), 0.03f * _t, Palette.Axis);
            Label(_frame, range, dir * h + new Vector3(0, -0.025f * _t, 0), 0.016f * _t, Palette.Muted);
            Label(_frame, "-" + range, -dir * h + new Vector3(0, -0.025f * _t, 0), 0.016f * _t, Palette.Muted);
        }

        private void Label(Transform parent, string text, Vector3 local, float height, Color color)
        {
            var tm = Draw.Text(parent, text, local, height, color);
            _labels.Add(tm.transform);
        }

        private static LineRenderer Line3D(Transform parent, Color color, float width, params Vector3[] pts)
        {
            var lr = Draw.Line(parent, color, Mathf.Max(width, MinLine), pts);
            lr.alignment = LineAlignment.View;
            return lr;
        }

        // ------------------------------------------------------------------ graphs

        public void Clear(int slot) => Render(slot, null);

        /// <summary>Draws (or redraws) one graph in its slot's colour. Null clears the slot.</summary>
        public void Render(int slot, GraphEntry entry, Color? color = null)
        {
            _entries[slot] = entry;
            var root = _slots[slot];
            foreach (var m in _meshes[slot]) if (m != null) UnityEngine.Object.Destroy(m);
            _meshes[slot].Clear();
            var stale = new List<Collider>();
            foreach (var kv in _surfaceSlot) if (kv.Value == slot) stale.Add(kv.Key);
            foreach (var k in stale) _surfaceSlot.Remove(k);
            _labels.RemoveAll(t => t == null || t.IsChildOf(root));
            Draw.Clear(root);
            if (entry == null) return;
            if (color.HasValue) _colors[slot] = color.Value;
            var col = _colors.TryGetValue(slot, out var cc) ? cc : Palette.Curve;

            switch (entry.Kind)
            {
                case GraphKind.Surface: BuildSurface(slot, root, entry, col); break;
                case GraphKind.PlaneCurve:
                case GraphKind.SpaceCurve:
                    foreach (var run in entry.SampleCurve(Range, CurveSamples))
                    {
                        var pts = new Vector3[run.Count];
                        for (int i = 0; i < run.Count; i++) pts[i] = ToLocal(run[i].x, run[i].y, run[i].z);
                        Line3D(root, col, 0.006f * _k, pts);
                    }
                    break;
                case GraphKind.Point:
                    var p = entry.At(0);
                    if (Math.Abs(p.x) > Range || Math.Abs(p.y) > Range || Math.Abs(p.z) > Range) break;
                    var at = ToLocal(p.x, p.y, p.z);
                    Draw.Shape(PrimitiveType.Sphere, root, at, Vector3.one * 0.022f * _t, _palette.Lit(col));
                    float above = _k > _t ? 0.1f : 0.035f;   // in a graph as big as a room, a hillside would cut off a label close to the point
                    Label(root, $"({Draw.F(p.x, 1)}, {Draw.F(p.y, 1)}, {Draw.F(p.z, 1)})", at + new Vector3(0, above * _t, 0), 0.018f * _t, col);
                    break;
            }
        }

        private readonly Dictionary<int, Color> _colors = new Dictionary<int, Color>();

        private void BuildSurface(int slot, Transform root, GraphEntry entry, Color color)
        {
            var surface = new SurfaceMesh(entry.Height, Range, _cells, _wireEvery);
            int count = surface.Vertices.Count;
            var verts = new Vector3[count * 2];
            for (int k = 0; k < count; k++)
            {
                var (x, y, z) = surface.Vertices[k];
                verts[k] = verts[count + k] = ToLocal(x, y, z);
            }

            // Every triangle is also drawn back to front on a second copy of the vertices, so both sides are lit.
            var tris = new List<int>(surface.Triangles.Count * 2);
            for (int k = 0; k < surface.Triangles.Count; k += 3)
            {
                int a = surface.Triangles[k], b = surface.Triangles[k + 1], c = surface.Triangles[k + 2];
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(count + a); tris.Add(count + c); tris.Add(count + b);
            }

            var mesh = new Mesh { name = "Surface " + (slot + 1) };
            if (verts.Length > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _meshes[slot].Add(mesh);

            var go = new GameObject("Surface", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _palette.Lit(color);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (tris.Count > 0)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                _surfaceSlot[mc] = slot;
            }

            // A darker wire grid on the surface makes its shape easy to read in depth.
            var wire = Color.Lerp(color, Color.black, 0.5f);
            var lift = new Vector3(0, 0.0012f * _k, 0);
            foreach (var run in surface.Wires)
            {
                var pts = new Vector3[run.Count];
                for (int i = 0; i < pts.Length; i++) pts[i] = verts[run[i]] + lift;
                Line3D(root, wire, 0.0016f * _k, pts);
            }
        }

        /// <summary>Frees the meshes this space made. Its GameObjects go with the step root.</summary>
        public void Dispose()
        {
            foreach (var list in _meshes)
            foreach (var m in list)
                if (m != null) UnityEngine.Object.Destroy(m);
        }
    }
}
