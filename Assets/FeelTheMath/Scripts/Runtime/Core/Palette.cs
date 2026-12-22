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
        public static readonly Color Background = new Color(0.05f, 0.07f, 0.12f);
        public static readonly Color BoardColor = new Color(0.09f, 0.13f, 0.19f);
        public static readonly Color Grid = new Color(0.22f, 0.29f, 0.38f);
        public static readonly Color Axis = new Color(0.75f, 0.8f, 0.88f);
        public static readonly Color Text = new Color(0.93f, 0.95f, 1f);
        public static readonly Color Muted = new Color(0.6f, 0.66f, 0.75f);
        public static readonly Color Curve = new Color(0.33f, 0.78f, 1f);      // the function
        public static readonly Color Slope = new Color(1f, 0.62f, 0.2f);      // derivatives, tangents, speed
        public static readonly Color Area = new Color(0.45f, 0.9f, 0.55f);    // integrals
        public static readonly Color Solid = new Color(0.78f, 0.55f, 1f);     // volumes
        public static readonly Color Highlight = new Color(1f, 0.9f, 0.3f);
        public static readonly Color Button = new Color(0.17f, 0.24f, 0.34f);
        public static readonly Color ButtonHover = new Color(0.25f, 0.42f, 0.6f);
        public static readonly Color ButtonReady = new Color(0.2f, 0.55f, 0.35f);
        public static readonly Color Floor = new Color(0.07f, 0.09f, 0.13f);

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
