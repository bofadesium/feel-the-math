using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace FeelTheMath.Learning
{
    /// <summary>
    /// A parsed math expression such as "3x^2 - sin(2x)/x" that can be evaluated for any variable values.
    /// The syntax is what people type on a calculator: implicit multiplication ("2x", "3(x+1)", "x sin x"),
    /// "^" for powers, functions with or without brackets ("sin x", "sqrt(x)", "sin^2 x"), and the constants pi and e.
    /// Every single letter other than e is a variable; "C" (or "c") is the constant of integration.
    /// </summary>
    public sealed class MathExpression
    {
        private readonly Node _root;
        public string Source { get; }
        public IReadOnlyCollection<string> Variables { get; }

        private MathExpression(Node root, string source)
        {
            _root = root;
            Source = source;
            var vars = new HashSet<string>();
            root.Collect(vars);
            Variables = vars;
        }

        /// <summary>Parses text into an expression. Throws <see cref="FormatException"/> with a readable message.</summary>
        public static MathExpression Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new FormatException("The answer is empty.");
            var tokens = Tokenize(text);
            var p = new Parser(tokens);
            var root = p.ParseExpression();
            if (!p.AtEnd) throw new FormatException($"I couldn't read the part starting at \"{p.Peek.Text}\".");
            return new MathExpression(root, text);
        }

        public static bool TryParse(string text, out MathExpression expression, out string error)
        {
            try { expression = Parse(text); error = null; return true; }
            catch (FormatException e) { expression = null; error = e.Message; return false; }
        }

        public double Evaluate(IReadOnlyDictionary<string, double> variables = null) => _root.Eval(variables ?? Empty);

        public double Evaluate(double x) => _root.Eval(new Dictionary<string, double> { ["x"] = x });

        /// <summary>A tidy, unambiguous rendering, for "reads as" feedback.</summary>
        public override string ToString() => _root.Print();

        private static readonly Dictionary<string, double> Empty = new Dictionary<string, double>();

        // ------------------------------------------------------------------ tokens

        private enum Kind { Number, Variable, Constant, Function, Op, LParen, RParen, End }

        private readonly struct Token
        {
            public readonly Kind Kind;
            public readonly string Text;
            public readonly double Value;
            public Token(Kind kind, string text, double value = 0, bool spaced = false) { Kind = kind; Text = text; Value = value; Spaced = spaced; }
            public bool Is(Kind k, string text) => Kind == k && Text == text;
            /// <summary>There was a space in front of it.</summary>
            public readonly bool Spaced;
        }

        /// <summary>Function names, longest first so "arcsin" wins over "sin".</summary>
        private static readonly string[] FunctionNames =
        {
            "arcsin", "arccos", "arctan", "asin", "acos", "atan", "sqrt", "cbrt", "sin", "cos", "tan", "sec", "csc", "cot", "exp", "abs", "ln", "log",
        };

        private static List<Token> Tokenize(string text)
        {
            var s = Normalize(text);
            var list = new List<Token>();
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                if (char.IsDigit(c) || (c == '.' && i + 1 < s.Length && char.IsDigit(s[i + 1])))
                {
                    int start = i;
                    bool dot = false;
                    while (i < s.Length && (char.IsDigit(s[i]) || (s[i] == '.' && !dot)))
                    {
                        if (s[i] == '.') dot = true;
                        i++;
                    }
                    if (dot && i < s.Length && s[i] == '.') throw new FormatException("There is a number with two decimal points.");
                    var numText = s.Substring(start, i - start);
                    list.Add(new Token(Kind.Number, numText, double.Parse(numText, CultureInfo.InvariantCulture)));
                    continue;
                }
                if (char.IsLetter(c))
                {
                    int start = i;
                    while (i < s.Length && char.IsLetter(s[i])) i++;
                    SplitWord(s.Substring(start, i - start), list, start > 0 && char.IsWhiteSpace(s[start - 1]));
                    continue;
                }
                switch (c)
                {
                    case '+': case '-': case '*': case '/': case '^': case '!':
                        list.Add(new Token(Kind.Op, c.ToString())); break;
                    case '(': case '[': case '{':
                        list.Add(new Token(Kind.LParen, "(")); break;
                    case ')': case ']': case '}':
                        list.Add(new Token(Kind.RParen, ")")); break;
                    default:
                        throw new FormatException($"I don't know the symbol \"{c}\".");
                }
                i++;
            }
            return list;
        }

        /// <summary>Unicode and calculator spellings to the plain syntax.</summary>
        private static string Normalize(string text)
        {
            var sb = new StringBuilder(text.Length + 8);
            foreach (char c in text)
            {
                switch (c)
                {
                    case '\u2212': case '\u2013': case '\u2014': sb.Append('-'); break;      // minus signs and dashes
                    case '\u00D7': case '\u00B7': case '\u22C5': case '\u2219': sb.Append('*'); break;
                    case '\u00F7': sb.Append('/'); break;
                    case '\u03C0': sb.Append("pi"); break;
                    case '\u221A': sb.Append("sqrt"); break;
                    case '\u00B2': sb.Append("^2"); break;
                    case '\u00B3': sb.Append("^3"); break;
                    case '\u2009': case '\u00A0': sb.Append(' '); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        /// <summary>Splits a run of letters such as "xsinx" or "pie" into functions, constants and variables.</summary>
        private static void SplitWord(string word, List<Token> list, bool spaced)
        {
            int i = 0;
            while (i < word.Length)
            {
                string rest = word.Substring(i);
                string lower = rest.ToLowerInvariant();
                string fn = null;
                foreach (var name in FunctionNames)
                    if (lower.StartsWith(name, StringComparison.Ordinal)) { fn = name; break; }
                if (fn != null) { list.Add(new Token(Kind.Function, fn)); i += fn.Length; continue; }
                if (lower.StartsWith("pi", StringComparison.Ordinal)) { list.Add(new Token(Kind.Constant, "pi", Math.PI)); i += 2; continue; }
                char c = word[i];
                if (c == 'e') { list.Add(new Token(Kind.Constant, "e", Math.E)); i++; continue; }
                // Single letters are variables; C and c both mean the constant of integration.
                string v = c == 'c' || c == 'C' ? "C" : c.ToString();
                list.Add(new Token(Kind.Variable, v, spaced: spaced && i == 0));
                i++;
            }
        }

        // ------------------------------------------------------------------ parser

        private sealed class Parser
        {
            private readonly List<Token> _t;
            private int _i;
            public Parser(List<Token> tokens) { _t = tokens; }

            public bool AtEnd => _i >= _t.Count;
            public Token Peek => _i < _t.Count ? _t[_i] : new Token(Kind.End, "end");
            private Token PeekAt(int k) => _i + k < _t.Count ? _t[_i + k] : new Token(Kind.End, "end");
            private Token Next() => _t[_i++];

            // expr := term (('+' | '-') term)*
            public Node ParseExpression()
            {
                var left = ParseTerm();
                while (Peek.Is(Kind.Op, "+") || Peek.Is(Kind.Op, "-"))
                {
                    var op = Next().Text[0];
                    left = new Binary(op, left, ParseTerm());
                }
                return left;
            }

            // term := unary (('*' | '/') unary | implicit factor)*
            private Node ParseTerm()
            {
                var left = ParseUnary();
                while (true)
                {
                    if (Peek.Is(Kind.Op, "*") || Peek.Is(Kind.Op, "/"))
                    {
                        var op = Next().Text[0];
                        left = new Binary(op, left, ParseUnary());
                    }
                    else if (StartsPrimary(Peek))
                    {
                        left = new Binary('*', left, ParsePower());
                    }
                    else return left;
                }
            }

            private static bool StartsPrimary(Token t) =>
                t.Kind == Kind.Number || t.Kind == Kind.Variable || t.Kind == Kind.Constant || t.Kind == Kind.Function || t.Kind == Kind.LParen;

            // unary := ('-' | '+') unary | power
            private Node ParseUnary()
            {
                if (Peek.Is(Kind.Op, "-")) { Next(); return new Negate(ParseUnary()); }
                if (Peek.Is(Kind.Op, "+")) { Next(); return ParseUnary(); }
                return ParsePower();
            }

            // power := primary ('^' exponent)?      (right-associative)
            private Node ParsePower()
            {
                bool bracket = Peek.Kind == Kind.LParen || Peek.Kind == Kind.Function;
                var b = ParsePrimary();
                if (Peek.Is(Kind.Op, "^")) { Next(); return new Binary('^', b, ParseExponent(b, bracket)); }
                return b;
            }

            // exponent := ('-' | '+') exponent | primary [variable] ('^' exponent)?
            // "e^2x" reads as e^(2x) and "e^-x" as e^(-x), the way people mean them when typing on one line.
            // But "x^2y" is x^2 times y: after a power of one variable, another variable starts a new factor. So does any
            // variable after a space, "e^2 x", or after the power of a bracket with a variable in it, "(x^2+1)^2x".
            private Node ParseExponent(Node of = null, bool bracket = false)
            {
                if (Peek.Is(Kind.Op, "-")) { Next(); return new Negate(ParseExponent(of, bracket)); }
                if (Peek.Is(Kind.Op, "+")) { Next(); return ParseExponent(of, bracket); }
                var first = Peek;
                var e = ParsePrimary();
                if (first.Kind == Kind.Number && Peek.Kind == Kind.Variable && !Peek.Spaced && !StartsNewFactor(of, bracket, Peek.Text))
                    e = new Binary('*', e, ParsePrimary());
                if (Peek.Is(Kind.Op, "^")) { Next(); e = new Binary('^', e, ParseExponent()); }
                return e;
            }

            private static bool StartsNewFactor(Node of, bool bracket, string variable)
            {
                var own = new HashSet<string>();
                of?.Collect(own);
                return own.Count > 0 && (bracket || !own.Contains(variable));
            }

            // "3!" as in the terms of a Taylor series.
            private Node ParsePrimary()
            {
                var e = ParseAtom();
                while (Peek.Is(Kind.Op, "!")) { Next(); e = new Factorial(e); }
                return e;
            }

            private Node ParseAtom()
            {
                var t = Peek;
                switch (t.Kind)
                {
                    case Kind.Number: Next(); return new Number(t.Value, t.Text);
                    case Kind.Constant: Next(); return new Number(t.Value, t.Text);
                    case Kind.Variable: Next(); return new Variable(t.Text);
                    case Kind.LParen:
                    {
                        Next();
                        if (Peek.Kind == Kind.RParen) throw new FormatException("There are empty brackets.");
                        var inner = ParseExpression();
                        if (Peek.Kind != Kind.RParen) throw new FormatException("A bracket is not closed.");
                        Next();
                        return inner;
                    }
                    case Kind.Function: return ParseFunction();
                    case Kind.RParen: throw new FormatException("There is a closing bracket without an opening one.");
                    case Kind.End: throw new FormatException("The answer stops too early.");
                    default: throw new FormatException($"I didn't expect \"{t.Text}\" there.");
                }
            }

            // func ['^' exponent] ( '(' expr ')' | chain of factors up to the next function or operator )
            private Node ParseFunction()
            {
                var name = Next().Text;
                Node power = null;
                if (Peek.Is(Kind.Op, "^"))
                {
                    // "sin^2 x": the power is a single (signed) number or bracket; the x after it is the argument.
                    Next();
                    bool negative = false;
                    while (Peek.Is(Kind.Op, "-") || Peek.Is(Kind.Op, "+")) { if (Next().Text == "-") negative = !negative; }
                    power = ParsePrimary();
                    if (negative) power = new Negate(power);
                }
                Node arg;
                if (Peek.Kind == Kind.LParen)
                {
                    arg = ParsePrimary();
                    // "sin(x)^2" is handled by ParsePower around this primary.
                }
                else
                {
                    if (!StartsPrimary(Peek)) throw new FormatException($"\"{name}\" needs something to work on, like {name}(x).");
                    arg = Peek.Kind == Kind.Function ? ParseFunction() : ParsePower();
                    // "sin 2x" means sin(2x); stop at the next function so "sin x cos x" is sin(x)·cos(x).
                    while (StartsPrimary(Peek) && Peek.Kind != Kind.Function && Peek.Kind != Kind.LParen)
                        arg = new Binary('*', arg, ParsePower());
                }
                // "sin^-1" is the inverse function, not one over the sine.
                if (power != null && power.IsMinusOne && (name == "sin" || name == "cos" || name == "tan")) return new Function("arc" + name, arg);
                Node f = new Function(name, arg);
                return power != null ? new Binary('^', f, power) : f;
            }
        }

        // ------------------------------------------------------------------ nodes

        private abstract class Node
        {
            public abstract double Eval(IReadOnlyDictionary<string, double> v);
            public abstract void Collect(HashSet<string> vars);
            public abstract string Print();
            public virtual bool IsMinusOne => false;
            /// <summary>Binding strength for printing: higher binds tighter.</summary>
            public virtual int Precedence => 10;
            protected string Wrap(Node child, int minPrecedence) => child.Precedence < minPrecedence ? "(" + child.Print() + ")" : child.Print();
        }

        private sealed class Number : Node
        {
            private readonly double _v; private readonly string _text;
            public Number(double v, string text) { _v = v; _text = text; }
            public override double Eval(IReadOnlyDictionary<string, double> v) => _v;
            public override void Collect(HashSet<string> vars) { }
            public override string Print() => _text;
        }

        private sealed class Variable : Node
        {
            private readonly string _name;
            public Variable(string name) { _name = name; }
            public override double Eval(IReadOnlyDictionary<string, double> v) => v.TryGetValue(_name, out var x) ? x : double.NaN;
            public override void Collect(HashSet<string> vars) => vars.Add(_name);
            public override string Print() => _name;
        }

        private sealed class Negate : Node
        {
            private readonly Node _a;
            public Negate(Node a) { _a = a; }
            public override double Eval(IReadOnlyDictionary<string, double> v) => -_a.Eval(v);
            public override void Collect(HashSet<string> vars) => _a.Collect(vars);
            public override int Precedence => 3;
            public override string Print() => "-" + Wrap(_a, 4);
            public override bool IsMinusOne => _a is Number && _a.Eval(Empty) == 1;
        }

        private sealed class Factorial : Node
        {
            private readonly Node _a;
            public Factorial(Node a) { _a = a; }
            public override double Eval(IReadOnlyDictionary<string, double> v)
            {
                double n = _a.Eval(v);
                if (!(n >= 0 && n <= 170) || n != Math.Floor(n)) return double.NaN;
                double product = 1;
                for (int k = 2; k <= n; k++) product *= k;
                return product;
            }
            public override void Collect(HashSet<string> vars) => _a.Collect(vars);
            public override int Precedence => 9;
            public override string Print() => Wrap(_a, 9) + "!";
        }

        private sealed class Binary : Node
        {
            private readonly char _op; private readonly Node _a, _b;
            public Binary(char op, Node a, Node b) { _op = op; _a = a; _b = b; }

            public override double Eval(IReadOnlyDictionary<string, double> v)
            {
                double a = _a.Eval(v), b = _b.Eval(v);
                switch (_op)
                {
                    case '+': return a + b;
                    case '-': return a - b;
                    case '*': return a * b;
                    case '/': return a / b;
                    default: return Power(a, b);
                }
            }

            /// <summary>Real powers, including odd roots of negatives such as (-8)^(1/3) = -2.</summary>
            private static double Power(double a, double b)
            {
                if (a >= 0 || Math.Abs(b - Math.Round(b)) < 1e-12) return Math.Pow(a, b);
                // b = p/q with q odd: a real root exists.
                for (int q = 3; q <= 15; q += 2)
                {
                    double p = b * q;
                    if (Math.Abs(p - Math.Round(p)) < 1e-9)
                    {
                        double r = -Math.Pow(-a, 1.0 / q);
                        return Math.Pow(r, Math.Round(p));
                    }
                }
                return double.NaN;
            }

            public override void Collect(HashSet<string> vars) { _a.Collect(vars); _b.Collect(vars); }

            public override int Precedence => _op == '+' || _op == '-' ? 1 : _op == '^' ? 5 : 2;

            public override string Print()
            {
                switch (_op)
                {
                    case '+': return Wrap(_a, 1) + " + " + Wrap(_b, 1);
                    case '-': return Wrap(_a, 1) + " - " + Wrap(_b, 2);
                    case '*': return Wrap(_a, 2) + "*" + Wrap(_b, 3);
                    case '/': return Wrap(_a, 2) + "/" + Wrap(_b, 3);
                    default: return Wrap(_a, 6) + "^" + Wrap(_b, 6);
                }
            }
        }

        private sealed class Function : Node
        {
            private readonly string _name; private readonly Node _arg;
            public Function(string name, Node arg) { _name = name; _arg = arg; }

            public override double Eval(IReadOnlyDictionary<string, double> v)
            {
                double x = _arg.Eval(v);
                switch (_name)
                {
                    case "sin": return Math.Sin(x);
                    case "cos": return Math.Cos(x);
                    case "tan": return Math.Tan(x);
                    case "sec": return 1 / Math.Cos(x);
                    case "csc": return 1 / Math.Sin(x);
                    case "cot": return Math.Cos(x) / Math.Sin(x);
                    case "arcsin": case "asin": return Math.Asin(x);
                    case "arccos": case "acos": return Math.Acos(x);
                    case "arctan": case "atan": return Math.Atan(x);
                    case "sqrt": return x < 0 ? double.NaN : Math.Sqrt(x);
                    case "cbrt": return x < 0 ? -Math.Pow(-x, 1.0 / 3) : Math.Pow(x, 1.0 / 3);
                    case "exp": return Math.Exp(x);
                    case "abs": return Math.Abs(x);
                    case "ln": return x <= 0 ? double.NaN : Math.Log(x);
                    case "log": return x <= 0 ? double.NaN : Math.Log10(x);
                    default: return double.NaN;
                }
            }

            public override void Collect(HashSet<string> vars) => _arg.Collect(vars);
            public override string Print() => _name + "(" + _arg.Print() + ")";
        }
    }
}
