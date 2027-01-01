using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// Comfort effects stuck to the learner's head, for steps that move the player (the slope ride):
    /// <list type="bullet">
    /// <item>a <b>tunnel</b>: the edges of the view darken while you move, which reduces motion sickness, because
    /// most of the "I'm moving" signal that upsets the stomach comes from the edges of vision;</item>
    /// <item>a <b>fade</b> to black, to hide jumps from one place to another.</item>
    /// </list>
    /// Uses the built-in Sprites/Default shader (always included in builds) for soft transparent edges.
    /// </summary>
    public sealed class ComfortView
    {
        private const int Segments = 48;
        private const float TunnelDistance = 0.3f, FadeDistance = 0.25f;
        // Ring radii at the tunnel's distance: clear centre, soft edge, then solid out past the edge of view.
        private const float ClearWhenOff = 0.62f, ClearWhenFull = 0.25f, SoftEdge = 0.1f, Outer = 2f;

        private readonly GameObject _root, _tunnel;
        private readonly Mesh _mesh;
        private readonly Vector3[] _vertices = new Vector3[Segments * 3];
        private readonly Material _tunnelMaterial, _fadeMaterial;
        private readonly GameObject _fade;

        public ComfortView(Transform head)
        {
            var shader = Shader.Find("Sprites/Default");
            _root = new GameObject("ComfortView");
            _root.transform.SetParent(head, false);

            // Tunnel: three rings of vertices, clear inside, black from the soft edge outwards.
            _tunnel = new GameObject("Tunnel");
            _tunnel.transform.SetParent(_root.transform, false);
            _tunnel.transform.localPosition = new Vector3(0, 0, TunnelDistance);
            _mesh = new Mesh { name = "Tunnel" };
            var colors = new Color[Segments * 3];
            var triangles = new int[Segments * 12];
            for (int i = 0; i < Segments; i++)
            {
                colors[i] = new Color(0, 0, 0, 0);
                colors[Segments + i] = Color.black;
                colors[2 * Segments + i] = Color.black;
                int next = (i + 1) % Segments, t = i * 12;
                for (int ring = 0; ring < 2; ring++, t += 6)
                {
                    int a = ring * Segments + i, b = ring * Segments + next, c = a + Segments, d = b + Segments;
                    triangles[t] = a; triangles[t + 1] = c; triangles[t + 2] = b;
                    triangles[t + 3] = b; triangles[t + 4] = c; triangles[t + 5] = d;
                }
            }
            SetRings(ClearWhenOff);
            _mesh.colors = colors;
            _mesh.triangles = triangles;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10);   // never culled
            _tunnel.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _tunnelMaterial = new Material(shader) { renderQueue = 4000 };
            var tr = _tunnel.AddComponent<MeshRenderer>();
            tr.sharedMaterial = _tunnelMaterial;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Fade: one black square right in front of the eyes.
            _fade = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Draw.Discard(_fade.GetComponent<Collider>());
            _fade.name = "Fade";
            _fade.transform.SetParent(_root.transform, false);
            _fade.transform.localPosition = new Vector3(0, 0, FadeDistance);
            _fade.transform.localScale = Vector3.one * 3f;
            _fadeMaterial = new Material(shader) { renderQueue = 4001 };
            var fr = _fade.GetComponent<MeshRenderer>();
            fr.sharedMaterial = _fadeMaterial;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            SetTunnel(0);
            SetFade(0);
        }

        /// <summary>0 = no tunnel; 1 = strongest (about an 80 degree clear circle in the middle).</summary>
        public void SetTunnel(float strength)
        {
            strength = PhoneMode.On ? 0 : Mathf.Clamp01(strength);   // a phone is a small window already: nothing moves at the edges of your eyes
            _tunnel.SetActive(strength > 0.01f);
            if (strength > 0.01f) SetRings(Mathf.Lerp(ClearWhenOff, ClearWhenFull, strength));
        }

        /// <summary>0 = see everything; 1 = black.</summary>
        public void SetFade(float amount)
        {
            amount = Mathf.Clamp01(amount);
            _fade.SetActive(amount > 0.001f);
            _fadeMaterial.color = new Color(0, 0, 0, amount);
        }

        public void Destroy()
        {
            Draw.Discard(_root);
            Draw.Discard(_mesh);
            Draw.Discard(_tunnelMaterial);
            Draw.Discard(_fadeMaterial);
        }

        private void SetRings(float clear)
        {
            float[] radii = { clear, clear + SoftEdge, Outer };
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < Segments; i++)
                {
                    float a = i * Mathf.PI * 2 / Segments;
                    _vertices[ring * Segments + i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radii[ring];
                }
            _mesh.vertices = _vertices;
        }
    }
}
