using UnityEngine;
using UnityEngine.Rendering;

namespace FeelTheMath.Core
{
    /// <summary>
    /// The chalkboards that keep earlier pages. When the learner turns a page, the old one slides along a rail to the
    /// right of the main board, where it can still be read, and the page that was there slides up above it.
    ///
    /// A kept page is a photo of the board, so each one costs a single draw call and nothing on it can be pressed.
    /// </summary>
    public sealed class SlidingBoards : MonoBehaviour
    {
        private const float Seconds = 1.1f, Lift = 1.75f;
        private const float Turned = 39f * Mathf.Deg2Rad;   // how far the rail beside the main board turns toward the learner
        private const float Behind = 0.07f;   // the upper board hangs this much further back, so the next one can slide in front of it
        private const int PixelsPerMetre = 640;

        private sealed class Page
        {
            public Transform Root;
            public Material Material;
            public RenderTexture Photo;
            public Collider Collider;
            public TextMesh Caption;
            public bool Written;
            public float From, To;   // 0 = in front of the main board, 1 = beside it, 2 = above that
        }

        private Board _board;
        private Transform[] _notOnTheBoard;
        private Texture _blank;
        private Camera _camera;
        private Page _near, _far;
        private float _time = 1f;
        private Vector2 _size;
        private Vector3 _start;
        private float _straight, _restAt;   // along the rail: where it turns, and where the left end of a kept page stops
        private bool _hidden;

        /// <param name="notOnTheBoard">Things that may be in front of the board but don't belong in a picture of it: the pointer, a 3D graph.</param>
        public static SlidingBoards Build(Transform stage, Board board, Palette palette, params Transform[] notOnTheBoard)
        {
            var go = new GameObject("Sliding boards");
            go.transform.SetParent(stage, false);
            var s = go.AddComponent<SlidingBoards>();
            s._board = board;
            s._notOnTheBoard = notOnTheBoard;
            s._blank = palette.Slate;
            s._size = board.FaceSize;
            s._start = board.Root.localPosition + new Vector3(0, 0, -0.1f);
            s._straight = s._size.x + 0.1f;
            s._restAt = s._straight + 0.04f;

            // The photographer: sees only a thin slice of space at the board's surface.
            var camera = new GameObject("Board camera").AddComponent<Camera>();
            camera.transform.SetParent(board.Root, false);
            camera.transform.localPosition = new Vector3(0, 0, -0.2f);
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = s._size.y / 2;
            camera.aspect = s._size.x / s._size.y;
            camera.nearClipPlane = 0.02f;
            camera.farClipPlane = 0.25f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.BoardColor;
            camera.allowHDR = false;
            s._camera = camera;

            s._near = s.MakePage("Previous page", palette);
            s._far = s.MakePage("Page before that", palette);
            s.Rest(s._near, 1); s.Rest(s._far, 2);
            s.MakeRails(palette);
            return s;
        }

        /// <summary>True while a test is on: earlier pages could give answers away, so the boards show clean slate.</summary>
        public bool Hidden
        {
            get => _hidden;
            set { if (_hidden == value) return; _hidden = value; Show(_near); Show(_far); }
        }

        /// <summary>True when the board beside the main one holds a page.</summary>
        public bool HasPage => _near.Written;

        /// <summary>True while a page on its way to the right is still in front of the point x of the main board's wall (stage metres).</summary>
        public bool Covers(float x) => _time < 1 && transform.InverseTransformPoint(_near.Root.TransformPoint(new Vector3(-_size.x / 2, 0, 0))).x < x;

        /// <summary>
        /// Takes the page on the main board away. Call it before the board is cleared. A page with nothing on the board
        /// itself keeps the words of the side panel, passed in <paramref name="words"/>.
        /// </summary>
        public void Turn(string words)
        {
            if (_time < 1) { _time = 1; Place(); }   // pages turned quickly: a board still on its way would be in the photo
            var page = _far;   // the oldest page is wiped and its board used again
            Photograph(page, words);
            _far = _near; _near = page;
            page.Written = true;
            page.From = 0; page.To = 1;
            _far.From = 1; _far.To = 2;
            _time = 0;
            _near.Caption.text = "Previous page"; _far.Caption.text = "Two pages back";
            Show(_near); Show(_far);
            Place();
        }

        private void Update()
        {
            if (_time >= 1) return;
            _time = Mathf.Min(1, _time + Time.deltaTime / Seconds);
            Place();
        }

        private void Place()
        {
            float t = Mathf.SmoothStep(0, 1, _time);
            Pose(_near, Mathf.Lerp(_near.From, _near.To, t));
            // The older page gets out of the way first.
            Pose(_far, Mathf.Lerp(_far.From, _far.To, Mathf.SmoothStep(0, 1, Mathf.Min(1, _time * 1.7f))));
            bool still = _time >= 1;
            _near.Collider.enabled = still;   // a passing board must not catch the pointer
            _far.Collider.enabled = still;
        }

        private void Rest(Page p, float at) { p.From = p.To = at; Pose(p, at); }

        private void Show(Page p)
        {
            bool readable = p.Written && !_hidden;
            p.Material.SetTexture("_BaseMap", readable && p.Photo != null ? p.Photo : _blank);
            p.Caption.gameObject.SetActive(readable);
        }

        // ---------------------------------------------------------------- rail

        /// <summary>A point of the rail, <paramref name="s"/> metres from the main board's left edge: along that board, then turned toward the learner.</summary>
        private Vector3 Rail(float s)
        {
            float along = Mathf.Min(s, _straight), turned = Mathf.Max(0, s - _straight);
            return _start + new Vector3(-_size.x / 2 + along + turned * Mathf.Cos(Turned), 0, -turned * Mathf.Sin(Turned));
        }

        /// <summary>
        /// Both ends of a board ride on the rail. On its way round the corner a board is on the learner's side of both
        /// parts of the rail, so it passes in front of the main board and of the one that is making room.
        /// </summary>
        private void Pose(Page p, float at)
        {
            Vector3 left = Rail(Mathf.Min(1, at) * _restAt), right = Rail(RightEnd(Mathf.Min(1, at) * _restAt));
            float up = Mathf.Max(0, at - 1);
            var turn = Quaternion.LookRotation(Vector3.Cross(right - left, Vector3.up), Vector3.up);
            p.Root.localPosition = (left + right) / 2 + Vector3.up * (up * Lift) + turn * Vector3.forward * (Behind * Mathf.Min(1, up * 10));
            p.Root.localRotation = turn;
        }

        /// <summary>Where on the rail the right end is when the left end is at s.</summary>
        private float RightEnd(float s)
        {
            float lo = s + _size.x, hi = s + _size.x * 1.4f;   // round the corner is a little longer than the board
            var from = Rail(s);
            for (int i = 0; i < 16; i++)
            {
                float mid = (lo + hi) / 2;
                if ((Rail(mid) - from).magnitude < _size.x) lo = mid; else hi = mid;
            }
            return (lo + hi) / 2;
        }

        // ---------------------------------------------------------------- photo

        private void Photograph(Page page, string words)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var content = _board.Content;
            GameObject note = null;
            if (content.childCount == 0 && !string.IsNullOrEmpty(words))
            {
                var text = Draw.Text(content, "", new Vector3(-_board.Size.x / 2, _board.Size.y / 2 - 0.04f, -0.01f), 0.042f, Palette.Text, TextAnchor.UpperLeft);
                Draw.Fit(text, words, _board.Size.x, 0.042f, 0.026f, maxTall: _board.Size.y - 0.08f);
                note = text.gameObject;
            }
            int width = Mathf.RoundToInt(_size.x * PixelsPerMetre), height = Mathf.RoundToInt(_size.y * PixelsPerMetre);
            if (page.Photo == null)
            {
                page.Photo = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    name = "Kept page", useMipMap = true, autoGenerateMips = false, anisoLevel = 8, filterMode = FilterMode.Trilinear
                };
            }
            bool wasActive = _board.Root.gameObject.activeSelf;
            _board.Root.gameObject.SetActive(true);
            ShowTheRest(false);
            // Smooth edges take four samples per pixel; only the finished picture keeps its memory.
            var film = RenderTexture.GetTemporary(width, height, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            _camera.targetTexture = film;
            _camera.Render();
            _camera.targetTexture = null;
            Graphics.Blit(film, page.Photo);
            RenderTexture.ReleaseTemporary(film);
            page.Photo.GenerateMips();
            ShowTheRest(true);
            _board.Root.gameObject.SetActive(wasActive);
            if (note != null) { note.SetActive(false); Draw.Discard(note); }
        }

        private void ShowTheRest(bool show)
        {
            foreach (var root in _notOnTheBoard)
                foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !show;
        }

        // ---------------------------------------------------------------- parts

        private Page MakePage(string name, Palette palette)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            // A little dimmer than the main board, which stays the one to look at.
            var material = new Material(palette.Unlit(Color.white));
            material.SetColor("_BaseColor", new Color(0.86f, 0.86f, 0.86f));
            var face = Draw.Shape(PrimitiveType.Quad, root, Vector3.zero, new Vector3(_size.x, _size.y, 1), material, keepCollider: true);
            face.AddComponent<WorldButton>();   // does nothing, but takes the trigger: the buttons in the picture invite a pull, which must not reach the lesson
            Board.Frame(root, _size, 0.01f, palette);
            // Written on the frame's lower edge.
            var caption = Draw.Text(root, "", new Vector3(0, -_size.y / 2 - 0.0225f, -0.012f), 0.025f, Palette.Chalk);
            var page = new Page { Root = root, Material = material, Collider = face.GetComponent<Collider>(), Caption = caption };
            Show(page);
            return page;
        }

        private void MakeRails(Palette palette)
        {
            var metal = palette.Lit(new Color(0.45f, 0.47f, 0.5f));
            float end = RightEnd(_restAt) + 0.05f;
            foreach (float y in new[] { _size.y / 2 + 0.055f, -_size.y / 2 - 0.085f })
            {
                // Behind the sliding boards and in front of the main one.
                var offset = new Vector3(0, y, 0.03f);
                AddRail(transform, Rail(_straight) + offset, Rail(end) + offset);
                // The part along the main board belongs to it: the 3D calculator hides both.
                Vector3 board = _board.Root.localPosition;
                AddRail(_board.Root, Rail(0) + offset - board, Rail(_straight) + offset - board);
            }
            // The posts the upper board slides up on.
            foreach (float s in new[] { _restAt, RightEnd(_restAt) })
            {
                Vector3 p = Rail(s), middle = _near.Root.localPosition;
                p += (p - middle).normalized * 0.07f + _near.Root.localRotation * Vector3.forward * (Behind + 0.06f);
                float top = _start.y + Lift + _size.y / 2 + 0.1f;
                Draw.Shape(PrimitiveType.Cube, transform, new Vector3(p.x, top / 2, p.z), new Vector3(0.05f, top, 0.05f), metal)
                    .transform.localRotation = _near.Root.localRotation;
            }
        }

        private static void AddRail(Transform parent, params Vector3[] points)
        {
            var rail = Draw.Line(parent, new Color(0.30f, 0.32f, 0.34f), 0.03f, points);
            rail.alignment = LineAlignment.View;
            rail.gameObject.name = "Rail";
        }

        private void OnDestroy()
        {
            foreach (var p in new[] { _near, _far })
            {
                if (p == null) continue;
                Draw.Discard(p.Material);
                if (p.Photo != null) { p.Photo.Release(); Draw.Discard(p.Photo); }
            }
        }
    }
}
