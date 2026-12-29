using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning.Story
{
    /// <summary>
    /// Hears whether somebody said an idea, by its words. Every idea of a verbal exam comes with the ways to say it:
    /// "rise/up run/right | steep*" is heard in "how far it goes up for each step to the right" and in "the steepness".
    /// "|" separates the ways. All words of one way must be said close together, in any order; "/" separates words that
    /// will do for the same place. A word stands for its endings, too ("rise" for "rises" and "rising"), "deriv*" for
    /// everything that begins like that, and "=mean" for nothing but itself.
    ///
    /// It goes by words, not by meaning, so it can be fooled. A "not" right before the words counts as saying the opposite.
    /// </summary>
    public sealed class WordListener
    {
        /// <summary>The words of one way may be this far apart, counted from the first to the last.</summary>
        public const int Near = 12;

        private sealed class Place
        {
            public readonly HashSet<string> Words = new HashSet<string>();
            public readonly List<string> Beginnings = new List<string>();
            public bool Fits(string word)
            {
                if (Words.Contains(word) || Alike.TryGetValue(word, out var meant) && Words.Contains(meant)) return true;
                foreach (var b in Beginnings) if (word.StartsWith(b, StringComparison.Ordinal)) return true;
                return false;
            }
        }

        private readonly List<(Place[] places, bool negative)> _ways = new List<(Place[], bool)>();

        /// <summary>What the speech recognizer writes for words it hears a lot less often.</summary>
        private static readonly Dictionary<string, string> Alike = new Dictionary<string, string>
        {
            ["sign"] = "sine", ["signs"] = "sine", ["route"] = "root", ["routes"] = "root", ["plain"] = "plane", ["plains"] = "plane", ["access"] = "axis",
            ["flocks"] = "flux", ["vortex"] = "vertex", ["wait"] = "weight", ["waited"] = "weighted", ["principle"] = "principal", ["currant"] = "current", ["chords"] = "cords"
        };

        private static readonly HashSet<string> Nots = new HashSet<string> { "not", "never", "no", "nor", "neither", "without", "nothing", "zero", "none" };
        private static readonly HashSet<string> Denials = new HashSet<string> { "not", "never", "no", "nor", "neither", "without" };
        /// <summary>After one of these, a "not" before it is about something else: "not how high, but how steep".</summary>
        private static readonly HashSet<string> Turns = new HashSet<string> { "but", "instead", "rather", "just", "only", "it", "because", "so", "then", "and", "that", "matter", "matters" };

        public WordListener(string ways)
        {
            foreach (var way in ways.Split('|'))
            {
                var places = way.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(ReadPlace).ToArray();
                if (places.Length == 0) throw new ArgumentException($"An empty way to say it in \"{ways}\".");
                _ways.Add((places, places.Any(p => p.Words.Overlaps(Nots))));
            }
        }

        private static Place ReadPlace(string text)
        {
            var place = new Place();
            foreach (var word in text.Split('/'))
            {
                if (word.Length == 0) throw new ArgumentException($"An empty word in \"{text}\".");
                if (word[word.Length - 1] == '*') place.Beginnings.Add(word.Substring(0, word.Length - 1));
                else if (word[0] == '=') place.Words.Add(word.Substring(1));
                else place.Words.UnionWith(Forms(word));
            }
            return place;
        }

        /// <summary>A word with its usual endings.</summary>
        internal static IEnumerable<string> Forms(string w)
        {
            yield return w;
            if (w.Length < 2) yield break;
            foreach (var end in new[] { "s", "es", "ed", "ing", "er", "est", "ly" }) yield return w + end;
            string cut = w.Substring(0, w.Length - 1);
            char last = w[w.Length - 1];
            if (last == 'e') foreach (var end in new[] { "ing", "ed", "er", "ers", "est" }) yield return cut + end;
            else if (last == 'y') foreach (var end in new[] { "ies", "ied", "ier", "iest", "ily" }) yield return cut + end;
            else if (w.Length >= 3 && w.Length <= 5 && !IsVowel(last) && IsVowel(w[w.Length - 2]) && !IsVowel(w[w.Length - 3]))
                foreach (var end in new[] { "ed", "ing", "er", "est" }) yield return w + last + end;
        }

        private static bool IsVowel(char c) => "aeiou".IndexOf(c) >= 0;

        public bool Hears(string text) => Hears(text, out _, out _);

        /// <summary>True when the text says it, and which words of the text it went by, counted in the text split at spaces.</summary>
        /// <param name="reply">The text answers a short question, so a "no" at its beginning is an answer and not just a way to start.</param>
        public bool Hears(string text, out int from, out int to, bool reply = false)
        {
            var words = new List<string>();
            var source = new List<int>();
            var ends = Read(text, words, source);
            Silence(words, reply);
            foreach (var (places, negative) in _ways)
            {
                if (!Find(words, ends, places, negative, out var used)) continue;
                from = source[used.Min()]; to = source[used.Max()];
                return true;
            }
            from = 0; to = -1;
            return false;
        }

        /// <summary>The words of a text. "Not zero" and "not equal to zero" become the one word "nonzero", or a determinant of anything but 0 would count as 0.</summary>
        /// <returns>For each word, whether a typed sentence ends with it. Speech has no sentences.</returns>
        private static bool[] Read(string text, List<string> words, List<int> source)
        {
            ExplainModel.Clean(text, words, source);
            var typed = ExplainModel.Split(text);
            var ends = new bool[words.Count];
            for (int i = 0; i < words.Count; i++)
                ends[i] = (i + 1 == words.Count || source[i + 1] != source[i]) && ".!?;".IndexOf(typed[source[i]][typed[source[i]].Length - 1]) >= 0;
            for (int i = 0; i + 1 < words.Count; i++)
            {
                if (words[i] != "not" && words[i] != "never") continue;
                int next = i + 1;
                while (next < words.Count - 1 && next < i + 4 && (words[next] == "equal" || words[next] == "equals" || words[next] == "to" || words[next] == "be" || words[next] == "exactly")) next++;
                if (words[next] != "zero") continue;
                words[i] = "nonzero";
                words[next] = "";
            }
            return ends;
        }

        /// <summary>These say nothing about the topic, but their "not" and "no" would. "^" stands for the beginning of the answer.</summary>
        private static readonly string[][] SaysNothing = ("do not know|did not know|would not know|do not really know|no idea|no clue|am not sure|am not so sure|am not really sure|am not quite sure|am not certain|^ not sure|do not remember|can not remember|"
            + "i can not say|i can not tell|i can not explain|i can not really say|i can not really tell|i can not really explain|do not understand|did not understand|do not get it|do not get this|do not get that|never heard|never learned|no question|not a clue|not the slightest|i mean|you mean|repeat the question|can you repeat|please repeat|say that again|say it again|^ well|^ no|^ oh well|^ um well").Split('|').Select(p => p.Split(' ')).ToArray();

        private static void Silence(List<string> words, bool reply)
        {
            foreach (var phrase in SaysNothing)
            {
                if (reply && phrase.Length == 2 && phrase[1] == "no") continue;
                int first = phrase[0] == "^" ? 1 : 0, length = phrase.Length - first;
                for (int i = 0; i + length <= (first == 1 ? Math.Min(length, words.Count) : words.Count); i++)
                {
                    int k = 0;
                    while (k < length && words[i + k] == phrase[first + k]) k++;
                    if (k == length) for (int j = 0; j < k; j++) words[i + j] = "";
                }
            }
        }

        /// <summary>The words of the text that it goes by, for leaving them out in a hint.</summary>
        internal HashSet<int> WordsOf(string text)
        {
            var words = new List<string>();
            var source = new List<int>();
            var ends = Read(text, words, source);
            foreach (var (places, negative) in _ways)
                if (Find(words, ends, places, negative, out var used)) return new HashSet<int>(used.Select(i => source[i]));
            return new HashSet<int>();
        }

        private static bool Find(List<string> words, bool[] ends, Place[] places, bool negative, out int[] used)
        {
            used = new int[places.Length];
            for (int start = 0; start < words.Count; start++)
            {
                // The way begins at this word: one of its places has to be here, and the others soon after.
                for (int first = 0; first < places.Length; first++)
                {
                    if (!places[first].Fits(words[start])) continue;
                    for (int i = 0; i < used.Length; i++) used[i] = -1;
                    used[first] = start;
                    if (!Fill(words, places, used, 0, start, Math.Min(words.Count - 1, start + Near - 1))) continue;
                    if (!negative && Denied(words, ends, start)) continue;
                    return true;
                }
            }
            return false;
        }

        private static bool Fill(List<string> words, Place[] places, int[] used, int at, int start, int end)
        {
            while (at < places.Length && used[at] >= 0) at++;
            if (at == places.Length) return true;
            for (int i = start + 1; i <= end; i++)
            {
                if (Array.IndexOf(used, i) >= 0 || !places[at].Fits(words[i])) continue;
                used[at] = i;
                if (Fill(words, places, used, at + 1, start, end)) return true;
                used[at] = -1;
            }
            return false;
        }

        private static bool Denied(List<string> words, bool[] ends, int first)
        {
            for (int i = first - 1; i >= 0 && i >= first - 4; i--)
            {
                if (ends[i] || Turns.Contains(words[i])) return false;
                if (Denials.Contains(words[i])) return true;
            }
            return false;
        }
    }
}
