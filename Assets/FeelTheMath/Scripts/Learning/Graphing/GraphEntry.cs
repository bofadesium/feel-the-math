using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning.Graphing
{
    /// <summary>What a typed graph line draws in 3D.</summary>
    public enum GraphKind
    {
        /// <summary>z = f(x, y): a sheet over the floor plane.</summary>
        Surface,
        /// <summary>y = f(x): a curve lying on the floor plane z = 0.</summary>
        PlaneCurve,
        /// <summary>(f(t), g(t), h(t)): a curve through space as t runs.</summary>
        SpaceCurve,
        /// <summary>(a, b, c): a single point.</summary>
        Point,
    }

    /// <summary>
    /// One line typed into the 3D graphing calculator, such as "z = x^2 - y^2", "y = sin x", "(cos t, sin t, t/4)" or
    /// "(1, 2, 3)". Any letter other than x, y, z and t (and the constant e) becomes a slider parameter that starts at 1.
    /// Pure C#, so it can be tested without Unity.
    /// </summary>
    public sealed class GraphEntry
    {
        public const int MaxParameters = 4;
        public const double ParameterMin = -10, ParameterMax = 10, ParameterDefault = 1;
        /// <summary>Space curves are drawn for t from <see cref="TMin"/> to <see cref="TMax"/>.</summary>
        public const double TMin = -2 * Math.PI, TMax = 2 * Math.PI;

        private static readonly HashSet<string> Coordinates = new HashSet<string> { "x", "y", "z", "t" };

        public GraphKind Kind { get; }
        public string Source { get; }
        /// <summary>A tidy rendering such as "z = x^2 - y^2".</summary>
        public string Pretty { get; }
        /// <summary>Slider names, sorted, such as "a" and "k".</summary>
        public IReadOnlyList<string> Parameters { get; }

        private readonly MathExpression _f;            // surface or plane curve
        private readonly MathExpression[] _parts;      // point or space curve: x, y, z
        private readonly Dictionary<string, double> _vars = new Dictionary<string, double>();

        private GraphEntry(GraphKind kind, string source, string pretty, MathExpression f, MathExpression[] parts, IEnumerable<string> parameters)
        {
            Kind = kind; Source = source; Pretty = pretty; _f = f; _parts = parts;
            Parameters = parameters.OrderBy(p => p, StringComparer.Ordinal).ToList();
            foreach (var p in Parameters) _vars[p] = ParameterDefault;
        }

        /// <summary>Plain words for what this line draws, for the "reads as" line.</summary>
        public string KindName
        {
            get
            {
                switch (Kind)
                {
                    case GraphKind.Surface: return "surface";
                    case GraphKind.PlaneCurve: return "curve on the floor";
                    case GraphKind.SpaceCurve: return "curve in space";
                    default: return "point";
                }
            }
        }

        // ------------------------------------------------------------------ parameters

        public double GetParameter(string name) => _vars.TryGetValue(name, out var v) ? v : double.NaN;

        /// <summary>Sets a slider, clamped to its range. Unknown names are ignored.</summary>
        public void SetParameter(string name, double value)
        {
            if (!_vars.ContainsKey(name)) return;
            _vars[name] = Math.Max(ParameterMin, Math.Min(ParameterMax, value));
        }

        /// <summary>Keeps slider values from an earlier version of the same line, so editing it doesn't reset them.</summary>
        public void CopyParametersFrom(GraphEntry other)
        {
            if (other == null) return;
            foreach (var p in Parameters)
                if (other._vars.TryGetValue(p, out var v)) _vars[p] = v;
        }

        // ------------------------------------------------------------------ evaluation

        /// <summary>z = f(x, y) for a surface; NaN where it has no real value.</summary>
        public double Height(double x, double y)
        {
            if (Kind != GraphKind.Surface) return double.NaN;
            _vars["x"] = x; _vars["y"] = y;
            return Clean(_f.Evaluate(_vars));
        }

        /// <summary>y = f(x) for a plane curve.</summary>
        public double CurveY(double x)
        {
            if (Kind != GraphKind.PlaneCurve) return double.NaN;
            _vars["x"] = x;
            return Clean(_f.Evaluate(_vars));
        }

        /// <summary>The point at t on a space curve (t is ignored for a point).</summary>
        public (double x, double y, double z) At(double t)
        {
            if (Kind != GraphKind.SpaceCurve && Kind != GraphKind.Point) return (double.NaN, double.NaN, double.NaN);
            _vars["t"] = t;
            return (Clean(_parts[0].Evaluate(_vars)), Clean(_parts[1].Evaluate(_vars)), _parts.Length > 2 ? Clean(_parts[2].Evaluate(_vars)) : 0);
        }

        /// <summary>Slopes of a surface along x and along y at a point (central differences).</summary>
        public (double alongX, double alongY) Slopes(double x, double y)
        {
            const double h = 1e-4;
            double dx = (Height(x + h, y) - Height(x - h, y)) / (2 * h);
            double dy = (Height(x, y + h) - Height(x, y - h)) / (2 * h);
            return (dx, dy);
        }

        /// <summary>
        /// Heights on an (n + 1) x (n + 1) grid over [-range, range]^2, indexed [i, j] for x_i and y_j.
        /// Values outside [-range, range] in z, or with no real value, are NaN so the mesh leaves a gap there.
        /// </summary>
        public double[,] SampleSurface(double range, int n)
        {
            var h = new double[n + 1, n + 1];
            for (int i = 0; i <= n; i++)
            for (int j = 0; j <= n; j++)
            {
                double z = Height(-range + 2 * range * i / n, -range + 2 * range * j / n);
                h[i, j] = Math.Abs(z) <= range * 1.0000001 ? z : double.NaN;
            }
            return h;
        }

        /// <summary>
        /// A plane or space curve as unbroken runs of points inside the cube [-range, range]^3. The curve is cut where
        /// it leaves the cube or has no value, so a line never jumps across the view.
        /// </summary>
        public List<List<(double x, double y, double z)>> SampleCurve(double range, int samples)
        {
            var runs = new List<List<(double, double, double)>>();
            List<(double, double, double)> run = null;
            for (int i = 0; i <= samples; i++)
            {
                (double x, double y, double z) p;
                if (Kind == GraphKind.PlaneCurve)
                {
                    double x = -range + 2 * range * i / samples;
                    p = (x, CurveY(x), 0);
                }
                else if (Kind == GraphKind.SpaceCurve) p = At(TMin + (TMax - TMin) * i / samples);
                else break;

                bool inside = Inside(p.x, range) && Inside(p.y, range) && Inside(p.z, range);
                if (!inside) { run = null; continue; }
                if (run == null) { run = new List<(double, double, double)>(); runs.Add(run); }
                run.Add(p);
            }
            runs.RemoveAll(r => r.Count < 2);
            return runs;
        }

        private static bool Inside(double v, double range) => !double.IsNaN(v) && Math.Abs(v) <= range * 1.0000001;
        private static double Clean(double v) => double.IsInfinity(v) ? double.NaN : v;

        // ------------------------------------------------------------------ parsing

        public static GraphEntry Parse(string text)
        {
            if (!TryParse(text, out var e, out var error)) throw new FormatException(error);
            return e;
        }

        /// <summary>Reads a typed line. On failure, <paramref name="error"/> says what to type instead.</summary>
        public static bool TryParse(string text, out GraphEntry entry, out string error)
        {
            entry = null;
            error = null;
            var s = (text ?? "").Trim();
            if (s.Length == 0) { error = "Type something to graph, like z = x^2 - y^2."; return false; }

            var sides = s.Split('=');
            if (sides.Length > 2) { error = "Use one = sign, like z = x^2 + y^2."; return false; }

            string lhs = sides.Length == 2 ? sides[0].Trim() : null;
            string rhs = (sides.Length == 2 ? sides[1] : sides[0]).Trim();
            if (lhs != null && lhs.Length == 0) { error = "Put something before the = sign, like z = x^2."; return false; }
            if (rhs.Length == 0) { error = "Put something after the = sign."; return false; }

            // "x^2 + y^2 = z" means z = x^2 + y^2.
            if (lhs != null && IsName(rhs, "z", "y") && !IsName(lhs, "z", "y")) { var tmp = lhs; lhs = rhs; rhs = tmp; }

            var parts = SplitTopLevel(StripOuterBrackets(rhs));
            if (parts == null) { error = "A bracket is not closed."; return false; }

            if (parts.Count > 1)
            {
                if (lhs != null) { error = "Write a point or curve on its own, like (cos t, sin t, t/4)."; return false; }
                return TryTuple(s, parts, out entry, out error);
            }

            if (lhs == null || IsName(lhs, "z")) return TryFunction(s, rhs, GraphKind.Surface, out entry, out error);
            if (IsName(lhs, "y")) return TryFunction(s, rhs, GraphKind.PlaneCurve, out entry, out error);
            if (IsName(lhs, "x"))
            {
                error = "Write curves on the floor as y = f(x), and surfaces as z = f(x, y).";
                return false;
            }
            error = "Equations like x^2 + y^2 + z^2 = 9 aren't supported yet. Solve for z: z = sqrt(9 - x^2 - y^2).";
            return false;
        }

        private static bool TryFunction(string source, string rhs, GraphKind kind, out GraphEntry entry, out string error)
        {
            entry = null;
            if (!MathExpression.TryParse(rhs, out var f, out error)) return false;
            var vars = f.Variables;
            if (kind == GraphKind.Surface)
            {
                if (vars.Contains("z")) { error = "z = ... can't use z on the right. Use x and y."; return false; }
                if (vars.Contains("t")) { error = "t is for curves like (cos t, sin t, t). A surface uses x and y."; return false; }
            }
            else
            {
                if (vars.Contains("y")) { error = "y = ... can't use y on the right. For a surface, write z = ... instead."; return false; }
                if (vars.Contains("z") || vars.Contains("t")) { error = "A curve y = f(x) uses only x."; return false; }
            }
            var parameters = vars.Where(v => !Coordinates.Contains(v)).ToList();
            if (parameters.Count > MaxParameters) { error = $"Use at most {MaxParameters} slider letters."; return false; }

            string lhs = kind == GraphKind.Surface ? "z" : "y";
            var e = new GraphEntry(kind, source, lhs + " = " + f, f, null, parameters);
            if (!e.HasValues()) { error = "This has no real values between -10 and 10."; return false; }
            entry = e;
            error = null;
            return true;
        }

        private static bool TryTuple(string source, List<string> parts, out GraphEntry entry, out string error)
        {
            entry = null;
            if (parts.Count > 3) { error = "A point has 3 numbers, like (1, 2, 3)."; return false; }
            var exprs = new MathExpression[parts.Count];
            var vars = new HashSet<string>();
            for (int i = 0; i < parts.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(parts[i])) { error = "One of the coordinates is empty."; return false; }
                if (!MathExpression.TryParse(parts[i], out exprs[i], out error)) return false;
                vars.UnionWith(exprs[i].Variables);
            }
            if (vars.Contains("x") || vars.Contains("y") || vars.Contains("z"))
            {
                error = "Use t in a curve, like (cos t, sin t, t/4).";
                return false;
            }
            var kind = vars.Contains("t") ? GraphKind.SpaceCurve : GraphKind.Point;
            var parameters = vars.Where(v => !Coordinates.Contains(v)).ToList();
            if (parameters.Count > MaxParameters) { error = $"Use at most {MaxParameters} slider letters."; return false; }
            var e = new GraphEntry(kind, source, "(" + string.Join(", ", exprs.Select(x => x.ToString())) + (parts.Count == 2 ? ", 0" : "") + ")", null, exprs, parameters);
            if (!e.HasValues()) { error = kind == GraphKind.Point ? "That point has no real value." : "This curve has no real values."; return false; }
            entry = e;
            error = null;
            return true;
        }

        /// <summary>True if the line has a real value somewhere in a broad sample.</summary>
        private bool HasValues()
        {
            for (int i = 0; i <= 12; i++)
            for (int j = 0; j <= 12; j++)
            {
                double a = -10 + 20.0 * i / 12, b = -10 + 20.0 * j / 12;
                switch (Kind)
                {
                    case GraphKind.Surface: if (!double.IsNaN(Height(a, b))) return true; break;
                    case GraphKind.PlaneCurve: if (!double.IsNaN(CurveY(a))) return true; break;
                    default:
                        var p = At(TMin + (TMax - TMin) * (i * 13 + j) / 168.0);
                        if (!double.IsNaN(p.x) && !double.IsNaN(p.y) && !double.IsNaN(p.z)) return true;
                        break;
                }
            }
            return false;
        }

        private static bool IsName(string s, params string[] names)
        {
            var t = s.Replace(" ", "");
            foreach (var n in names) if (t == n) return true;
            return false;
        }

        /// <summary>"(a, b)" becomes "a, b" when the outer brackets enclose everything.</summary>
        private static string StripOuterBrackets(string s)
        {
            s = s.Trim();
            if (s.Length < 2 || s[0] != '(' || s[s.Length - 1] != ')') return s;
            int depth = 0;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '(') depth++;
                else if (s[i] == ')') depth--;
                if (depth == 0 && i < s.Length - 1) return s;   // "(x+1)(x-1)": the first bracket closes early
            }
            return s.Substring(1, s.Length - 2);
        }

        /// <summary>Splits at commas outside brackets; null if the brackets don't balance.</summary>
        private static List<string> SplitTopLevel(string s)
        {
            var parts = new List<string>();
            int depth = 0, start = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '(' || c == '[' || c == '{') depth++;
                else if (c == ')' || c == ']' || c == '}') { depth--; if (depth < 0) return null; }
                else if (c == ',' && depth == 0) { parts.Add(s.Substring(start, i - start)); start = i + 1; }
            }
            if (depth != 0) return null;
            parts.Add(s.Substring(start));
            return parts;
        }
    }
}
