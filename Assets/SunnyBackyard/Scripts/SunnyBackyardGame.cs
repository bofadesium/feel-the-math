using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using Unity.XR.CoreUtils;

namespace SunnyBackyard
{
    /// <summary>
    /// Builds the Sunny Backyard yard at runtime, owns the sort loop and progress, and drives
    /// all feedback. The existing Feel the Math scene is not touched; this is an additive scene.
    /// </summary>
    public sealed class SunnyBackyardGame : MonoBehaviour
    {
        public static SunnyBackyardGame Instance { get; private set; }

        [Header("QA")]
        [Tooltip("Show a small QA Auto button on the start sign. This is debug tooling, not part of the normal flow.")]
        public bool enableQaButton = true;

        public int CorrectCount => _correct;
        public int TotalItems => SortingRules.Items.Length;
        public bool IsComplete => _finished;
        public bool QaRunning => _qaRoutine != null;
        public int QaFailures => _qaFailures;
        public bool IsReady => _yardRoot != null && _items.Count == TotalItems && _bins.Count == 3 && _layoutValid;

        private Transform _yardRoot;
        private WorldButton3D _qaCenterButton;
        private Transform _rightController;
        private Transform _rightRay;
        private InputAction _leftSelectAction;
        private InputAction _rightSelectAction;
        private float _nextInputLog;
        private bool _qaRayFallbackStarted;
        private readonly List<TrashItem> _items = new();
        private readonly List<TrashBin> _bins = new();
        private TrashBin _recycleBin;
        private TrashBin _landfillBin;
        private TrashBin _compostBin;

        private ProceduralAudio _audio;
        private Light _sunLight;
        private float _sunIntensity;

        private Canvas _boardCanvas;
        private RectTransform _barFill;
        private RectTransform _barBackground;
        private Text _percentText;
        private Text _countText;
        private CanvasGroup _completionGroup;
        private Text _completionTitle;
        private Text _completionCount;
        private GameObject _completionPanel;
        private float _barFillNormalized;
        private float _barAnimFrom;
        private float _barAnimTo;
        private float _barAnimTime;
        private float _barAnimDuration = 0.25f;
        private bool _barAnimating;
        private const float BarMaxWidth = 1600f;

        private int _correct;
        private bool _finished;
        private bool _qaRunning;
        private Coroutine _qaRoutine;
        private int _qaFailures;
        private bool _layoutValid;
        private float _lastWrongFeedback = -10f;
        private readonly Dictionary<string, float> _lastHapticByHand = new();
        private readonly List<GameObject> _transientEffects = new();
        private readonly List<TrashBin> _binsByCategory = new();

        // ------------------------------------------------------------------ lifecycle

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 72;
            QualitySettings.vSyncCount = 0;

            if (!SortingRules.Validate(out var validationError))
            {
                Debug.LogError($"[SunnyBackyard] Invalid item rules: {validationError}");
                enabled = false;
                return;
            }

            BuildYard();
            StartCoroutine(StartupRoutine());
        }

        private IEnumerator StartupRoutine()
        {
            yield return new WaitForSecondsRealtime(0.75f);
            RecenterToHead();
            Debug.Log($"[SunnyBackyard] Ready: {_items.Count} items, {_bins.Count} bins, bundle com.bofadesium.sunnybackyard");
        }

        private void RecenterToHead()
        {
            var head = Camera.main;
            if (_yardRoot == null || head == null) return;
            var forward = Vector3.ProjectOnPlane(head.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            _yardRoot.SetPositionAndRotation(
                new Vector3(head.transform.position.x, 0f, head.transform.position.z),
                Quaternion.LookRotation(forward.normalized, Vector3.up));

            // Keep the QA button at the device's actual eye height, 1.8 m ahead, rather than
            // the design-time 1.5 m world height (which sat ~1 m above a seated/low head).
            if (_qaCenterButton != null)
            {
                var local = _qaCenterButton.transform.localPosition;
                _qaCenterButton.transform.localPosition = new Vector3(local.x, head.transform.position.y, local.z);
            }

            Debug.Log($"[SunnyBackyard] Recentered yard to head {head.transform.position}, yaw {_yardRoot.eulerAngles.y:F0}");
            if (_qaCenterButton != null)
                Debug.Log($"[SunnyBackyard] QA center button at head height {_qaCenterButton.transform.position.y:F2}");
        }

        // ------------------------------------------------------------------ build

        private void BuildYard()
        {
            _yardRoot = new GameObject("Sunny Backyard").transform;

            BuildGround();
            BuildSkyAndLighting();
            BuildBins();
            BuildItems();
            BuildBoard();
            BuildStartSign();
            BuildCompletionButtons();
            EnsureAudio();
            EnsureControllers();

            _layoutValid = ValidateLayout();
            if (!_layoutValid)
                Debug.LogError("[SunnyBackyard] Layout validation failed; see warnings above.");
            UpdateProgressVisuals(force: true);
        }

        private void BuildGround()
        {
            var ground = new GameObject("Ground");
            ground.transform.SetParent(_yardRoot, false);

            var visual = GameObject.CreatePrimitive(PrimitiveType.Plane);
            visual.name = "GroundVisual";
            Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(ground.transform, false);
            visual.transform.localScale = Vector3.one * 2f; // 20 m plane
            visual.GetComponent<Renderer>().sharedMaterial = MakeMaterial("Grass", new Color(0.42f, 0.62f, 0.32f), 0.25f);

            var box = ground.AddComponent<BoxCollider>();
            box.size = new Vector3(20f, 0.2f, 20f);
            box.center = new Vector3(0f, -0.1f, 0f);

            // Patio under the bins.
            var patio = CreatePrimitive("Patio", PrimitiveType.Cube, new Vector3(0f, 0.06f, 3.0f), Quaternion.identity,
                new Vector3(4.4f, 0.12f, 3.1f), MakeMaterial("PatioWood", new Color(0.48f, 0.33f, 0.21f), 0.15f));
            Destroy(patio.GetComponent<BoxCollider>());
            var patioBox = patio.AddComponent<BoxCollider>();
            patioBox.size = new Vector3(4.4f, 0.12f, 3.1f);

            // Fence around the back and sides, leaving the front open.
            for (var i = 0; i < 9; i++)
            {
                var x = Mathf.Lerp(-7.5f, 7.5f, i / 8f);
                CreatePrimitive("FencePost", PrimitiveType.Cylinder, new Vector3(x, 0.55f, -6.4f), Quaternion.identity,
                    new Vector3(0.12f, 1.1f, 0.12f), MakeMaterial("FenceWood", new Color(0.55f, 0.41f, 0.28f), 0.2f), collider: false);
            }
            CreatePrimitive("FenceRail", PrimitiveType.Cube, new Vector3(0f, 0.9f, -6.4f), Quaternion.identity,
                new Vector3(15.5f, 0.12f, 0.12f), MakeMaterial("FenceWood", new Color(0.55f, 0.41f, 0.28f), 0.2f), collider: false);

            // Trees.
            MakeTree(new Vector3(-6.2f, 0f, -4.6f), 1.0f);
            MakeTree(new Vector3(6.4f, 0f, -5.2f), 0.9f);
            MakeTree(new Vector3(7.0f, 0f, 3.0f), 0.8f);

            // Grass tufts and flowers, seeded for reproducibility.
            var rng = new System.Random(20260101);
            for (var i = 0; i < 90; i++)
            {
                var x = (float)(rng.NextDouble() * 16.0 - 8.0);
                var z = (float)(rng.NextDouble() * 16.0 - 8.0);
                if (IsNearBin(x, z, 1.5f) || IsInWalkway(x, z)) continue;
                var tuft = CreatePrimitive("GrassTuft", PrimitiveType.Quad, new Vector3(x, 0.02f, z),
                    Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f), new Vector3(0.22f, 0.35f, 1f),
                    MakeMaterial("GrassTuft", new Color(0.38f, 0.58f, 0.28f), 0f), collider: false);
            }

            for (var i = 0; i < 26; i++)
            {
                var x = (float)(rng.NextDouble() * 15.0 - 7.5);
                var z = (float)(rng.NextDouble() * 14.0 - 7.0);
                if (IsNearBin(x, z, 1.5f) || IsInWalkway(x, z)) continue;
                CreatePrimitive("Stem", PrimitiveType.Cylinder, new Vector3(x, 0.12f, z), Quaternion.identity,
                    new Vector3(0.025f, 0.22f, 0.025f), MakeMaterial("Stem", new Color(0.30f, 0.50f, 0.24f), 0f), collider: false);

                var color = new Color(0.9f, 0.35f, 0.45f, 1f);
                if (i % 3 == 0) color = new Color(0.98f, 0.82f, 0.30f, 1f);
                if (i % 3 == 1) color = new Color(0.75f, 0.45f, 0.90f, 1f);
                CreatePrimitive("Flower", PrimitiveType.Sphere, new Vector3(x, 0.36f, z), Quaternion.identity,
                    Vector3.one * 0.09f, MakeMaterial("Flower", color, 0.2f), collider: false);
            }
        }

        private void MakeTree(Vector3 position, float scale)
        {
            CreatePrimitive("TreeTrunk", PrimitiveType.Cylinder, position + Vector3.up * (0.8f * scale),
                Quaternion.identity, new Vector3(0.22f * scale, 1.6f * scale, 0.22f * scale),
                MakeMaterial("TreeTrunk", new Color(0.36f, 0.24f, 0.15f), 0.2f), collider: false);

            CreatePrimitive("TreeCrown", PrimitiveType.Cylinder, position + Vector3.up * (2.2f * scale), Quaternion.identity,
                            new Vector3(1.6f * scale, 1.8f * scale, 1.6f * scale),
                            MakeMaterial("LeafGreen", new Color(0.28f, 0.52f, 0.25f), 0.2f), collider: false);
                        CreatePrimitive("TreeCrown2", PrimitiveType.Cylinder, position + Vector3.up * (2.9f * scale),
                            Quaternion.Euler(0, 20, 0), new Vector3(1.2f * scale, 1.4f * scale, 1.2f * scale),
                            MakeMaterial("LeafGreen2", new Color(0.34f, 0.60f, 0.30f), 0.2f), collider: false);
        }

        private void BuildSkyAndLighting()
        {
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                sky.SetColor("_SkyTint", new Color(0.72f, 0.86f, 0.96f));
                sky.SetColor("_GroundColor", new Color(0.48f, 0.55f, 0.42f));
                sky.SetFloat("_Exposure", 1.1f);
                RenderSettings.skybox = sky;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.fogColor = new Color(0.82f, 0.88f, 0.90f);

            RenderSettings.ambientMode = 0; // Trilight
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.55f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.22f, 0.18f);

            var lightGo = new GameObject("Sun");
            lightGo.transform.SetParent(_yardRoot, false);
            lightGo.transform.rotation = Quaternion.Euler(35f, -30f, 0f);
            _sunLight = lightGo.AddComponent<Light>();
            _sunLight.type = LightType.Directional;
            _sunLight.color = new Color(1f, 0.93f, 0.80f);
            _sunLight.intensity = 1.2f;
            _sunLight.shadows = LightShadows.Soft;
            _sunLight.shadowStrength = 0.75f;
            _sunIntensity = _sunLight.intensity;
        }

        private void BuildBins()
        {
            AddBin("recycle", new Vector3(-1.15f, 0.12f, 2.95f), TrashCategory.Recycle, "Recycle", "Blue bin");
            AddBin("landfill", new Vector3(0f, 0.12f, 3.45f), TrashCategory.Landfill, "Landfill", "Gray bin");
            AddBin("compost", new Vector3(1.15f, 0.12f, 2.95f), TrashCategory.Compost, "Compost", "Green bin");
        }

        private void AddBin(string id, Vector3 position, TrashCategory category, string label, string subtitle)
        {
            var bin = new GameObject($"Bin_{id}").AddComponent<TrashBin>();
            bin.transform.SetParent(_yardRoot, false);
            bin.transform.SetPositionAndRotation(position, Quaternion.identity);
            bin.Category = category;
            bin.Label = label;
            bin.Color = CategoryColor(category);

            var color = bin.Color;
            var dark = color * 0.62f;

            // Four walls and a bottom; no auto-socket, the drop volume is separate.
            CreatePrimitive("BinWall_L", PrimitiveType.Cube, bin.transform.TransformPoint(new Vector3(-0.33f, 0.55f, 0f)),
                Quaternion.identity, new Vector3(0.06f, 1.1f, 0.72f), MakeMaterial("BinWall", dark, 0.2f));
            CreatePrimitive("BinWall_R", PrimitiveType.Cube, bin.transform.TransformPoint(new Vector3(0.33f, 0.55f, 0f)),
                Quaternion.identity, new Vector3(0.06f, 1.1f, 0.72f), MakeMaterial("BinWall", dark, 0.2f));
            CreatePrimitive("BinWall_Front", PrimitiveType.Cube, bin.transform.TransformPoint(new Vector3(0f, 0.55f, -0.33f)),
                Quaternion.identity, new Vector3(0.6f, 1.1f, 0.06f), MakeMaterial("BinWall", dark, 0.2f));
            CreatePrimitive("BinWall_Back", PrimitiveType.Cube, bin.transform.TransformPoint(new Vector3(0f, 0.55f, 0.33f)),
                Quaternion.identity, new Vector3(0.6f, 1.1f, 0.06f), MakeMaterial("BinWall", dark, 0.2f));
            CreatePrimitive("BinBottom", PrimitiveType.Cube, bin.transform.TransformPoint(new Vector3(0f, 0.03f, 0f)),
                Quaternion.identity, new Vector3(0.72f, 0.06f, 0.72f), MakeMaterial("BinBottom", color * 0.8f, 0.2f));

            var rim = CreatePrimitive("BinRim", PrimitiveType.Cylinder, bin.transform.TransformPoint(new Vector3(0f, 1.1f, 0f)),
                Quaternion.identity, new Vector3(0.78f, 0.06f, 0.78f), MakeMaterial("BinRim", color, 0.4f));
            Destroy(rim.GetComponent<Collider>());

            CreateSign(category, label, subtitle, bin.transform.TransformPoint(new Vector3(0f, 1.95f, 0f)),
                Quaternion.Euler(0f, 180f, 0f));

            if (category == TrashCategory.Recycle) _recycleBin = bin;
            else if (category == TrashCategory.Landfill) _landfillBin = bin;
            else _compostBin = bin;
            _bins.Add(bin);
        }

        private void CreateSign(TrashCategory category, string label, string subtitle, Vector3 position, Quaternion rotation)
        {
            var canvas = CreateWorldCanvas(_yardRoot, $"Sign_{label}", position, rotation, 500, 320, 0.0035f);
            var root = canvas.gameObject.transform as RectTransform;
            AddBackground(root, new Color(0.99f, 0.95f, 0.86f, 1f));

            AddImage(root, "IconBackground", new Vector2(-135f, 0f), new Vector2(150f, 150f), CircleSprite(), CategoryColor(category));
            AddImage(root, "Icon", new Vector2(-135f, 0f), new Vector2(105f, 105f), IconSprite(category), Color.white);

            AddText(root, label, new Vector2(70f, 45f), new Vector2(250f, 100f), 56, new Color(0.20f, 0.14f, 0.10f), TextAnchor.MiddleCenter);
            AddText(root, subtitle, new Vector2(70f, -55f), new Vector2(250f, 70f), 30, new Color(0.36f, 0.26f, 0.18f), TextAnchor.MiddleCenter);
        }

        private static void AddImage(RectTransform parent, string name, Vector2 anchoredPosition, Vector2 size, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
        }

        private void BuildItems()
        {
            var spawn = ItemSpawnPoints();
            for (var i = 0; i < SortingRules.Items.Length; i++)
            {
                var definition = SortingRules.Items[i];
                var go = new GameObject($"Item_{definition.Id}");
                go.transform.SetParent(_yardRoot, false);
                var item = go.AddComponent<TrashItem>();
                var yaw = (float)(new System.Random(1000 + i).NextDouble() * 360.0);
                var position = spawn[i] + Vector3.up * (0.12f + definition.Size.y * 0.5f);
                item.Setup(definition, position, Quaternion.Euler(0f, yaw, 0f));
                _items.Add(item);
                Debug.Log($"[SunnyBackyard] item={definition.Id} category={definition.Category} spawn={position}");
            }
        }

        private static Vector3[] ItemSpawnPoints()
        {
            // 15 positions on three rows. The minimum pair distance is 1.00 m and the
            // nearest item is 2.16 m from every drop center, with no item in the walkway.
            // The order matches SortingRules.Items so the yard is playable without locomotion.
            return new[]
            {
                new Vector3(-2.8f, 0f, -2.4f), // can
                new Vector3(-1.8f, 0f, -2.4f), // glass bottle
                new Vector3(-0.8f, 0f, -2.4f), // newspaper
                new Vector3(0.2f, 0f, -2.4f),  // plastic bottle
                new Vector3(1.2f, 0f, -2.4f),  // cereal box
                new Vector3(2.2f, 0f, -2.4f),  // pizza box
                new Vector3(0.0f, 0f, -3.4f),  // banana peel
                new Vector3(-2.4f, 0f, -0.8f), // coffee grounds
                new Vector3(-1.4f, 0f, -0.8f), // leaves
                new Vector3(1.4f, 0f, -0.8f),  // carrot tops
                new Vector3(2.4f, 0f, -0.8f),  // chip bag
                new Vector3(-2.4f, 0f, 0.8f),  // styrofoam cup
                new Vector3(-1.4f, 0f, 0.8f),  // ceramic mug
                new Vector3(1.4f, 0f, 0.8f),   // napkin
                new Vector3(2.4f, 0f, 0.8f)    // battery
            };
        }

        private void BuildBoard()
        {
            var canvasGo = new GameObject("ProgressBoard");
            canvasGo.transform.SetParent(_yardRoot, false);
            canvasGo.transform.SetPositionAndRotation(new Vector3(0f, 2.9f, 3.55f), Quaternion.Euler(0f, 180f, 0f));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.scaleFactor = 1f;
            _boardCanvas = canvas;

            var root = canvasGo.transform as RectTransform;
            root.sizeDelta = new Vector2(1800f, 1100f);
            root.localScale = Vector3.one * 0.001f;

            AddBackground(root, new Color(0.99f, 0.94f, 0.85f, 1f));
            AddText(root, "SUNNY BACKYARD", new Vector2(0f, 390f), new Vector2(1500f, 110f), 76, new Color(0.20f, 0.14f, 0.10f), TextAnchor.MiddleCenter);
            AddText(root, "Sort the 15 items into the right bins", new Vector2(0f, 280f), new Vector2(1500f, 70f), 36, new Color(0.36f, 0.26f, 0.18f), TextAnchor.MiddleCenter);

            _barBackground = CreateRect(root, "BarBackground", new Vector2(0f, 110f), new Vector2(1600f, 90f));
            var bg = _barBackground.gameObject.AddComponent<Image>();
            bg.sprite = RoundedSprite(0.35f);
            bg.color = new Color(0.84f, 0.78f, 0.67f, 1f);

            _barFill = CreateRect(_barBackground, "BarFill", Vector2.zero, Vector2.zero);
            _barFill.anchorMin = new Vector2(0f, 0f);
            _barFill.anchorMax = new Vector2(0f, 1f);
            _barFill.offsetMin = new Vector2(6f, 6f);
            _barFill.offsetMax = new Vector2(6f, -6f);
            var fill = _barFill.gameObject.AddComponent<Image>();
            fill.sprite = RoundedSprite(0.3f);
            fill.color = new Color(0.30f, 0.64f, 0.38f, 1f);
            _barFill.sizeDelta = new Vector2(0f, 78f);

            _percentText = AddText(root, "0%", new Vector2(840f, 110f), new Vector2(300f, 90f), 48, new Color(0.20f, 0.14f, 0.10f), TextAnchor.MiddleRight);
            _countText = AddText(root, "0/15 sorted", new Vector2(0f, -70f), new Vector2(900f, 80f), 42, new Color(0.30f, 0.22f, 0.16f), TextAnchor.MiddleCenter);

            var completionPanel = CreateRect(root, "CompletionPanel", new Vector2(0f, 120f), new Vector2(1600f, 620f));
            _completionPanel = completionPanel.gameObject;
            _completionPanel.SetActive(false);
            _completionTitle = AddText(completionPanel, "Backyard is sparkling!", new Vector2(0f, 170f), new Vector2(1500f, 110f), 66, new Color(0.20f, 0.14f, 0.10f), TextAnchor.MiddleCenter);
            _completionCount = AddText(completionPanel, "15/15 sorted", new Vector2(0f, 40f), new Vector2(900f, 80f), 44, new Color(0.30f, 0.22f, 0.16f), TextAnchor.MiddleCenter);
        }

        private void BuildStartSign()
        {
            var signPos = new Vector3(-3.2f, 1.45f, 1.35f);
            var face = (Vector3.zero - signPos); face.y = 0f;
            var rotation = Quaternion.LookRotation(face.normalized, Vector3.up);

            var canvasGo = new GameObject("StartSign");
            canvasGo.transform.SetParent(_yardRoot, false);
            canvasGo.transform.SetPositionAndRotation(signPos, rotation);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.scaleFactor = 1f;
            var root = canvasGo.transform as RectTransform;
            root.sizeDelta = new Vector2(900f, 620f);
            root.localScale = Vector3.one * 0.0022f; // ~2.0 m x 1.36 m

            AddBackground(root, new Color(0.99f, 0.95f, 0.86f, 1f));
            AddText(root, "SUNNY BACKYARD", new Vector2(0f, 210f), new Vector2(800f, 100f), 62, new Color(0.20f, 0.14f, 0.10f), TextAnchor.MiddleCenter);
            AddText(root, "Grab the scattered litter with your hands.\nPut it in the bin that belongs to it.\nWrong bin? It bounces back — no fail.", new Vector2(0f, 20f), new Vector2(820f, 300f), 38, new Color(0.30f, 0.22f, 0.16f), TextAnchor.MiddleCenter);
            AddText(root, "5 Recycle  ·  5 Compost  ·  5 Landfill", new Vector2(0f, -220f), new Vector2(820f, 70f), 34, new Color(0.36f, 0.26f, 0.18f), TextAnchor.MiddleCenter);

            MakeButton("Reset", signPos + rotation * new Vector3(0.0f, -0.85f, 0.55f), rotation, new Color(0.55f, 0.50f, 0.44f), ResetGame);
            if (enableQaButton)
            {
                MakeButton("QA Auto (debug)", signPos + rotation * new Vector3(0.0f, -1.35f, 0.55f), rotation, new Color(0.42f, 0.52f, 0.66f), StartQaScenario);

                // QA-only forward-facing button at the default view center, so a center
                // controller-ray tap can start the scripted device pass without aiming.
                _qaCenterButton = MakeButton("QA Auto (debug)", new Vector3(0f, 1.5f, 1.8f), Quaternion.Euler(0f, 180f, 0f),
                    new Color(0.42f, 0.52f, 0.66f), StartQaScenario, new Vector3(0.8f, 0.6f, 0.14f));
                _qaCenterButton.gameObject.name = "Button_QA_Auto_Center";
                Debug.Log("[SunnyBackyard] QA center button enabled at (0, 1.5, 1.8) facing -Z");
            }
        }

        private void BuildCompletionButtons()
        {
            var play = MakeButton("Play Again", new Vector3(-0.5f, 2.15f, 3.1f), Quaternion.Euler(0f, 180f, 0f),
                new Color(0.30f, 0.64f, 0.38f), PlayAgain);
            play.gameObject.SetActive(false);

            var reset = MakeButton("Reset", new Vector3(0.55f, 2.15f, 3.1f), Quaternion.Euler(0f, 180f, 0f),
                new Color(0.55f, 0.50f, 0.44f), ResetGame);
            reset.gameObject.SetActive(false);
        }

        private void EnsureAudio()
        {
            if (FindFirstObjectByType<ProceduralAudio>() == null)
                new GameObject("Audio").AddComponent<ProceduralAudio>().transform.SetParent(transform, false);

            if (FindFirstObjectByType<AudioListener>() == null && Camera.main != null)
                Camera.main.gameObject.AddComponent<AudioListener>();
        }

        private void EnsureControllers()
        {
            if (FindObjectsByType<ControllerHand>(FindObjectsSortMode.None).Length > 0) return;

            var origin = FindFirstObjectByType<XROrigin>();
            Transform trackingSpace = origin != null ? origin.transform : transform;
            if (origin != null)
            {
                var cameraOffset = origin.transform.Find("Camera Offset");
                if (cameraOffset != null) trackingSpace = cameraOffset;
            }

            var actions = CreateInputActions();
            _leftSelectAction = actions.left;
            _rightSelectAction = actions.right;
            _rightSelectAction.performed += OnRightSelectPerformed;
            _rightSelectAction.canceled += OnRightSelectCanceled;
            CreateController("left", XRNode.LeftHand, trackingSpace, actions.left, Color.cyan);
            CreateController("right", XRNode.RightHand, trackingSpace, actions.right, Color.magenta);
            EnsureLocomotion();
            Debug.Log("[SunnyBackyard] Controller interactors ready (direct).");
        }

        private bool _locomotionReady;
        private InputAction _moveAction;
        private InputAction _turnAction;

        private void EnsureLocomotion()
        {
            if (_locomotionReady) return;
            _locomotionReady = true;

            var origin = FindFirstObjectByType<XROrigin>();
            if (origin == null) return;

            if (origin.GetComponent<LocomotionSystem>() == null)
                origin.gameObject.AddComponent<LocomotionSystem>();

            var moveProvider = origin.GetComponent<ActionBasedContinuousMoveProvider>();
            if (moveProvider == null) moveProvider = origin.gameObject.AddComponent<ActionBasedContinuousMoveProvider>();

            var snapProvider = origin.GetComponent<ActionBasedSnapTurnProvider>();
            if (snapProvider == null) snapProvider = origin.gameObject.AddComponent<ActionBasedSnapTurnProvider>();

            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = asset.AddActionMap("Locomotion");
            _moveAction = map.AddAction("Move", InputActionType.Value);
            _moveAction.AddBinding("<XRController>{LeftHand}/thumbstick");
            _turnAction = map.AddAction("Turn", InputActionType.Value);
            _turnAction.AddBinding("<XRController>{RightHand}/thumbstick");
            asset.Enable();

            moveProvider.leftHandMoveAction = new InputActionProperty(_moveAction);
            moveProvider.rightHandMoveAction = new InputActionProperty(_moveAction);
            snapProvider.leftHandSnapTurnAction = new InputActionProperty(_turnAction);
            snapProvider.rightHandSnapTurnAction = new InputActionProperty(_turnAction);

            Debug.Log("[SunnyBackyard] Locomotion providers ready (smooth move + snap turn).");
        }

        private void OnRightSelectPerformed(InputAction.CallbackContext context)
        {
            Debug.Log("[SunnyBackyard] right select action performed");
        }

        private void OnRightSelectCanceled(InputAction.CallbackContext context)
        {
            Debug.Log("[SunnyBackyard] right select action canceled");
        }

        private static (InputAction left, InputAction right) CreateInputActions()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = asset.AddActionMap("Sunny Backyard");
            var left = map.AddAction("LeftSelect", InputActionType.Button);
            left.AddBinding("<XRController>{LeftHand}/triggerPressed");
            var right = map.AddAction("RightSelect", InputActionType.Button);
            right.AddBinding("<XRController>{RightHand}/triggerPressed");
            asset.Enable();
            return (left, right);
        }

        private void CreateController(string name, XRNode node, Transform trackingSpace, InputAction selectAction, Color debugColor)
        {
            var go = new GameObject($"Controller_{name}");
            go.transform.SetParent(trackingSpace, false);

            var sphere = go.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.12f;

            var direct = go.AddComponent<XRDirectInteractor>();
            ConfigureSelect(direct, selectAction);

            // A GameObject can hold only one XRBaseInteractor, so the direct interactor
            // stays on the controller and the ray interactor lives on a child that mirrors
            // the controller pose. The device tap maps to a right-controller trigger press.
            var hasRay = false;
            if (name == "right")
            {
                _rightController = go.transform;
                var rayGo = new GameObject("Controller_Right_Ray");
                // Root-level under the tracking space so XRInteractionManager registers it;
                // a child interactor was not registered (the ray hovered but never selected).
                rayGo.transform.SetParent(trackingSpace, false);
                var ray = rayGo.AddComponent<XRRayInteractor>();
                ray.raycastTriggerInteraction = QueryTriggerInteraction.Collide;
                ray.raycastMask = ~0;
                ray.maxRaycastDistance = 10f;
                ConfigureSelect(ray, selectAction);
                var rayHand = rayGo.AddComponent<ControllerRayHand>();
                rayHand.Source = go.transform;
                _rightRay = rayGo.transform;
                hasRay = true;
                Debug.Log("[SunnyBackyard] controller=right ray interactor ready (direct on controller, ray on child).");
            }

            var hand = go.AddComponent<ControllerHand>();
            hand.Node = node;
            hand.HandName = name;

            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(visual.GetComponent<Collider>());
            visual.name = "ControllerVisual";
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = new Vector3(0.035f, 0.11f, 0.05f);
            visual.GetComponent<Renderer>().sharedMaterial = MakeMaterial("ControllerDebug", debugColor, 0.2f);

            Debug.Log($"[SunnyBackyard] controller={name} node={node} interactors=direct{(hasRay ? "+ray" : "")}");
        }

        private static void ConfigureSelect(XRBaseInputInteractor interactor, InputAction action)
        {
            var reader = interactor.selectInput;
            reader.inputSourceMode = XRInputButtonReader.InputSourceMode.InputAction;
            reader.inputActionPerformed = action;
            interactor.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.StateChange;
        }

        // ------------------------------------------------------------------ interaction

        public void OnItemGrabbed(TrashItem item, string hand)
        {
            _audio?.PlayGrab();
            PlayHaptic(hand, 0.35f, 0.08f, "grab", item.Definition.Id, "");
            Debug.Log($"[SunnyBackyard] grab item={item.Definition.Id} hand={hand}");
        }

        public void OnItemReleased(TrashItem item)
        {
            if (item == null || item.Collected) return;

            var inside = false;
            var bin = FindBinForRelease(item, out inside);
            if (bin != null && inside)
            {
                if (bin.Accepts(item)) AcceptSort(item, bin);
                else RejectWrong(item, bin);
                return;
            }

            // Outside every drop volume: no sort, no rejection. The item falls and stays grabbable.
            _audio?.PlayOutside();
            Debug.Log($"[SunnyBackyard] drop item={item.Definition.Id} result=outside progress={_correct}/{TotalItems}");
        }

        private TrashBin FindBinForRelease(TrashItem item, out bool inside)
        {
            inside = false;
            TrashBin best = null;
            var bestScore = -1f;
            foreach (var candidate in _bins)
            {
                var candidateInside = candidate.IsInsideDrop(item) || candidate.OverlapSeconds(item) >= 0.15f;
                if (candidateInside)
                {
                    inside = true;
                    var score = candidate.IsInsideDrop(item) ? 2f : 1f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = candidate;
                    }
                }
            }
            return best;
        }

        private void AcceptSort(TrashItem item, TrashBin bin)
        {
            _correct++;
            item.PrepareForCollection();
            _audio?.PlayValid(bin);
            PlayHaptic(item.LastHand, 0.6f, 0.06f, "valid", item.Definition.Id, bin.Label);

            _barAnimFrom = _barFillNormalized;
            _barAnimTo = ProgressCalculator.Normalized(_correct);
            _barAnimTime = 0f;
            _barAnimDuration = 0.25f;
            _barAnimating = true;
            UpdateProgressText();
            SpawnScorePopup(bin.transform.TransformPoint(new Vector3(0f, 1.35f, 0f)), bin.Color, "+1");
            bin.Flash(bin.Color, 0.2f);
            StartCoroutine(AnimateIntoBin(item, bin, 0.2f));

            Debug.Log($"[SunnyBackyard] sort item={item.Definition.Id} category={item.Definition.Category} bin={bin.Label} result=correct progress={_correct}/{TotalItems} percent={ProgressCalculator.Percent(_correct)}");

            if (_correct == TotalItems)
                StartCoroutine(CompleteAfterDelay(0.35f));
        }

        private void RejectWrong(TrashItem item, TrashBin bin)
        {
            item.RegisterWrongAttempt();
            var now = Time.unscaledTime;
            var canFeedback = now - _lastWrongFeedback >= 0.4f;
            if (canFeedback)
            {
                _lastWrongFeedback = now;
                _audio?.PlayWrong();
                PlayHaptic(item.LastHand, 0.4f, 0.12f, "wrong", item.Definition.Id, bin.Label);
            }
            else
            {
                Debug.Log($"[SunnyBackyard] wrong cooldown item={item.Definition.Id} bin={bin.Label}");
            }

            item.FlashWrong();
            item.ApplyEject(2.0f, 0.2f);
            SpawnText("Not the right bin", item.transform.position + Vector3.up * 0.9f, new Color(1f, 0.38f, 0.28f), 0.8f, 1.0f);

            if (item.WrongAttempts >= 2)
            {
                var correctBin = BinForCategory(item.Definition.Category);
                if (correctBin != null) StartCoroutine(ShowHint(item, correctBin));
            }

            Debug.Log($"[SunnyBackyard] sort item={item.Definition.Id} category={item.Definition.Category} bin={bin.Label} result=wrong attempts={item.WrongAttempts} progress={_correct}/{TotalItems}");
        }

        private IEnumerator AnimateIntoBin(TrashItem item, TrashBin bin, float duration)
        {
            var start = item.transform.position;
            var target = bin.DropTransform.TransformPoint(new Vector3(0f, 0.35f, 0f));
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                var e = 1f - (1f - Mathf.Clamp01(t)) * (1f - Mathf.Clamp01(t));
                item.transform.SetPositionAndRotation(Vector3.Lerp(start, target, e), Quaternion.Slerp(item.transform.rotation, Quaternion.identity, e));
                yield return null;
            }
            item.transform.SetPositionAndRotation(target, Quaternion.identity);
        }

        private IEnumerator CompleteAfterDelay(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            ShowCompletion();
        }

        private void ShowCompletion()
        {
            if (_finished) return;
            _finished = true;
            if (_completionPanel != null) _completionPanel.SetActive(true);
            if (_completionTitle != null) _completionTitle.gameObject.SetActive(true);
            if (_completionCount != null) _completionCount.gameObject.SetActive(true);

            _audio?.PlayCompletion();
            PlayHaptic("right", 0.3f, 0.10f, "completion", "", "");
            PlayHaptic("left", 0.3f, 0.10f, "completion", "", "");

            foreach (var button in GetComponentsInChildren<WorldButton3D>(true))
                if (button.gameObject.activeSelf == false) button.gameObject.SetActive(true);

            StartCoroutine(CelebrateRoutine());
            Debug.Log($"[SunnyBackyard] complete progress={_correct}/{TotalItems}");
        }

        private IEnumerator CelebrateRoutine()
        {
            if (_sunLight != null)
            {
                _sunLight.intensity = _sunIntensity + 0.55f;
                RenderSettings.ambientIntensity = 1.35f;
            }

            var psGo = new GameObject("CompletionPetals");
            psGo.transform.SetParent(_yardRoot, false);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            if (ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            main.duration = 0.25f;
            main.loop = false;
            main.startLifetime = 1.8f;
            main.startSpeed = 1.6f;
            main.startSize = 0.07f;
            main.startColor = new Color(1f, 0.86f, 0.72f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 70) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 55f;
            shape.radius = 0.9f;
            ps.Play();
            Destroy(psGo, 5f);

            yield return new WaitForSecondsRealtime(3.2f);
            if (_sunLight != null) _sunLight.intensity = _sunIntensity;
            RenderSettings.ambientIntensity = 1f;
        }

        private IEnumerator ShowHint(TrashItem item, TrashBin correctBin)
        {
            var direction = correctBin.transform.position - item.transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) direction = transform.forward;
            var arrow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(arrow.GetComponent<Collider>());
            arrow.name = "HintArrow";
            arrow.transform.SetParent(_yardRoot, false);
            arrow.transform.position = item.transform.position + Vector3.up * 0.95f;
            arrow.transform.rotation = Quaternion.LookRotation(direction.normalized) * Quaternion.Euler(90f, 0f, 0f);
            arrow.transform.localScale = new Vector3(0.045f, 0.55f, 0.045f);
            arrow.GetComponent<Renderer>().sharedMaterial = MakeMaterial("Hint", new Color(1f, 0.78f, 0.20f), 0.2f);

            var label = SpawnText("Hint: " + correctBin.Label, item.transform.position + Vector3.up * 1.35f, new Color(0.85f, 0.55f, 0.05f), 0.6f, 2.0f);
            _transientEffects.Add(arrow);
            _transientEffects.Add(label);

            var t = 0f;
            while (t < 2f)
            {
                t += Time.deltaTime;
                arrow.transform.position = item.transform.position + Vector3.up * (0.95f + Mathf.Sin(t * 5f) * 0.06f);
                yield return null;
            }
            Destroy(arrow);
            Destroy(label);
        }

        // ------------------------------------------------------------------ feedback helpers

        private void PlayHaptic(string hand, float amplitude, float duration, string type, string itemId, string binId)
        {
            var node = hand == "left" ? XRNode.LeftHand : XRNode.RightHand;
            if (!_lastHapticByHand.TryGetValue(hand, out var last)) last = -10f;
            if (Time.unscaledTime - last < 0.25f)
            {
                Debug.Log($"[Haptic] cooldown hand={hand} type={type} item={itemId} bin={binId}");
                return;
            }
            _lastHapticByHand[hand] = Time.unscaledTime;
            Haptics.Pulse(node, hand, amplitude, duration, type, itemId, binId);
        }

        private void SpawnScorePopup(Vector3 worldPosition, Color color, string text)
        {
            SpawnText(text, worldPosition, color, 1.1f, 0.65f);
        }

        private GameObject SpawnText(string label, Vector3 worldPosition, Color color, float worldScale, float duration)
        {
            var canvasGo = new GameObject("FloatingText");
            canvasGo.transform.SetParent(_yardRoot, false);
            canvasGo.transform.SetPositionAndRotation(worldPosition, Quaternion.identity);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.scaleFactor = 1f;
            var canvasGroup = canvasGo.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 1f;

            var root = canvasGo.transform as RectTransform;
            root.sizeDelta = new Vector2(400f, 160f) * worldScale;
            root.localScale = Vector3.one * 0.001f;

            var labelText = new GameObject("Label").AddComponent<Text>();
            labelText.transform.SetParent(canvasGo.transform, false);
            labelText.rectTransform.anchorMin = Vector2.zero;
            labelText.rectTransform.anchorMax = Vector2.one;
            labelText.rectTransform.offsetMin = Vector2.zero;
            labelText.rectTransform.offsetMax = Vector2.zero;
            labelText.text = label;
            labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            labelText.fontSize = Mathf.Clamp(Mathf.RoundToInt(120f * worldScale), 18, 160);
            labelText.color = color;
            labelText.alignment = TextAnchor.MiddleCenter;

            _transientEffects.Add(canvasGo);
            StartCoroutine(FadeAndDestroy(canvasGo, duration, Vector3.up * 0.35f));
            return canvasGo;
        }

        private IEnumerator FadeAndDestroy(GameObject canvasGo, float duration, Vector3 lift)
        {
            var group = canvasGo.GetComponent<CanvasGroup>();
            var start = canvasGo.transform.position;
            var t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                var e = Mathf.Clamp01(t / duration);
                group.alpha = 1f - e;
                canvasGo.transform.position = start + lift * e;
                yield return null;
            }
            if (_transientEffects.Contains(canvasGo)) _transientEffects.Remove(canvasGo);
            Destroy(canvasGo);
        }

        // ------------------------------------------------------------------ progress / reset

        private void Update()
        {
            if (_barFill != null) ApplyBar();
            ProbeQaInput();
        }

        private void ProbeQaInput()
        {
            if (!enableQaButton || Time.unscaledTime < _nextInputLog) return;
            _nextInputLog = Time.unscaledTime + 0.5f;
            var head = Camera.main != null ? Camera.main.transform : null;
            Debug.Log($"[SunnyBackyard] input probe head={(head ? head.position : Vector3.zero)} " +
                      $"right={(_rightController ? _rightController.position : Vector3.zero)} " +
                      $"ray={(_rightRay ? _rightRay.position : Vector3.zero)} " +
                      $"rayForward={(_rightRay ? _rightRay.forward : Vector3.forward)} " +
                      $"rayActive={(_rightRay != null && _rightRay.GetComponent<XRRayInteractor>()?.isActiveAndEnabled == true)} " +
                      $"rightPressed={(_rightSelectAction != null && _rightSelectAction.IsPressed())}");
            if (_rightRay == null) return;
            var ray = new Ray(_rightRay.position, _rightRay.forward);
            if (Physics.Raycast(ray, out var hit, 10f, ~0, QueryTriggerInteraction.Collide))
            {
                Debug.Log($"[SunnyBackyard] QA ray probe hit={hit.collider.gameObject.name} distance={hit.distance:F2}");
                // XR Interaction Toolkit's ray interactor did not select the button in the
                // PICO emulator even though its ray hit it and the trigger action fired.
                // This QA-only fallback uses the same ray, button collider and action so the
                // scripted device pass is not blocked by the interactor registration issue.
                if (_rightSelectAction != null && _rightSelectAction.IsPressed() &&
                    _qaCenterButton != null && hit.collider.gameObject == _qaCenterButton.gameObject &&
                    !_qaRayFallbackStarted)
                {
                    _qaRayFallbackStarted = true;
                    Debug.Log("[SunnyBackyard] QA ray press fallback invoked (ray hit Button_QA_Auto_Center; ray interactor did not select)");
                    StartQaScenario();
                }
            }
            else
            {
                Debug.Log("[SunnyBackyard] QA ray probe missed");
                _qaRayFallbackStarted = false;
            }

            if (!_rightSelectAction.IsPressed())
                _qaRayFallbackStarted = false;
        }

        private void UpdateProgressVisuals(bool force = false)
        {
            if (_barFill == null) return;
            if (!_barAnimating)
            {
                _barAnimFrom = _barFillNormalized;
                _barAnimTo = _barFillNormalized;
            }
            ApplyBar(force);
        }

        private void ApplyBar(bool force = false)
        {
            if (_barFill == null) return;
            if (_barAnimating)
            {
                _barAnimTime += Time.deltaTime;
                var t = Mathf.Clamp01(_barAnimTime / Mathf.Max(0.0001f, _barAnimDuration));
                var e = 1f - (1f - t) * (1f - t);
                _barFillNormalized = Mathf.Lerp(_barAnimFrom, _barAnimTo, e);
                if (t >= 1f) _barAnimating = false;
            }
            _barFill.sizeDelta = new Vector2(ProgressCalculator.BarWidth(_barFillNormalized, BarMaxWidth), 78f);
            if (_percentText != null) _percentText.text = ProgressCalculator.Percent(_correct);
            if (_countText != null) _countText.text = ProgressCalculator.CountText(_correct);
        }

        private void UpdateProgressText()
        {
            if (_percentText != null) _percentText.text = ProgressCalculator.Percent(_correct);
            if (_countText != null) _countText.text = ProgressCalculator.CountText(_correct);
        }

        public void ResetGame()
        {
            foreach (var item in _items) item.ResetItem();
            foreach (var bin in _bins)
            {
                bin.ClearOverlaps();
                bin.ResetVisual();
            }
            _correct = 0;
            _finished = false;
            _barAnimating = false;
            _barAnimFrom = _barAnimTo = 0f;
            _barFillNormalized = 0f;
            _lastWrongFeedback = -10f;
            _lastHapticByHand.Clear();

            if (_completionGroup != null)
            {
                _completionGroup.alpha = 0f;
                _completionGroup.interactable = false;
                _completionGroup.blocksRaycasts = false;
            }
            if (_completionTitle != null) _completionTitle.gameObject.SetActive(false);
            if (_completionCount != null) _completionCount.gameObject.SetActive(false);
            if (_completionPanel != null) _completionPanel.SetActive(false);

            foreach (var button in GetComponentsInChildren<WorldButton3D>(true))
            {
                // The start-sign Reset/QA buttons stay active; only completion buttons hide.
                if (button.transform.position.y > 2.0f && Mathf.Abs(button.transform.position.x) < 1.5f)
                    button.gameObject.SetActive(false);
            }

            foreach (var effect in _transientEffects) Destroy(effect);
            _transientEffects.Clear();

            UpdateProgressVisuals(force: true);
            Debug.Log($"[SunnyBackyard] reset progress=0/{TotalItems}");
        }

        public void PlayAgain() => ResetGame();

        // ------------------------------------------------------------------ QA

        public void StartQaScenario()
        {
            Debug.Log("[SunnyBackyard] StartQaScenario requested");
            if (_qaRunning)
            {
                Debug.LogWarning("[SunnyBackyard] StartQaScenario ignored: scenario already running");
                return;
            }
            _qaRunning = true;
            _qaRoutine = StartCoroutine(QaRoutine());
        }

        private IEnumerator QaRoutine()
        {
            _qaFailures = 0;
            ResetGame();
            yield return new WaitForSecondsRealtime(0.4f);

            // Key edge cases: correct category, wrong bins, and outside drops.
            var wrongCases = new (string ItemId, string WrongBin)[]
            {
                ("pizza_box", "recycle"),
                ("can", "compost"),
                ("styrofoam_cup", "compost"),
                ("battery", "recycle")
            };

            foreach (var (itemId, wrongBinId) in wrongCases)
            {
                var item = _items.FirstOrDefault(i => i.Definition.Id == itemId);
                var wrongBin = _bins.FirstOrDefault(b => string.Equals(b.Label, wrongBinId, StringComparison.OrdinalIgnoreCase));
                if (item == null || wrongBin == null)
                {
                    QaFail($"Missing QA fixture {itemId}/{wrongBinId}");
                    continue;
                }

                item.ResetItem();
                PlaceItemInBin(item, wrongBin);
                var beforeY = item.transform.position.y;
                item.SimulateRelease();

                var velocity = item.Body != null ? item.Body.linearVelocity : Vector3.zero;
                var sideways = new Vector2(velocity.x, velocity.z).magnitude;
                QaAssert(item.Body != null &&
                         velocity.y >= 1.8f - 1e-3f && velocity.y <= 2.2f + 1e-3f &&
                         sideways <= 0.35f,
                    $"wrong-bin {itemId} -> {wrongBinId} ejected upward at vy={velocity.y:F2} m/s, sideways={sideways:F2} m/s (expected 1.8-2.2 m/s up, <=0.35 sideways).");

                yield return new WaitForSecondsRealtime(0.08f);
                QaAssert(item.transform.position.y > beforeY + 0.05f,
                    $"wrong-bin {itemId} -> {wrongBinId} rose {item.transform.position.y - beforeY:F2} m after eject (expected >0.05 m).");

                yield return new WaitForSecondsRealtime(0.72f);
                QaAssert(_correct == 0, $"wrong-bin {itemId} -> {wrongBinId} rejected; progress stayed at 0/15 (actual {_correct}).");
                QaAssert(!item.Collected, $"wrong-bin {itemId} -> {wrongBinId} was not collected after eject (collected={item.Collected}).");
                item.ResetItem();
                yield return new WaitForSecondsRealtime(0.2f);
            }

            // Outside every bin.
            var outsideItem = _items[0];
            outsideItem.ResetItem();
            outsideItem.transform.SetPositionAndRotation(new Vector3(5.0f, 0.25f, -4.0f), Quaternion.identity);
            outsideItem.SimulateRelease();
            yield return new WaitForSecondsRealtime(0.6f);
            QaAssert(_correct == 0, $"outside drop rejected; progress stayed at 0/15 (actual {_correct}/{TotalItems}).");
            QaAssert(!outsideItem.Collected, $"outside drop was not collected (collected={outsideItem.Collected}).");
            outsideItem.ResetItem();

            // Correct run, with a 93.3% checkpoint after 14.
            var rng = new System.Random(4242);
            var order = Enumerable.Range(0, _items.Count).OrderBy(_ => rng.Next()).ToArray();
            for (var i = 0; i < order.Length; i++)
            {
                var item = _items[order[i]];
                var bin = BinForCategory(item.Definition.Category);
                item.ResetItem();
                PlaceItemInBin(item, bin);
                item.SimulateRelease();
                yield return new WaitForSecondsRealtime(0.42f);
                QaAssert(_correct == i + 1, $"correct sort {i + 1}/{order.Length} progress {_correct}");
                if (i == 13)
                {
                    QaAssert(ProgressCalculator.Percent(_correct) == "93.3%", $"after 14 progress was {ProgressCalculator.Percent(_correct)} (expected 93.3%).");
                    QaAssert(!IsComplete, $"game remained incomplete after 14 sorts (IsComplete={IsComplete}, progress {_correct}/{TotalItems}).");
                }
            }
            QaAssert(IsComplete, $"completion not reached (progress {_correct}/{TotalItems})");
            yield return new WaitForSecondsRealtime(1.0f);

            // Reset mid/after completion and replay.
            ResetGame();
            yield return new WaitForSecondsRealtime(0.4f);
            QaAssert(_correct == 0 && !IsComplete, $"reset returned to 0/15 and was not complete (actual {_correct}/{TotalItems}, IsComplete={IsComplete}).");
            QaAssert(_items.Count(i => i.Collected) == 0, $"reset left 0 collected items (actual {_items.Count(i => i.Collected)}).");
            QaAssert(_items.Count == 15, $"reset item count is {_items.Count}");

            // Play Again path: from completion, reset and run clean to 100 again.
            PlayAgain();
            yield return new WaitForSecondsRealtime(0.4f);
            QaAssert(_correct == 0, $"Play Again returned to 0/15 (actual {_correct}/{TotalItems}).");

            var replayOrder = Enumerable.Range(0, _items.Count).OrderBy(_ => rng.Next()).ToArray();
            for (var i = 0; i < replayOrder.Length; i++)
            {
                var item = _items[replayOrder[i]];
                var bin = BinForCategory(item.Definition.Category);
                item.ResetItem();
                PlaceItemInBin(item, bin);
                item.SimulateRelease();
                yield return new WaitForSecondsRealtime(0.3f);
            }
            yield return new WaitForSecondsRealtime(0.6f);
            QaAssert(IsComplete, $"replay did not complete (progress {_correct}/{TotalItems})");
            yield return new WaitForSecondsRealtime(1.0f);

            if (_qaFailures == 0)
                Debug.Log("[QA] PASS Sunny Backyard scenario completed");
            else
                Debug.LogError($"[QA] FAIL Sunny Backyard scenario with {_qaFailures} failure(s)");

            _qaRunning = false;
            _qaRoutine = null;
        }

        private void PlaceItemInBin(TrashItem item, TrashBin bin)
        {
            item.ResetItem();
            var target = bin.DropTransform.TransformPoint(new Vector3(0f, 0.25f, 0f));
            item.transform.SetPositionAndRotation(target, Quaternion.identity);
            if (item.Body != null)
            {
                item.Body.position = target;
                item.Body.linearVelocity = Vector3.zero;
                item.Body.angularVelocity = Vector3.zero;
            }
        }

        private void QaAssert(bool condition, string message)
        {
            if (condition) Debug.Log($"[QA] PASS {message}");
            else
            {
                _qaFailures++;
                Debug.LogError($"[QA] FAIL {message}");
            }
        }

        private void QaFail(string message)
        {
            _qaFailures++;
            Debug.LogError($"[QA] FAIL {message}");
        }

        // ------------------------------------------------------------------ helpers

        private TrashBin BinForCategory(TrashCategory category)
        {
            return category switch
            {
                TrashCategory.Recycle => _recycleBin,
                TrashCategory.Compost => _compostBin,
                _ => _landfillBin
            };
        }

        private bool ValidateLayout()
        {
            var violations = new List<string>();
            var minPair = float.PositiveInfinity;
            var minPairText = string.Empty;

            for (var i = 0; i < _items.Count; i++)
            {
                for (var j = i + 1; j < _items.Count; j++)
                {
                    var distance = Vector3.Distance(_items[i].transform.position, _items[j].transform.position);
                    if (distance < minPair)
                    {
                        minPair = distance;
                        minPairText = $"{_items[i].Definition.Id}/{_items[j].Definition.Id}";
                    }
                    if (distance < 0.8f - 1e-4f)
                        violations.Add($"items {_items[i].Definition.Id}/{_items[j].Definition.Id} are {distance:F2} m apart (min 0.80 m)");
                }
            }

            var minBin = float.PositiveInfinity;
            foreach (var item in _items)
            {
                foreach (var bin in _bins)
                {
                    var distance = Vector2.Distance(
                        new Vector2(item.transform.position.x, item.transform.position.z),
                        new Vector2(bin.DropTransform.position.x, bin.DropTransform.position.z));
                    minBin = Mathf.Min(minBin, distance);
                    if (distance < 1.0f - 1e-4f)
                        violations.Add($"item {item.Definition.Id} is {distance:F2} m from the {bin.Label} drop center (min 1.00 m)");
                }

                if (IsInWalkway(item.transform.position.x, item.transform.position.z))
                    violations.Add($"item {item.Definition.Id} is in the main walkway");
            }

            if (violations.Count > 0)
            {
                foreach (var violation in violations)
                    Debug.LogWarning($"[SunnyBackyard] Layout violation: {violation}");
                return false;
            }

            Debug.Log($"[SunnyBackyard] Layout valid: {minPairText} is closest at {minPair:F2} m, min bin clearance {minBin:F2} m, walkway clear.");
            return true;
        }

        private bool IsNearBin(float x, float z, float radius)
        {
            return Vector2.Distance(new Vector2(x, z), new Vector2(-1.15f, 2.95f)) < radius ||
                   Vector2.Distance(new Vector2(x, z), new Vector2(0f, 3.45f)) < radius ||
                   Vector2.Distance(new Vector2(x, z), new Vector2(1.15f, 2.95f)) < radius;
        }

        private bool IsInWalkway(float x, float z)
        {
            return Mathf.Abs(x) < 0.9f && z > -0.5f && z < 2.6f;
        }

        private static Color CategoryColor(TrashCategory category)
        {
            return category switch
            {
                TrashCategory.Recycle => new Color(0.18f, 0.45f, 0.90f),
                TrashCategory.Compost => new Color(0.22f, 0.55f, 0.28f),
                _ => new Color(0.34f, 0.35f, 0.38f)
            };
        }

        private Material MakeMaterial(string name, Color color, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        private GameObject CreatePrimitive(string name, PrimitiveType type, Vector3 position, Quaternion rotation,
            Vector3 scale, Material material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(_yardRoot, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            if (!collider) Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private static Canvas CreateWorldCanvas(Transform parent, string name, Vector3 position, Quaternion rotation,
            int width, int height, float worldScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.scaleFactor = 1f;
            var root = go.transform as RectTransform;
            root.sizeDelta = new Vector2(width, height);
            root.localScale = Vector3.one * worldScale;
            return canvas;
        }

        private void AddBackground(RectTransform parent, Color color)
        {
            var go = new GameObject("Background");
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.sprite = RoundedSprite(0.18f);
            image.color = color;
        }

        private RectTransform CreateRect(RectTransform parent, string name, Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return rect;
        }

        private Text AddText(RectTransform parent, string text, Vector2 anchoredPosition, Vector2 size, int fontSize,
            Color color, TextAnchor anchor)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            var component = go.AddComponent<Text>();
            component.text = text;
            component.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            component.fontSize = fontSize;
            component.color = color;
            component.alignment = anchor;
            component.horizontalOverflow = HorizontalWrapMode.Overflow;
            component.verticalOverflow = VerticalWrapMode.Overflow;
            return component;
        }

        private WorldButton3D MakeButton(string label, Vector3 worldPosition, Quaternion rotation, Color color, UnityAction onClick)
            => MakeButton(label, worldPosition, rotation, color, onClick, new Vector3(0.55f, 0.24f, 0.14f));

        private WorldButton3D MakeButton(string label, Vector3 worldPosition, Quaternion rotation, Color color, UnityAction onClick, Vector3 size)
        {
            var go = new GameObject($"Button_{label}");
            go.transform.SetParent(_yardRoot, false);
            go.transform.SetPositionAndRotation(worldPosition, rotation);
            go.transform.localScale = Vector3.one;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            var visual = CreatePrimitive("ButtonFace", PrimitiveType.Cube, Vector3.zero, Quaternion.identity,
                new Vector3(size.x, size.y, 0.10f), MakeMaterial("ButtonColor", color, 0.3f), collider: false);
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = Vector3.zero;
            var button = go.AddComponent<WorldButton3D>();
            button.Label = label;
            button.NormalColor = color;
            button.OnClick = onClick;
            return button;
        }

        private static Sprite RoundedSprite(float cornerRadius)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            var radius = (int)(size * cornerRadius);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = Mathf.Abs(x - (size - 1) / 2f);
                var dy = Mathf.Abs(y - (size - 1) / 2f);
                var inside = dx <= size / 2f && dy <= size / 2f;
                if (inside && dx > size / 2f - radius && dy > size / 2f - radius)
                {
                    var cx = size / 2f - radius;
                    var cy = size / 2f - radius;
                    var cornerDx = dx - cx;
                    var cornerDy = dy - cy;
                    inside = cornerDx * cornerDx + cornerDy * cornerDy <= radius * radius;
                }
                pixels[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CircleSprite()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            var center = (size - 1) / 2f;
            var radius = size / 2f - 2f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = x - center;
                var dy = y - center;
                var inside = dx * dx + dy * dy <= radius * radius;
                pixels[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite IconSprite(TrashCategory category)
        {
            var sprite = category switch
            {
                TrashCategory.Recycle => RecycleSprite(),
                TrashCategory.Compost => LeafSprite(),
                _ => TrashCanSprite()
            };
            return sprite;
        }

        private static Sprite RecycleSprite()
        {
            var texture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            var pixels = new Color32[128 * 128];
            FillTriangle(pixels, 128, 44, 30, 20, 92, 74, 58, Color.white);
            FillTriangle(pixels, 128, 84, 30, 108, 74, 62, 64, Color.white);
            FillTriangle(pixels, 128, 84, 98, 62, 74, 36, 64, Color.white);
            FillCircle(pixels, 128, 64, 64, 18, Color.white);
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 128);
        }

        private static Sprite TrashCanSprite()
        {
            var texture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            var pixels = new Color32[128 * 128];
            FillRect(pixels, 128, 44, 44, 42, 42, Color.white);
            FillRect(pixels, 128, 34, 54, 42, 12, Color.white);
            DrawLine(pixels, 128, 64, 30, 64, 30, Color.white);
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 128);
        }

        private static Sprite LeafSprite()
        {
            var texture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            var pixels = new Color32[128 * 128];
            FillEllipse(pixels, 128, 64, 68, 38, 22, Color.white);
            DrawLine(pixels, 128, 86, 92, 108, 116, Color.white);
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 128);
        }

        private static void FillRect(Color32[] pixels, int size, int x, int y, int w, int h, Color color)
        {
            for (var yy = y; yy < y + h; yy++)
            for (var xx = x; xx < x + w; xx++)
                if (xx >= 0 && yy >= 0 && xx < size && yy < size)
                    pixels[yy * size + xx] = color;
        }

        private static void FillCircle(Color32[] pixels, int size, int cx, int cy, int r, Color color)
        {
            for (var y = cy - r; y <= cy + r; y++)
            for (var x = cx - r; x <= cx + r; x++)
                if (x >= 0 && y >= 0 && x < size && y < size && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                    pixels[y * size + x] = color;
        }

        private static void FillEllipse(Color32[] pixels, int size, int cx, int cy, int rx, int ry, Color color)
        {
            for (var y = cy - ry; y <= cy + ry; y++)
            for (var x = cx - rx; x <= cx + rx; x++)
                if (x >= 0 && y >= 0 && x < size && y < size)
                {
                    var dx = (x - cx) / (float)rx;
                    var dy = (y - cy) / (float)ry;
                    if (dx * dx + dy * dy <= 1f) pixels[y * size + x] = color;
                }
        }

        private static void FillTriangle(Color32[] pixels, int size, int x1, int y1, int x2, int y2, int x3, int y3, Color color)
        {
            var minX = Mathf.Max(0, Mathf.Min(x1, Mathf.Min(x2, x3)));
            var maxX = Mathf.Min(size - 1, Mathf.Max(x1, Mathf.Max(x2, x3)));
            var minY = Mathf.Max(0, Mathf.Min(y1, Mathf.Min(y2, y3)));
            var maxY = Mathf.Min(size - 1, Mathf.Max(y1, Mathf.Max(y2, y3)));
            for (var y = minY; y <= maxY; y++)
            for (var x = minX; x <= maxX; x++)
            {
                var a = Edge(x, y, x1, y1, x2, y2);
                var b = Edge(x, y, x2, y2, x3, y3);
                var c = Edge(x, y, x3, y3, x1, y1);
                if ((a >= 0 && b >= 0 && c >= 0) || (a <= 0 && b <= 0 && c <= 0))
                    pixels[y * size + x] = color;
            }
        }

        private static int Edge(int x, int y, int x1, int y1, int x2, int y2)
        {
            return (x2 - x1) * (y - y1) - (y2 - y1) * (x - x1);
        }

        private static void DrawLine(Color32[] pixels, int size, int x0, int y0, int x1, int y1, Color color)
        {
            var dx = Mathf.Abs(x1 - x0);
            var dy = Mathf.Abs(y1 - y0);
            var sx = x0 < x1 ? 1 : -1;
            var sy = y0 < y1 ? 1 : -1;
            var err = dx - dy;
            while (true)
            {
                if (x0 >= 0 && y0 >= 0 && x0 < size && y0 < size) pixels[y0 * size + x0] = color;
                if (x0 == x1 && y0 == y1) break;
                var e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }
    }
}