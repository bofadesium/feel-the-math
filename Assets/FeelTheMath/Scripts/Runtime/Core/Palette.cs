using System.Collections.Generic;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// Colours and materials. Base materials live in Resources/FeelTheMath (made by the editor setup so the URP
    /// shaders are included in builds); coloured copies are cached here.
    /// </summary>
    public sealed class Palette
    {
        public static readonly Color Background = new Color(0.045f, 0.08f, 0.07f);
        public static readonly Color BoardColor = new Color(0.09f, 0.18f, 0.14f);   // chalkboard green
        public static readonly Color Grid = new Color(0.25f, 0.37f, 0.32f);
        public static readonly Color Axis = new Color(0.75f, 0.8f, 0.88f);
        public static readonly Color Text = new Color(0.93f, 0.95f, 1f);
        public static readonly Color Muted = new Color(0.64f, 0.73f, 0.70f);
        public static readonly Color Curve = new Color(0.33f, 0.78f, 1f);      // the function
        public static readonly Color Slope = new Color(1f, 0.62f, 0.2f);      // derivatives, tangents, speed
        public static readonly Color Area = new Color(0.45f, 0.9f, 0.55f);    // integrals
        public static readonly Color Solid = new Color(0.78f, 0.55f, 1f);     // volumes
        public static readonly Color Highlight = new Color(1f, 0.9f, 0.3f);
        public static readonly Color Button = new Color(0.17f, 0.31f, 0.28f);
        public static readonly Color ButtonHover = new Color(0.25f, 0.47f, 0.56f);
        public static readonly Color ButtonReady = new Color(0.2f, 0.6f, 0.33f);
        public static readonly Color Floor = new Color(0.07f, 0.12f, 0.10f);
        public static readonly Color Chalk = new Color(0.96f, 0.95f, 0.91f);
        public static readonly Color Wood = new Color(0.46f, 0.32f, 0.21f);

        private readonly Material _unlit, _lit;
        private readonly Dictionary<(Color, bool), Material> _cache = new Dictionary<(Color, bool), Material>();
        public Font Font { get; }
        /// <summary>Text material that respects depth, so text never shows through a solid object in front of it.</summary>
        public Material TextMaterial { get; }

        public Palette()
        {
            _unlit = Load("FeelTheMath/FTM_Unlit", "Universal Render Pipeline/Unlit", "Unlit/Color");
            _lit = Load("FeelTheMath/FTM_Lit", "Universal Render Pipeline/Lit", "Standard");
            Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var textShader = Resources.Load<Shader>("FeelTheMath/FTM_Text");
            if (textShader == null)
            {
                Debug.LogWarning("[FeelTheMath] Text shader missing; text will show through objects.");
                TextMaterial = Font.material;
                return;
            }
            TextMaterial = new Material(textShader) { mainTexture = Font.material.mainTexture };
            // Unity replaces the font's texture when it needs room for more letters.
            Font.textureRebuilt += font =>
            {
                if (font == Font && TextMaterial != null) TextMaterial.mainTexture = font.material.mainTexture;
            };
        }

        private static Material Load(string resource, string shader, string fallbackShader)
        {
            var m = Resources.Load<Material>(resource);
            if (m != null) return m;
            var s = Shader.Find(shader) ?? Shader.Find(fallbackShader);
            Debug.LogWarning($"[FeelTheMath] Material {resource} missing; using shader {(s ? s.name : "none")}. Run Feel the Math > Set Up Project.");
            return new Material(s);
        }

        /// <summary>Flat colour, no lighting: lines, text backing, graphs.</summary>
        public Material Unlit(Color c) => Get(c, false);

        /// <summary>Shaded colour: blocks and solids.</summary>
        public Material Lit(Color c) => Get(c, true);

        private Texture2D _slate;
        private Material _chalkboard;

        /// <summary>Chalkboard: <see cref="BoardColor"/> with the faint smears a wiped board keeps.</summary>
        public Material Chalkboard
        {
            get
            {
                if (_chalkboard != null) return _chalkboard;
                _chalkboard = new Material(_unlit);
                if (_chalkboard.HasProperty("_BaseColor")) _chalkboard.SetColor("_BaseColor", Color.white);
                if (_chalkboard.HasProperty("_BaseMap")) _chalkboard.SetTexture("_BaseMap", Slate);
                return _chalkboard;
            }
        }

        /// <summary>The picture on a clean board. Its colour stays close to <see cref="BoardColor"/>, so writing keeps its contrast.</summary>
        public Texture2D Slate
        {
            get
            {
                if (_slate != null) return _slate;
                const int w = 384, h = 256;
                var pixels = new Color32[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w, v = (float)y / h;
                    // Long smears, slightly slanted the way an arm wipes, over soft clouds of dust.
                    float cloud = Mathf.PerlinNoise(u * 3.1f + 7, v * 2.3f + 3) - 0.5f;
                    float smear = Mathf.PerlinNoise(u * 2.2f + v * 1.5f + 20, v * 21f - u * 5f + 40) - 0.5f;
                    float fine = Mathf.PerlinNoise(u * 9f + 60, v * 70f - u * 16f + 80) - 0.5f;
                    float edge = Mathf.Min(Mathf.Min(u, 1 - u) * 1.5f, Mathf.Min(v, 1 - v));
                    float dust = 0.030f * cloud + 0.032f * smear + 0.014f * fine - 0.02f * Mathf.SmoothStep(1, 0, edge / 0.12f);
                    pixels[y * w + x] = new Color(BoardColor.r + dust, BoardColor.g + dust, BoardColor.b + dust, 1);
                }
                _slate = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Slate", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
                _slate.SetPixels32(pixels);
                _slate.Apply(true, true);
                return _slate;
            }
        }

        private Material Get(Color c, bool lit)
        {
            if (_cache.TryGetValue((c, lit), out var m)) return m;
            m = new Material(lit ? _lit : _unlit);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (lit && m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
            _cache[(c, lit)] = m;
            return m;
        }
    }
}
