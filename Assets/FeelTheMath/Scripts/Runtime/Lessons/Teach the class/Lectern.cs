using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.Teaching
{
    /// <summary>
    /// The screen between the learner and the class. It shows the words as they are spoken, with the ones that made sense
    /// to the class in green, and has three ways to explain: speak, type on its keyboard, or pick ready sentences. It only
    /// draws and reports what was pressed; <see cref="TeachStep"/> decides what happens.
    /// </summary>
    public sealed class Lectern
    {
        public enum Way { Speak, Keys, Cards }

        public const float Width = 1.7f, Height = 0.5f, Distance = 1.3f, BelowEyes = 0.36f, Tilt = 15.5f;
        public const int MaxCards = 8;

        private const float LeftX = -0.83f, LeftWidth = 0.34f, MiddleX = -0.465f, MiddleWidth = 0.9f, RightX = 0.46f, RightWidth = 0.37f;
        private const float BoxTop = 0.19f, BoxBottom = -0.235f, KeysTop = 0.045f, Pad = 0.015f;
        private const float Letters = 0.021f, SmallLetters = 0.0165f, KeyX = MiddleWidth / 10, KeyY = 0.056f, KeyWidth = KeyX - 0.008f, KeyHeight = 0.048f;

        public readonly Transform Root;
        public Action<Way> OnWay;
        public Action OnDone, OnSource, OnEnd;
        /// <summary>A key was pressed: a letter, " ", "back" for one letter, "word" for the last word, or "clear".</summary>
        public Action<string> OnKey;
        /// <summary>A suggested word was pressed.</summary>
        public Action<string> OnWord;
        public Action<int> OnCard;

        private readonly Transform _stand, _box, _keys, _cards;
        private readonly TextMesh _heading, _words, _prompt, _status, _hint, _understood, _understoodTitle, _plain;
        private readonly WorldButton _speak, _type, _pick, _source, _done, _end;
        private readonly WorldButton[] _suggested = new WorldButton[5], _sentences = new WorldButton[MaxCards];
        private readonly Transform _boxBack;
        private string _written = "", _caret = "";
        private bool _listening;

        public Way Current { get; private set; } = Way.Speak;

        /// <param name="parent">The step's own root.</param>
        /// <param name="place">Where the learner stands and which way they look, in the parent's space.</param>
        /// <param name="eyes">How high their eyes are.</param>
        /// <param name="help">The button for help: back to the source, or a hint.</param>
        /// <param name="sentences">False leaves out the ready sentences.</param>
        public Lectern(LessonContext ctx, Transform parent, Pose place, float eyes, string title, string help = "Back to the source", bool sentences = true)
        {
            var palette = ctx.Palette;
            Root = new GameObject("Console").transform;
            Root.SetParent(parent, false);
            float height = eyes - BelowEyes;
            Root.localPosition = place.position + place.rotation * new Vector3(0, height, Distance);
            Root.localRotation = place.rotation * Quaternion.Euler(Tilt, 0, 0);
            Draw.Shape(PrimitiveType.Quad, Root, new Vector3(0, 0, 0.012f), new Vector3(Width, Height, 1), palette.Chalkboard, keepCollider: true);
            Board.Frame(Root, new Vector2(Width, Height), 0.02f, palette, 0.022f);
            _stand = new GameObject("Lectern").transform;
            _stand.SetParent(parent, false);
            _stand.localPosition = place.position + place.rotation * new Vector3(0, 0, Distance + 0.1f);
            _stand.localRotation = place.rotation;
            float top = height - 0.12f;
            Draw.Boxes(_stand, palette.Lit(Palette.Wood), (new Vector3(0, top / 2, 0), new Vector3(0.42f, top, 0.16f)), (new Vector3(0, 0.02f, 0), new Vector3(0.6f, 0.04f, 0.34f)));

            _heading = Draw.Text(Root, "", new Vector3(LeftX, 0.224f, -0.004f), 0.028f, Palette.Highlight, TextAnchor.MiddleLeft);
            Heading = title;
            _end = WorldButton.Create(Root, "End here", new Vector3(0.735f, 0.222f, -0.008f), new Vector2(0.19f, 0.042f), palette, () => OnEnd?.Invoke(), 0.018f);

            WorldButton Left(string label, float y, float h, Action press) =>
                WorldButton.Create(Root, label, new Vector3(LeftX + LeftWidth / 2, y, -0.008f), new Vector2(LeftWidth, h), palette, press, 0.022f);
            _speak = Left("Speak", 0.158f, 0.066f, () => OnWay?.Invoke(Way.Speak));
            _type = Left("Keyboard", 0.082f, 0.066f, () => OnWay?.Invoke(Way.Keys));
            _pick = Left("Ready sentences", 0.006f, 0.066f, () => OnWay?.Invoke(Way.Cards));
            _pick.SetVisible(sentences);
            _source = Left(help, -0.092f, 0.066f, () => OnSource?.Invoke());
            _done = Left("I'm done", -0.195f, 0.085f, () => OnDone?.Invoke());

            _hint = Draw.Text(Root, "", new Vector3(LeftX, -0.1385f, -0.003f), 0.0155f, Palette.Highlight, TextAnchor.MiddleLeft);

            // The words.
            _box = Group("Words");
            _boxBack = Draw.Shape(PrimitiveType.Quad, _box, Vector3.zero, Vector3.one, palette.Unlit(Palette.Background)).transform;
            _words = Draw.Text(_box, "", new Vector3(MiddleX + Pad, BoxTop - 0.012f, -0.003f), Letters, Palette.Text, TextAnchor.UpperLeft);
            _prompt = Draw.Text(_box, "", new Vector3(MiddleX + Pad, BoxTop - 0.012f, -0.003f), Letters, Palette.Muted, TextAnchor.UpperLeft);
            _understoodTitle = Draw.Text(_box, "", new Vector3(RightX, BoxTop - 0.012f, -0.003f), SmallLetters, Palette.Muted, TextAnchor.UpperLeft);
            _understood = Draw.Text(_box, "", new Vector3(RightX, BoxTop - 0.045f, -0.003f), SmallLetters, Palette.Area, TextAnchor.UpperLeft);
            _plain = Draw.Text(_box, "", new Vector3(RightX, 0, -0.003f), SmallLetters, Palette.Slope, TextAnchor.UpperLeft);
            _status = Draw.Text(Root, "", new Vector3(MiddleX + Pad, BoxBottom + 0.010f, -0.003f), SmallLetters, Palette.Highlight, TextAnchor.MiddleLeft);

            // The keyboard.
            _keys = Group("Keyboard");
            string[] rows = { "qwertyuiop", "asdfghjkl'", "zxcvbnm,." };
            float y0 = KeysTop - KeyY * 1.5f;
            for (int r = 0; r < rows.Length; r++)
            for (int i = 0; i < rows[r].Length; i++)
            {
                string letter = rows[r][i].ToString();
                Key(palette, letter, i, 1, y0 - r * KeyY, 0.027f, () => OnKey?.Invoke(letter));
            }
            Key(palette, "Del", 9, 1, y0 - 2 * KeyY, 0.02f, () => OnKey?.Invoke("back"));
            Key(palette, "Clear", 0, 1.5f, y0 - 3 * KeyY, 0.02f, () => OnKey?.Invoke("clear"));
            Key(palette, "Space", 1.5f, 6, y0 - 3 * KeyY, 0.02f, () => OnKey?.Invoke(" "));
            Key(palette, "Delete word", 7.5f, 2.5f, y0 - 3 * KeyY, 0.02f, () => OnKey?.Invoke("word"));
            for (int i = 0; i < _suggested.Length; i++)
            {
                int n = i;
                _suggested[i] = Key(palette, "", 2 * i, 2, KeysTop - KeyY / 2, 0.021f, () => OnWord?.Invoke(_suggested[n].Label));
            }

            // The sentences.
            _cards = Group("Sentences");
            const float wide = RightX + RightWidth - MiddleX;
            for (int i = 0; i < _sentences.Length; i++)
            {
                int n = i;
                _sentences[i] = WorldButton.Create(_cards, "", new Vector3(MiddleX + wide / 2, BoxTop - 0.0225f - i * 0.049f, -0.008f), new Vector2(wide, 0.043f), palette, () => OnCard?.Invoke(n), 0.017f);
            }
            // On a phone, whoever takes the keyboard gets it in large.
            PhoneCloseUp.Mark(_keys, new Rect(MiddleX - 0.01f, BoxBottom - 0.01f, MiddleWidth + 0.02f, BoxTop - BoxBottom + 0.02f), atOnce: true);
            PhoneCloseUp.Mark(_cards, new Rect(MiddleX - 0.01f, BoxBottom - 0.01f, wide + 0.02f, BoxTop - BoxBottom + 0.02f), atOnce: true);
            Show(Way.Speak);
        }

        /// <summary>For the phone's camera: this screen, and the place for what the class says above the students' heads.</summary>
        public bool PhonePoints(SpeechBubble bubble, List<Vector3> points)
        {
            if (!FeelTheMathApp.FacingClass) return false;   // the learner has turned to the board
            foreach (float x in new[] { -Width / 2, Width / 2 })
            foreach (float y in new[] { -Height / 2, Height / 2 }) points.Add(Root.TransformPoint(new Vector3(x, y, 0)));
            foreach (float x in new[] { -1.3f, 1.3f }) points.Add(bubble.Root.TransformPoint(new Vector3(x, 0.55f, 0)));
            return true;
        }

        private Transform Group(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(Root, false);
            return t;
        }

        private WorldButton Key(Palette palette, string label, float column, float wide, float y, float letters, Action press) =>
            WorldButton.Create(_keys, label, new Vector3(MiddleX + (column + wide / 2) * KeyX, y, -0.008f), new Vector2(wide * KeyX - (KeyX - KeyWidth), KeyHeight), palette, press, letters);

        // ---------------------------------------------------------------- what it shows

        public void Show(Way way)
        {
            Current = way;
            _keys.gameObject.SetActive(way == Way.Keys);
            _cards.gameObject.SetActive(way == Way.Cards);
            _box.gameObject.SetActive(way != Way.Cards);
            float bottom = way == Way.Keys ? KeysTop + 0.006f : BoxBottom;
            _boxBack.localPosition = new Vector3(MiddleX + MiddleWidth / 2, (BoxTop + bottom) / 2, 0.004f);
            _boxBack.localScale = new Vector3(MiddleWidth - 0.008f, BoxTop - bottom, 1);
            _status.gameObject.SetActive(way != Way.Keys);
            Label();
        }

        public string Heading { set => Draw.Fit(_heading, value, 1.4f, 0.028f, 0.02f, maxLines: 1); }

        public bool Listening { set { _listening = value; Label(); } }

        private void Label()
        {
            _speak.Label = _listening ? "Stop" : "Speak";
            _speak.Ready = _listening;
        }

        /// <summary>Points at the ways that need no microphone.</summary>
        public bool OfferOtherWays { set { _type.Ready = value && Current == Way.Speak; _pick.Ready = value && Current == Way.Speak; } }

        /// <summary>One line about what is going on.</summary>
        public string Status { set => Draw.Fit(_status, value, Current == Way.Cards ? RightX + RightWidth - MiddleX - 2 * Pad : MiddleWidth - 2 * Pad, SmallLetters, 0.013f, maxLines: 1); }

        /// <summary>Why the big button doesn't help yet. It stands right above that button.</summary>
        public string Hint { set => Draw.Fit(_hint, value, LeftWidth, 0.0155f, 0.012f, maxLines: 1); }

        /// <summary>What to do, while there are no words yet.</summary>
        public string Prompt { set => _prompt.text = Draw.WrapTo(value, MiddleWidth - 2 * Pad, Letters); }

        /// <summary>
        /// Writes the explanation so far: its last lines, as many as fit. The words the class goes by are green, and
        /// orange where they lead it astray.
        /// </summary>
        /// <param name="marks">First and last word of each part to colour, counted in the text split at spaces.</param>
        public void Write(string text, IReadOnlyList<(int from, int to, bool wrong)> marks)
        {
            _prompt.gameObject.SetActive(text.Length == 0);
            float room = BoxTop - (Current == Way.Keys ? KeysTop + 0.006f : BoxBottom + 0.03f) - 0.016f;
            int most = Mathf.FloorToInt(room / (Letters * Draw.LineStep) + 0.02f);
            var lines = Draw.WrapTo(text, MiddleWidth - 2 * Pad, Letters).Split('\n');
            int first = Mathf.Max(0, lines.Length - most), word = 0;
            var sb = new StringBuilder();
            string good = ColorUtility.ToHtmlStringRGB(Palette.Area), bad = ColorUtility.ToHtmlStringRGB(Palette.Slope);
            for (int l = 0; l < lines.Length; l++)
            {
                string open = null;
                foreach (var w in lines[l].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int at = word++;
                    if (l < first) continue;
                    string color = null;
                    foreach (var m in marks) if (at >= m.from && at <= m.to) { color = m.wrong ? bad : color ?? good; }
                    if (color != open && open != null) sb.Append("</color>");
                    if (sb.Length > 0 && sb[sb.Length - 1] != '\n') sb.Append(' ');
                    if (color != open && color != null) sb.Append("<color=#").Append(color).Append('>');
                    open = color;
                    sb.Append(w);
                }
                if (open != null) sb.Append("</color>");
                if (l >= first && l < lines.Length - 1) sb.Append('\n');
            }
            _words.text = _written = sb.ToString();
            _caret = text.Length == 0 ? "" : text.EndsWith(" ", StringComparison.Ordinal) ? " |" : "|";
        }

        /// <summary>The line that blinks where the next letter goes.</summary>
        public void Caret(bool on) => _words.text = on ? _written + _caret : _written;

        /// <summary>The ideas that came across so far, and technical words with a plainer way to say them.</summary>
        public void Understood(IReadOnlyList<string> ideas, int outOf, IReadOnlyList<(string word, string plain)> technical)
        {
            _understoodTitle.text = ideas.Count == 0 ? "The class is listening" : $"The class got {ideas.Count} of {outOf} ideas";
            float y = BoxTop - 0.045f, tall = ideas.Count == 0 ? 0 : Draw.Fit(_understood, string.Join("\n", ideas.Select(i => "+ " + i)), RightWidth, SmallLetters, 0.013f, maxTall: 0.24f);
            if (ideas.Count == 0) _understood.text = "";
            _plain.transform.localPosition = new Vector3(RightX, y - tall - 0.018f, -0.003f);
            if (technical.Count == 0) { _plain.text = ""; return; }
            Draw.Fit(_plain, string.Join("\n", technical.Take(2).Select(t => $"New to \"{t.word}\"? Say \"{t.plain}\".")), RightWidth, SmallLetters, 0.013f, maxTall: y - tall - 0.018f - BoxBottom);
        }

        /// <summary>The same column in an exam, which doesn't say how it is going: a title, and anything the learner may know.</summary>
        public void Aside(string title, string text, Color color)
        {
            _understoodTitle.text = title;
            _plain.text = "";
            _understood.color = color;
            Draw.Fit(_understood, text, RightWidth, SmallLetters, 0.013f, maxTall: BoxTop - 0.045f - BoxBottom);
        }

        /// <summary>The sentences to pick from; the picked ones are green, numbered in the order they were picked.</summary>
        public void Sentences(IReadOnlyList<string> cards, IReadOnlyList<int> picked)
        {
            for (int i = 0; i < _sentences.Length; i++)
            {
                _sentences[i].SetVisible(i < cards.Count);
                if (i >= cards.Count) continue;
                int at = -1;
                for (int k = 0; k < picked.Count; k++) if (picked[k] == i) at = k;
                _sentences[i].Label = at < 0 ? cards[i] : $"{at + 1}.  {cards[i]}";
                _sentences[i].Ready = at >= 0;
            }
        }

        public void Suggest(IReadOnlyList<string> words)
        {
            for (int i = 0; i < _suggested.Length; i++)
            {
                _suggested[i].SetVisible(i < words.Count);
                if (i < words.Count) _suggested[i].FitLabel(words[i], 2 * KeyX - 0.024f, 0.021f);
            }
        }

        /// <summary>The big button at the bottom left; green when there is enough to go by.</summary>
        public void Done(string label, bool usable, bool enough) { _done.Label = label; _done.Interactable = usable; _done.Ready = enough; }

        /// <summary>Shows the way back to the source; green when that would help now.</summary>
        public void Source(bool visible, bool helps, bool usable = true) { _source.SetVisible(visible); _source.Ready = helps; _source.Interactable = usable; }

        /// <summary>What the small button at the top right does.</summary>
        public string EndLabel { set => _end.Label = value; }

        /// <summary>Only the big button stays: the class has no more questions.</summary>
        public void Close(string label)
        {
            foreach (var b in new[] { _speak, _type, _pick, _source, _end }) b.SetVisible(false);
            Show(Way.Speak);   // no keys, no sentences
            Hint = Status = "";
            Done(label, true, true);
        }
    }
}
