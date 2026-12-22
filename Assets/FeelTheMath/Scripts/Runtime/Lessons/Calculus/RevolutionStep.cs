using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Maths;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc1
{
    /// <summary>
    /// A curve floats in front of you, hinged on a horizontal axis. Grab it and roll it around the axis: it sweeps
    /// out a solid, and the volume so far fills in. A full turn gives the solid of revolution, V = pi * integral r(x)^2 dx.
    /// </summary>
    public sealed class RevolutionStep : LessonStep
    {
        internal const double A = 0, B = 0.8;          // metres along the axis
        private const int XSamples = 48, FullTurnSegments = 72;
        internal static double R(double u) => 0.1 + 0.07 * Math.Sin(3.75 * u + 0.5) + 0.06 * u;

        private Transform _root;
        private Mesh _mesh;
        private LineRenderer _profile, _startEdge;
        private Transform _handle;
        private double _theta, _full;
        private bool _dragging;
        private float _lastY;
        private TextMesh _swept;

        public override string Title => "Spin a curve into a solid";
        public override string Instructions =>
            "In front of you is a curve on a white axis. Point at it, hold the trigger and drag up or down to roll it " +
            "around the axis. Twisting your wrist or the right stick / Q and E work too.\n\n" +
            "The curve sweeps out a solid. Each thin slice is a disk of area pi r squared, and adding the slices up " +
            "(an integral again!) gives the volume. Make a full turn.";

        /// <summary>Beside the graph rather than under it: the solid floats in front of the board's usual readout line.</summary>
        private string Swept =>
            $"Swept {Mathf.RoundToInt((float)(_theta * 180 / Math.PI))} deg\nVolume so far {Draw.F(Calculus.SweptVolume(R, A, B, _theta) * 1000, 1)} L";

        public override void Enter(LessonContext ctx)
        {
            Completed = false;
            _theta = 0; _dragging = false;
            _full = Calculus.VolumeOfRevolution(R, A, B);

            var board = ctx.Board.AddPlot("Profile", new Rect(0.08f, 0.35f, 0.5f, 0.55f), new Rect(0, 0, 0.8f, 0.25f));
            board.Axes("x (m)", "radius r(x) (m)", 0.2, 0.1);
            board.Curve(R, Palette.Curve, 0.012f);
            Draw.Text(ctx.Board.Content, "Volume = sum of disks\n= pi x integral of r(x)^2 dx\n= " + Draw.F(_full * 1000, 1) + " litres",
                new Vector3(ctx.Board.Size.x * 0.22f, ctx.Board.Size.y * 0.2f, -0.01f), 0.034f, Palette.Text, TextAnchor.MiddleLeft);
            _swept = Draw.Text(ctx.Board.Content, Swept, new Vector3(ctx.Board.Size.x * 0.22f, 0, -0.01f), 0.034f, Palette.Highlight, TextAnchor.MiddleLeft);

            _root = new GameObject("Revolution").transform;
            _root.SetParent(ctx.StepRoot, false);
            _root.position = ctx.InFront(1.35f, 1.0f);
            _root.rotation = ctx.Stage.rotation;

            // Axis
            Draw.Shape(PrimitiveType.Cylinder, _root, new Vector3(0, 0, 0), new Vector3(0.012f, 0.5f, 0.012f), ctx.Palette.Lit(Palette.Axis))
                .transform.localRotation = Quaternion.Euler(0, 0, 90);

            var go = new GameObject("Solid", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(_root, false);
            _mesh = new Mesh { name = "RevolutionSolid" };
            _mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = _mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = ctx.Palette.Lit(Palette.Solid);

            _profile = Draw.Line(_root, Palette.Curve, 0.01f);
            _profile.alignment = LineAlignment.View;
            _startEdge = Draw.Line(_root, Palette.Muted, 0.004f);
            _startEdge.alignment = LineAlignment.View;
            Draw.SetPoints(_startEdge, ProfilePoints(0));

            // A grab target around the curve so the pointer ray has something to hit.
            var grab = new GameObject("GrabZone", typeof(BoxCollider));
            grab.transform.SetParent(_root, false);
            grab.GetComponent<BoxCollider>().size = new Vector3(0.9f, 0.5f, 0.5f);
            _handle = Draw.Shape(PrimitiveType.Sphere, _root, Vector3.zero, Vector3.one * 0.05f, ctx.Palette.Unlit(Palette.Highlight)).transform;
            Rebuild();
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            double before = _theta;

            // Drag up/down on the vertical plane through the axis, like rolling a log under your hand.
            var plane = new Plane(-_root.forward, _root.position);
            if (input.TriggerHeld && !input.TriggerConsumed && input.RaycastPlane(plane, out var hit))
            {
                float y = _root.InverseTransformPoint(hit).y;
                if (!_dragging) { _dragging = true; _lastY = y; }
                _theta += (_lastY - y) / 0.2f;   // 0.2 m of drag = 1 radian
                _lastY = y;
            }
            else _dragging = false;

            // Wrist roll counts while the trigger is held; Q / E on a keyboard always count.
            if (input.TriggerHeld && !input.TriggerConsumed) _theta += (input.RollDelta - input.KeyRollDelta) * Mathf.Deg2Rad;
            _theta += input.KeyRollDelta * Mathf.Deg2Rad;
            _theta += input.Stick.x * 2.0 * dt;
            _theta = Calculus.Clamp(_theta, 0, 2 * Math.PI);

            if (Math.Abs(_theta - before) > 1e-6) { Rebuild(); _swept.text = Swept; }
            if (_theta >= 2 * Math.PI - 0.02) Completed = true;
        }

        private List<Vector3> ProfilePoints(double phi)
        {
            var pts = new List<Vector3>(XSamples + 1);
            for (int i = 0; i <= XSamples; i++)
            {
                double u = A + (B - A) * i / XSamples;
                pts.Add(Point(u, phi));
            }
            return pts;
        }

        private static Vector3 Point(double u, double phi)
        {
            double r = R(u);
            return new Vector3((float)(u - (A + B) / 2), (float)(r * Math.Cos(phi)), (float)(-r * Math.Sin(phi)));
        }

        private void Rebuild()
        {
            Draw.SetPoints(_profile, ProfilePoints(_theta));
            double umax = (A + B) / 2;
            _handle.localPosition = Point(umax, _theta) * 1.0f;

            int rings = Math.Max(1, (int)Math.Ceiling(_theta / (2 * Math.PI) * FullTurnSegments));
            if (_theta < 1e-4) { _mesh.Clear(); return; }
            int cols = XSamples + 1, rows = rings + 1, n = cols * rows;
            var v = new Vector3[n * 2];
            var tris = new int[XSamples * rings * 12];
            for (int j = 0; j < rows; j++)
            {
                double phi = _theta * j / rings;
                for (int i = 0; i < cols; i++)
                {
                    var p = Point(A + (B - A) * i / XSamples, phi);
                    v[j * cols + i] = p;
                    v[n + j * cols + i] = p;     // back-face copy
                }
            }
            int t = 0;
            for (int j = 0; j < rings; j++)
            for (int i = 0; i < XSamples; i++)
            {
                int a = j * cols + i, b = a + 1, c = a + cols, d = c + 1;
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
                tris[t++] = n + a; tris[t++] = n + b; tris[t++] = n + c;
                tris[t++] = n + b; tris[t++] = n + d; tris[t++] = n + c;
            }
            _mesh.Clear();
            _mesh.vertices = v;
            _mesh.triangles = tris;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        public override void Exit(LessonContext ctx)
        {
            if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
        }
    }
}
