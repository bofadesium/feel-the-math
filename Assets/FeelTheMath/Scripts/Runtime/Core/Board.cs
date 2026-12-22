using System;
using System.Collections.Generic;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>The big board in front of the learner: graphs go on it, with a title and a live readout line.</summary>
    public sealed class Board
    {
        public readonly Transform Root;
        /// <summary>Lesson content goes here; cleared between steps.</summary>
        public readonly Transform Content;
        public readonly Vector2 Size;
        private readonly TextMesh _title, _readout;

        public Board(Transform stage, Vector3 localPos, Vector2 size, Palette palette)
        {
            Size = size;
            Root = new GameObject("Board").transform;
            Root.SetParent(stage, false);
            Root.localPosition = localPos;
            Draw.Shape(PrimitiveType.Quad, Root, new Vector3(0, 0, 0.01f), new Vector3(size.x + 0.1f, size.y + 0.25f, 1), palette.Unlit(Palette.BoardColor), keepCollider: true);   // the pointer dot lands on it
            Draw.Shape(PrimitiveType.Cube, Root, new Vector3(0, -size.y / 2 - 0.16f, 0.0f), new Vector3(size.x + 0.14f, 0.04f, 0.08f), palette.Lit(Palette.Button));
            _title = Draw.Text(Root, "", new Vector3(-size.x / 2, size.y / 2 + 0.06f, -0.005f), 0.05f, Palette.Text, TextAnchor.MiddleLeft);
            _readout = Draw.Text(Root, "", new Vector3(0, -size.y / 2 - 0.08f, -0.005f), 0.034f, Palette.Highlight);
            Content = new GameObject("Content").transform;
            Content.SetParent(Root, false);
        }

        /// <summary>One line across the top; a long one gets smaller letters.</summary>
        public string Title { set => Draw.Fit(_title, value, Size.x, 0.05f, 0.03f, maxLines: 1); }
        public string Readout { set => _readout.text = value; }

        /// <summary>A plot occupying a fraction of the board (0..1 coordinates, origin bottom-left).</summary>
        public Plot2D AddPlot(string name, Rect boardFraction, Rect mathDomain)
        {
            var center = new Vector3((boardFraction.center.x - 0.5f) * Size.x, (boardFraction.center.y - 0.5f) * Size.y, 0);
            var size = new Vector2(boardFraction.width * Size.x, boardFraction.height * Size.y);
            return new Plot2D(Content, name, center, size, mathDomain);
        }

        public void ClearContent()
        {
            Draw.Clear(Content);
            Readout = "";
        }
    }

    /// <summary>A pressable box: point at it and pull the trigger (or press it with the keyboard shortcut).</summary>
    public sealed class WorldButton : MonoBehaviour
    {
        public static readonly List<WorldButton> All = new List<WorldButton>();

        public Action OnPress;
        public bool Interactable = true;
        public bool Ready;   // glows green: "this is what to press next"
        private Renderer _renderer;
        private TextMesh _label;
        private Palette _palette;
        private bool _hover;

        /// <param name="labelHeight">Letter height in metres; 0 picks one from the button height.</param>
        public static WorldButton Create(Transform parent, string label, Vector3 localPos, Vector2 size, Palette palette, Action onPress, float labelHeight = 0f)
        {
            var go = Draw.Shape(PrimitiveType.Cube, parent, localPos, new Vector3(size.x, size.y, 0.03f), palette.Lit(Palette.Button), keepCollider: true);
            go.name = "Button " + label;
            var b = go.AddComponent<WorldButton>();
            b._renderer = go.GetComponent<Renderer>();
            b._palette = palette;
            b.OnPress = onPress;
            // Text is a sibling so the cube's scale does not stretch it.
            b._label = Draw.Text(parent, label, localPos + new Vector3(0, 0, -0.02f), labelHeight > 0 ? labelHeight : Mathf.Min(0.035f, size.y * 0.4f), Palette.Text);
            b._label.gameObject.name = "Label " + label;
            return b;
        }

        public string Label { get => _label ? _label.text : ""; set { if (_label) _label.text = value; } }

        /// <summary>Shows or hides the button and its label together.</summary>
        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
            if (_label) _label.gameObject.SetActive(visible);
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);
        private void OnDestroy() { if (_label) Destroy(_label.gameObject); }

        public void SetHover(bool hover) => _hover = hover;

        private void LateUpdate()
        {
            if (_renderer == null) return;
            Color c = !Interactable ? Palette.Floor : (_hover ? Palette.ButtonHover : (Ready ? Palette.ButtonReady : Palette.Button));
            _renderer.sharedMaterial = _palette.Lit(c);
            if (_label) _label.color = Interactable ? Palette.Text : Palette.Muted;
        }

        /// <summary>Hover + press handling for all buttons from one pointer. Returns true if a button took the trigger.</summary>
        public static bool Process(PlayerInput input)
        {
            WorldButton hit = null;
            if (Physics.Raycast(input.PointerRay, out var info, 10f)) hit = info.collider.GetComponent<WorldButton>();
            foreach (var b in All) b.SetHover(b == hit && b.Interactable);
            if (hit != null && hit.Interactable && input.TriggerDown)
            {
                input.TriggerConsumed = true;
                hit.OnPress?.Invoke();
                return true;
            }
            return hit != null;
        }
    }

    /// <summary>Side panel with the step title, instructions, progress and Back / Next buttons.</summary>
    public sealed class InstructionPanel
    {
        public readonly Transform Root;
        private readonly TextMesh _header, _body, _progress, _hint;
        public readonly WorldButton Next, Back;
        private const float W = 0.95f, H = 1.05f, Margin = 0.05f;
        private const float HeaderTop = H / 2 - 0.097f, BodyTop = H / 2 - 0.2f, BodyBottom = -H / 2 + 0.195f;   // the hint line starts below BodyBottom
        private const float HeaderHeight = 0.042f, BodyHeight = 0.026f;

        public InstructionPanel(Transform stage, Vector3 localPos, Vector3 lookFrom, Palette palette, Action onNext, Action onBack)
        {
            Root = new GameObject("InstructionPanel").transform;
            Root.SetParent(stage, false);
            Root.localPosition = localPos;
            var dir = localPos - lookFrom; dir.y = 0;
            Root.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

            Draw.Shape(PrimitiveType.Quad, Root, new Vector3(0, 0, 0.01f), new Vector3(W, H, 1), palette.Unlit(Palette.BoardColor), keepCollider: true);
            _progress = Draw.Text(Root, "", new Vector3(-W / 2 + Margin, H / 2 - 0.06f, 0), 0.024f, Palette.Muted, TextAnchor.MiddleLeft);
            _header = Draw.Text(Root, "", new Vector3(-W / 2 + Margin, HeaderTop, 0), HeaderHeight, Palette.Text, TextAnchor.UpperLeft);
            _body = Draw.Text(Root, "", new Vector3(-W / 2 + Margin, BodyTop, 0), BodyHeight, Palette.Text, TextAnchor.UpperLeft);
            _hint = Draw.Text(Root, "", new Vector3(0, -H / 2 + 0.17f, 0), 0.022f, Palette.Muted);
            Back = WorldButton.Create(Root, "< Back", new Vector3(-0.23f, -H / 2 + 0.08f, -0.01f), new Vector2(0.34f, 0.09f), palette, onBack);
            Next = WorldButton.Create(Root, "Next >", new Vector3(0.23f, -H / 2 + 0.08f, -0.01f), new Vector2(0.34f, 0.09f), palette, onNext);
        }

        /// <summary>The header takes up to two lines and pushes the body down; the body gets smaller letters if it would reach the hint and the buttons.</summary>
        public void Show(string header, string body, string progress)
        {
            const float width = W - 2 * Margin;
            float top = BodyTop - Mathf.Max(0, Draw.Fit(_header, header, width, HeaderHeight, 0.03f, maxLines: 2) - HeaderHeight * Draw.LineStep);
            _body.transform.localPosition = new Vector3(-W / 2 + Margin, top, 0);
            Draw.Fit(_body, body, width, BodyHeight, 0.02f, maxTall: top - BodyBottom);
            _progress.text = progress;
        }

        public string Hint { set => _hint.text = value; }
        public void SetVisible(bool visible) => Root.gameObject.SetActive(visible);
    }
}
