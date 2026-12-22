using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>Small factory helpers for text, lines and shapes, all parented and collider-free unless asked.</summary>
    public static class Draw
    {
        public static Palette Palette;

        /// <summary>World-space text. <paramref name="height"/> is the capital-letter height in metres.</summary>
        public static TextMesh Text(Transform parent, string text, Vector3 localPos, float height, Color color,
                                    TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Palette.Font;
            tm.fontSize = FontPixels(height);
            tm.characterSize = height * 14f / tm.fontSize;
            tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.UpperLeft || anchor == TextAnchor.LowerLeft
                ? TextAlignment.Left : (anchor == TextAnchor.MiddleRight || anchor == TextAnchor.UpperRight || anchor == TextAnchor.LowerRight
                    ? TextAlignment.Right : TextAlignment.Center);
            tm.color = color;
            tm.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = Palette.TextMaterial;
            return tm;
        }

        /// <summary>
        /// Letter size in the font texture, close to its size on screen from the nearest reading distance (about 1.3 m).
        /// A much larger one skips pixels when it is drawn small, which breaks up thin strokes.
        /// </summary>
        private static int FontPixels(float height) => Mathf.Clamp(Mathf.CeilToInt(height * 1400f / 8f) * 8, 24, 128);

        /// <summary>A line in the parent's local space.</summary>
        public static LineRenderer Line(Transform parent, Color color, float width, params Vector3[] localPoints)
        {
            var go = new GameObject("Line");
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.alignment = LineAlignment.TransformZ;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.sharedMaterial = Palette.Unlit(color);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.positionCount = localPoints.Length;
            lr.SetPositions(localPoints);
            return lr;
        }

        public static void SetPoints(LineRenderer lr, IList<Vector3> pts)
        {
            lr.positionCount = pts.Count;
            for (int i = 0; i < pts.Count; i++) lr.SetPosition(i, pts[i]);
        }

        /// <summary>A primitive with its collider removed (unless <paramref name="keepCollider"/>).</summary>
        public static GameObject Shape(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale,
                                       Material material, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!keepCollider) UnityEngine.Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Greedy word wrap for TextMesh, which has none of its own.</summary>
        public static string Wrap(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var sb = new StringBuilder();
            foreach (var paragraph in text.Split('\n'))
            {
                int col = 0;
                foreach (var word in paragraph.Split(' '))
                {
                    if (word.Length == 0) continue;
                    if (col > 0 && col + 1 + word.Length > maxChars) { sb.Append('\n'); col = 0; }
                    else if (col > 0) { sb.Append(' '); col++; }
                    sb.Append(word);
                    col += word.Length;
                }
                sb.Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }

        public static string F(double v, int decimals = 2) => v.ToString("F" + decimals, System.Globalization.CultureInfo.InvariantCulture);

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }
    }

    /// <summary>
    /// A 2D graph drawn on a rectangle of the board: maps math coordinates (x, y) to local positions, draws axes,
    /// grid and curves, and turns the pointer ray into a math coordinate.
    /// </summary>
    public sealed class Plot2D
    {
        public readonly Transform Root;
        public readonly Rect Domain;      // math units: x = xMin, width = xMax - xMin ...
        public readonly Vector2 Size;     // metres

        private const float Lift = -0.004f; // toward the viewer (board faces -Z)

        public Plot2D(Transform parent, string name, Vector3 localCenter, Vector2 sizeMeters, Rect domain)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            Root = go.transform;
            Size = sizeMeters;
            Domain = domain;
        }

        public Vector3 Local(double x, double y, float layer = 1f)
        {
            float u = (float)((x - Domain.xMin) / Domain.width) - 0.5f;
            float v = (float)((y - Domain.yMin) / Domain.height) - 0.5f;
            return new Vector3(u * Size.x, v * Size.y, Lift * layer);
        }

        public Vector3 World(double x, double y, float layer = 1f) => Root.TransformPoint(Local(x, y, layer));

        public Vector2 ToMath(Vector3 world)
        {
            var l = Root.InverseTransformPoint(world);
            return new Vector2(Domain.xMin + (l.x / Size.x + 0.5f) * Domain.width,
                               Domain.yMin + (l.y / Size.y + 0.5f) * Domain.height);
        }

        /// <summary>Math coordinate under the pointer, if the ray hits the plot's plane.</summary>
        public bool TryPointer(PlayerInput input, out Vector2 math, float margin = 0.15f)
        {
            math = default;
            var plane = new Plane(-Root.forward, Root.position);
            if (!input.RaycastPlane(plane, out var hit)) return false;
            var l = Root.InverseTransformPoint(hit);
            if (Mathf.Abs(l.x) > Size.x * (0.5f + margin) || Mathf.Abs(l.y) > Size.y * (0.5f + margin)) return false;
            math = ToMath(hit);
            return true;
        }

        public void Axes(string xLabel, string yLabel, double gridX = 1, double gridY = 1, bool numbers = true)
        {
            const float lw = 0.004f, gw = 0.003f;   // thinner grid lines break into dashes at reading distance
            for (double gx = Math.Ceiling(Domain.xMin / gridX) * gridX; gx <= Domain.xMax + 1e-9; gx += gridX)
            {
                Draw.Line(Root, Palette.Grid, gw, Local(gx, Domain.yMin, 0.5f), Local(gx, Domain.yMax, 0.5f));
                if (numbers && Math.Abs(gx) > 1e-9)
                    Draw.Text(Root, Draw.F(gx, gridX < 1 ? 1 : 0), Local(gx, Math.Max(Domain.yMin, Math.Min(0, Domain.yMax))) + new Vector3(0, -0.035f, 0), 0.026f, Palette.Muted);
            }
            for (double gy = Math.Ceiling(Domain.yMin / gridY) * gridY; gy <= Domain.yMax + 1e-9; gy += gridY)
            {
                Draw.Line(Root, Palette.Grid, gw, Local(Domain.xMin, gy, 0.5f), Local(Domain.xMax, gy, 0.5f));
                if (numbers && Math.Abs(gy) > 1e-9)
                    Draw.Text(Root, Draw.F(gy, gridY < 1 ? 1 : 0), Local(Math.Max(Domain.xMin, Math.Min(0, Domain.xMax)), gy) + new Vector3(-0.03f, 0, 0), 0.026f, Palette.Muted, TextAnchor.MiddleRight);
            }
            double ax = Math.Max(Domain.yMin, Math.Min(0, Domain.yMax));
            double ay = Math.Max(Domain.xMin, Math.Min(0, Domain.xMax));
            Draw.Line(Root, Palette.Axis, lw, Local(Domain.xMin, ax), Local(Domain.xMax, ax));
            Draw.Line(Root, Palette.Axis, lw, Local(ay, Domain.yMin), Local(ay, Domain.yMax));
            Draw.Text(Root, xLabel, Local(Domain.xMax, ax) + new Vector3(0.02f, 0, 0), 0.03f, Palette.Axis, TextAnchor.MiddleLeft);
            Draw.Text(Root, yLabel, Local(ay, Domain.yMax) + new Vector3(0, 0.04f, 0), 0.03f, Palette.Axis);
        }

        /// <summary>Draws y = f(x) across the domain (clipped to the y range).</summary>
        public LineRenderer Curve(Func<double, double> f, Color color, float width = 0.008f, int samples = 160, double? from = null, double? to = null)
        {
            var lr = Draw.Line(Root, color, width);
            SetCurve(lr, f, samples, from ?? Domain.xMin, to ?? Domain.xMax);
            return lr;
        }

        public void SetCurve(LineRenderer lr, Func<double, double> f, int samples, double from, double to)
        {
            var pts = new List<Vector3>(samples + 1);
            for (int i = 0; i <= samples; i++)
            {
                double x = from + (to - from) * i / samples;
                double y = f(x);
                if (double.IsNaN(y)) continue;
                y = Math.Max(Domain.yMin, Math.Min(Domain.yMax, y));
                pts.Add(Local(x, y, 2f));
            }
            Draw.SetPoints(lr, pts);
        }

        /// <summary>A straight segment through (x0, y0) with slope m over x0 ± halfWidth, clipped to the plot.</summary>
        public void SetSlopeLine(LineRenderer lr, double x0, double y0, double m, double halfWidth)
        {
            double xa = Math.Max(Domain.xMin, x0 - halfWidth), xb = Math.Min(Domain.xMax, x0 + halfWidth);
            // clip in y as well
            var pts = new List<Vector3>();
            const int n = 24;
            for (int i = 0; i <= n; i++)
            {
                double x = xa + (xb - xa) * i / n;
                double y = y0 + m * (x - x0);
                if (y < Domain.yMin || y > Domain.yMax) continue;
                pts.Add(Local(x, y, 3f));
            }
            Draw.SetPoints(lr, pts);
        }
    }
}
