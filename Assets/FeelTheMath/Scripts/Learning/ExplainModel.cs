using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace FeelTheMath.Learning
{
    /// <summary>One thing an explanation can contain: a key idea, or a common misunderstanding.</summary>
    public sealed class ExplainPoint
    {
        public string Id { get; internal set; }
        public string Name { get; internal set; }
        /// <summary>What a student in the class asks when this idea is missing, or when this mistake was said.</summary>
        public string Ask { get; internal set; }
        /// <summary>The short explanation for going back to the source.</summary>
        public string Review { get; internal set; }
        /// <summary>The idea or mistake as one ready sentence.</summary>
        public string Card { get; internal set; }
        public bool IsMistake { get; internal set; }
        /// <summary>For a mistake: the idea that puts it right.</summary>
        public string Fix { get; internal set; }
        /// <summary>For a mistake: <see cref="Ask"/> can be answered with yes or no, and "no" is right.</summary>
        public bool AnsweredByNo { get; internal set; }
        internal int Column, NotSo;   // for a mistake, NotSo is "that isn't true"
    }

    /// <summary>One concept to explain, and what a good explanation of it contains.</summary>
    public sealed class ExplainConcept
    {
        public string Id { get; internal set; }
        /// <summary>The section of the course it belongs to, as the student model knows it.</summary>
        public string SkillKey { get; internal set; }
        public string Title { get; internal set; }
        public string Question { get; internal set; }
        public IReadOnlyList<ExplainPoint> Points { get; internal set; }
        public IEnumerable<ExplainPoint> Ideas => Points.Where(p => !p.IsMistake);
        public IEnumerable<ExplainPoint> Mistakes => Points.Where(p => p.IsMistake);
        public ExplainPoint Point(string id) => Points.First(p => p.Id == id);
    }

    /// <summary>How sure the model is that a point was made, and which words of the text it goes by.</summary>
    public readonly struct Heard
    {
        public readonly double Sure;
        /// <summary>First and last word, counted in the text split at spaces.</summary>
        public readonly int From, To;
        /// <summary>It was picked as a ready sentence: no doubt about what was meant.</summary>
        public readonly bool Picked;
        /// <summary>For a mistake: the text says that it is not true.</summary>
        public readonly bool Denied;
        public Heard(double sure, int from, int to, bool picked = false, bool denied = false) { Sure = sure; From = from; To = to; Picked = picked; Denied = denied; }
        public bool Yes => Sure >= 0.5;
    }

    /// <summary>
    /// Listens to an explanation in plain English and says which key ideas and which misunderstandings it contains. A
    /// small neural network, trained by <c>Tools~/ExplainModel/train.py</c> and shipped as JSON in
    /// <c>Resources/ExplainModel</c>, so nothing the learner says has to leave the device. This is the same computation
    /// as <c>explain.py</c>; the tests check them against each other.
    /// </summary>
    public sealed class ExplainModel
    {
        public const string Format = "feelthemath-explain-1";

        public IReadOnlyList<ExplainConcept> Concepts { get; }
        /// <summary>Words that need explaining themselves, each with a plain way to say it.</summary>
        public IReadOnlyDictionary<string, string> Jargon { get; }
        /// <summary>The words people explain calculus with, most used first. The model knows more than these.</summary>
        public IReadOnlyList<string> Words { get; }

        private readonly Dictionary<string, int> _index = new Dictionary<string, int>();
        private readonly Table _word, _group, _ask, _out;
        private readonly (Table w, float[] b, int step)[] _layers;
        private readonly float[] _outBias;
        private readonly double _askedBonus;

        /// <summary>Numbers stored as one byte each, with a scale per row.</summary>
        private sealed class Table
        {
            public readonly int Rows, Cols;
            public readonly float[] Values;

            public Table(object node)
            {
                var d = (Dictionary<string, object>)node;
                Rows = (int)(double)d["rows"]; Cols = (int)(double)d["cols"];
                var scale = MiniJson.Numbers(d["scale"]);
                var bytes = Convert.FromBase64String((string)d["data"]);
                if (scale.Length != Rows || bytes.Length != Rows * Cols) throw new FormatException("Explanation model: a table has the wrong size.");
                Values = new float[bytes.Length];
                for (int i = 0; i < bytes.Length; i++) Values[i] = (float)((sbyte)bytes[i] * scale[i / Cols]);
            }
        }

        public ExplainModel(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            if (!root.TryGetValue("format", out var format) || (string)format != Format)
                throw new FormatException($"Not an explanation model file (expected format {Format}).");
            var concepts = new List<ExplainConcept>();
            int column = 0;
            foreach (Dictionary<string, object> c in (List<object>)root["concepts"])
            {
                var points = new List<ExplainPoint>();
                foreach (Dictionary<string, object> p in (List<object>)c["points"])
                    points.Add(new ExplainPoint
                    {
                        Id = (string)p["id"], Name = (string)p["name"], Ask = (string)p["ask"], Review = (string)p["review"], Card = (string)p["card"],
                        IsMistake = (bool)p["mistake"], Fix = p.TryGetValue("fix", out var fix) ? fix as string : null, AnsweredByNo = p.ContainsKey("no"), Column = column++
                    });
                concepts.Add(new ExplainConcept { Id = (string)c["id"], SkillKey = (string)c["skill"], Title = (string)c["title"], Question = (string)c["question"], Points = points });
            }
            foreach (var p in concepts.SelectMany(c => c.Mistakes)) p.NotSo = column++;   // after all the points
            Concepts = concepts;
            Jargon = ((Dictionary<string, object>)root["jargon"]).ToDictionary(kv => kv.Key, kv => (string)kv.Value);
            Words = ((string)root["words"]).Split(' ');
            var words = Words.Concat(((string)root["moreWords"]).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)).ToArray();
            for (int i = 0; i < words.Length; i++) _index[words[i]] = i;
            _word = new Table(root["wordTable"]);
            _group = new Table(root["groupTable"]);
            _ask = new Table(root["askTable"]);
            _out = new Table(root["out"]);
            _outBias = Floats(root["outBias"]);
            _askedBonus = (double)root["askedBonus"];
            var steps = MiniJson.Numbers(root["steps"]);
            _layers = ((List<object>)root["layers"]).Cast<Dictionary<string, object>>().Select((l, i) => (new Table(l["w"]), Floats(l["b"]), (int)steps[i])).ToArray();
            int width = _word.Cols;
            foreach (var (w, b, _) in _layers)
            {
                if (w.Cols != 3 * width || b.Length != w.Rows) throw new FormatException("Explanation model: the layers don't fit together.");
                width = w.Rows;
            }
            if (_word.Rows != words.Length || _group.Cols != _word.Cols || _ask.Cols != _word.Cols || _ask.Rows != concepts.Sum(c => c.Points.Count) || _out.Cols != width || _out.Rows != column || _outBias.Length != column)
                throw new FormatException("Explanation model: the tables don't fit together.");
        }

        private static float[] Floats(object node) => Array.ConvertAll(MiniJson.Numbers(node), x => (float)x);

        public ExplainConcept Concept(string id) => Concepts.First(c => c.Id == id);

        // ---------------------------------------------------------------- listening

        /// <summary>
        /// For every point of the concept, in order: how sure it is that the text makes it. A short answer may mean something
        /// only after the question it answers, so the model reads that first; the question makes no point itself. Whoever
        /// was just asked about a point is more likely to be making it, so it takes less to hear that one, but not to hear a
        /// mistake denied that it hears made, too. To a question that has "no" for its answer, a no with any reason denies the
        /// mistake, even a reason the network can't make sense of, as long as it doesn't hear the mistake in it. Safe to call
        /// from another thread.
        /// </summary>
        public Heard[] Hear(ExplainConcept concept, string text, string asked)
        {
            var words = new List<string>();
            var source = new List<int>();
            Clean(asked, words, source);
            int start = words.Count;
            source.Clear();
            Clean(text, words, source);
            var heard = new Heard[concept.Points.Count];
            int n = words.Count - start;
            if (n == 0) { for (int i = 0; i < heard.Length; i++) heard[i] = new Heard(0, 0, -1); return heard; }
            var about = concept.Points.FirstOrDefault(p => p.Ask == asked);
            var h = Run(words, about);
            for (int i = 0; i < heard.Length; i++)
            {
                var p = concept.Points[i];
                var (top, best) = Strongest(h, p.Column, start, n);
                if (about != null && p.Id == (about.Fix ?? about.Id)) top += _askedBonus;
                bool denied = p.IsMistake && (Strongest(h, p.NotSo, start, n).z + (p == about && top < 0 ? _askedBonus : 0) >= 0 || p == about && p.AnsweredByNo && top < 0 && SaysNo(words, start));
                heard[i] = new Heard(1 / (1 + Math.Exp(-top)), source[Math.Max(0, best - 4)], source[Math.Min(n - 1, best + 4)], denied: denied);
            }
            return heard;
        }

        /// <summary>The place in the learner's own words where something is said most clearly.</summary>
        private (double z, int at) Strongest(float[] h, int column, int start, int n)
        {
            int best = 0;
            double top = double.NegativeInfinity;
            for (int t = 0; t < n; t++)
            {
                double z = _outBias[column];
                for (int k = 0, a = column * _out.Cols, b = (start + t) * _out.Cols; k < _out.Cols; k++) z += _out.Values[a + k] * h[b + k];
                if (z > top) { top = z; best = t; }
            }
            return (top, best);
        }

        private static readonly string[] No = { "no", "nope", "nah", "know", "not really", "not always", "not necessarily", "of course not", "i do not think so" };   // "know" is what a speech recognizer makes of many a "no"
        private static readonly HashSet<string> First = Set("um uh oh ah hm hmm well okay so yeah but");   // may come before it
        private static readonly HashSet<string> NoAnswer = new HashSet<string> { "no idea", "no clue", "no matter", "no doubt", "no problem", "no question" };
        private static readonly HashSet<string> NoReason = Set("no nope nah know not never a an the and or but so because if then it that this these those they them he she we you i me my is are was were be been am do does did "
            + "have has had can could will would should of in on to for with at as just only really very quite at all any well um uh oh okay yeah yes like way kind sort what which who how why when where "
            + "there here right wrong true false correct sure maybe guess think thought believe mean means meant say said tell idea clue question answer sorry again repeat explain try help let wait hold hang "
            + "second give get got understand hear see lost confused still either too course absolutely definitely certainly");   // nothing but these is no reason

        private static HashSet<string> Set(string words) => new HashSet<string>(words.Split(' '));

        /// <summary>Whether an answer starts with a no and goes on to say anything about it. "No, that's wrong" doesn't, and "no idea" isn't even a no.</summary>
        public static bool SaysNo(List<string> words, int start)
        {
            while (start < words.Count && First.Contains(words[start])) start++;
            string text = (string.Join(" ", words.Skip(start)) + " ").Replace("have to ", "must ");
            string no = No.FirstOrDefault(n => text.StartsWith(n + " ", StringComparison.Ordinal));
            if (no == null) return false;
            var said = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return !NoAnswer.Contains(string.Join(" ", said.Take(2))) && said.Skip(no.Split(' ').Length).Any(w => !NoReason.Contains(w));
        }

        /// <summary>The words a point went by, for example "speedometer shows right now".</summary>
        public static string Quote(string text, Heard heard)
        {
            var raw = Split(text);
            return heard.To < heard.From ? "" : string.Join(" ", raw.Skip(heard.From).Take(heard.To - heard.From + 1));
        }

        /// <summary>
        /// The layers: each looks at a word and at one word on both sides, 1, 2 and 4 away, so every place takes in 15 words.
        /// What was asked about is added to every word, for those too far from the question to see it.
        /// </summary>
        private float[] Run(List<string> words, ExplainPoint about)
        {
            int n = words.Count, width = _word.Cols;
            var h = new float[n * width];
            var groups = new List<int>();
            for (int t = 0; t < n; t++)
            {
                LetterGroups(words[t], _group.Rows, groups);
                int at = t * width;
                foreach (int g in groups) for (int k = 0; k < width; k++) h[at + k] += _group.Values[g * width + k];
                for (int k = 0; k < width; k++) h[at + k] /= groups.Count;
                if (_index.TryGetValue(words[t], out int own)) for (int k = 0; k < width; k++) h[at + k] += _word.Values[own * width + k];
                if (about != null) for (int k = 0; k < width; k++) h[at + k] += _ask.Values[about.Column * width + k];
            }
            for (int l = 0; l < _layers.Length; l++)
            {
                var (w, b, step) = _layers[l];
                int wide = w.Rows;
                var next = new float[n * wide];
                for (int t = 0; t < n; t++)
                for (int o = 0; o < wide; o++)
                {
                    float sum = b[o];
                    for (int side = 0; side < 3; side++)
                    {
                        int from = t + (side - 1) * step;
                        if (from < 0 || from >= n) continue;
                        int a = o * w.Cols + side * width, c = from * width;
                        for (int k = 0; k < width; k++) sum += w.Values[a + k] * h[c + k];
                    }
                    next[t * wide + o] = Math.Max(0, sum) + (l > 0 ? h[t * width + o] : 0);   // from the second layer on, added to what was there
                }
                h = next;
                width = wide;
            }
            return h;
        }

        /// <summary>Every run of 3 to 5 letters of ^word$, each hashed (FNV-1a) into one of the buckets. They tell the model about words it never met.</summary>
        internal static void LetterGroups(string word, int buckets, List<int> groups)
        {
            groups.Clear();
            string s = "^" + word + "$";
            for (int size = 3; size <= 5; size++)
            for (int i = 0; i + size <= s.Length; i++)
            {
                uint hash = 2166136261;
                for (int k = 0; k < size; k++) hash = unchecked((hash ^ s[i + k]) * 16777619);
                groups.Add((int)(hash % (uint)buckets));
            }
        }

        // ---------------------------------------------------------------- jargon

        /// <summary>Words in the text that someone new to calculus wouldn't know, apart from the one being explained.</summary>
        public List<string> JargonIn(ExplainConcept concept, string text)
        {
            var words = new List<string>();
            Clean(text, words, new List<int>());
            string asked = (concept.Question + " " + concept.Title).ToLowerInvariant();
            var found = new List<string>();
            foreach (var j in Jargon.Keys)
            {
                if (asked.Contains(j) || found.Contains(j)) continue;
                string many = j + "s", past = j + "d";
                if (words.Any(w => w == j || w == many || w == past)) found.Add(j);
            }
            return found;
        }

        // ---------------------------------------------------------------- cleaning up

        private static readonly string[] Numbers = "zero one two three four five six seven eight nine ten eleven twelve".Split(' ');
        private static readonly Dictionary<char, string> Symbols = new Dictionary<char, string>
        {
            ['+'] = "plus", ['='] = "equals", ['*'] = "times", ['\u00d7'] = "times", ['/'] = "over", ['\u2212'] = "minus", ['%'] = "percent", ['\u00b2'] = "squared", ['\u00b3'] = "cubed", ['\u221e'] = "infinity"
        };
        private static readonly Dictionary<string, string> Short = new Dictionary<string, string>
        {
            ["can't"] = "can not", ["cannot"] = "can not", ["won't"] = "will not", ["ain't"] = "is not", ["let's"] = "let us", ["dx"] = "d x", ["dy"] = "d y", ["ok"] = "okay", ["cuz"] = "because",
            ["'cause"] = "because", ["gonna"] = "going to", ["wanna"] = "want to", ["gotta"] = "got to", ["kinda"] = "kind of", ["sorta"] = "sort of", ["till"] = "until",
            ["dont"] = "do not", ["doesnt"] = "does not", ["didnt"] = "did not", ["isnt"] = "is not", ["arent"] = "are not", ["wasnt"] = "was not", ["cant"] = "can not", ["wont"] = "will not",
            ["couldnt"] = "could not", ["wouldnt"] = "would not", ["shouldnt"] = "should not", ["havent"] = "have not", ["hasnt"] = "has not", ["thats"] = "that is", ["youre"] = "you are",
            ["theyre"] = "they are", ["im"] = "i am", ["ive"] = "i have"
        };
        private static readonly (string end, string word)[] Endings = { ("n't", "not"), ("'re", "are"), ("'ll", "will"), ("'ve", "have"), ("'m", "am"), ("'d", "would") };
        private static readonly HashSet<string> Is = new HashSet<string>("it that what there he she who where here how everything something nothing".Split(' '));

        public static string[] Split(string text) => (text ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>
        /// The words the model sees: small letters, short forms written out, symbols and small numbers as words, other
        /// numbers as "#". <paramref name="source"/> gets, for each of them, the number of the word in the text it came from.
        /// </summary>
        public static void Clean(string text, List<string> words, List<int> source)
        {
            var raw = Split(text);
            var part = new StringBuilder();
            for (int i = 0; i < raw.Length; i++)
            {
                string w = raw[i].ToLowerInvariant().Replace('\u2019', '\'').Replace('\u2018', '\'');
                bool digits = false;
                void End()
                {
                    if (part.Length == 0) return;
                    foreach (var word in Spell(part.ToString()).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { words.Add(word); source.Add(i); }
                    part.Clear();
                    digits = false;
                }
                foreach (char ch in w)
                {
                    bool digit = ch >= '0' && ch <= '9', letter = ch >= 'a' && ch <= 'z' || ch == '\'';
                    if (digit)
                    {
                        if (part.Length > 0 && !digits) End();
                        digits = true;
                        part.Append(ch);
                    }
                    else if (letter)
                    {
                        if (digits) End();
                        part.Append(ch);
                    }
                    else if (digits && (ch == '.' || ch == ',')) part.Append(ch);
                    else
                    {
                        End();
                        if (Symbols.TryGetValue(ch, out var name)) { words.Add(name); source.Add(i); }
                    }
                }
                End();
            }
        }

        private static string Spell(string part)
        {
            if (part[0] >= '0' && part[0] <= '9')
            {
                string d = part.TrimEnd('.', ',').Replace(",", "");
                return d.Length < 3 && int.TryParse(d, NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n <= 12 ? Numbers[n] : "#";
            }
            if (Short.TryGetValue(part, out var full)) return full;
            part = part.Trim('\'');
            if (Short.TryGetValue(part, out full)) return full;
            foreach (var (end, word) in Endings)
                if (part.Length > end.Length && part.EndsWith(end, StringComparison.Ordinal)) return part.Substring(0, part.Length - end.Length).Replace("'", "") + " " + word;
            if (part.EndsWith("'s", StringComparison.Ordinal))
            {
                string b = part.Substring(0, part.Length - 2).Replace("'", "");
                return Is.Contains(b) ? b + " is" : b;
            }
            return part.Replace("'", "");
        }
    }
}
