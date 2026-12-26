using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FeelTheMath.Core
{
    /// <summary>
    /// The room around the learner: a lecture hall (see <see cref="LectureHall"/>) lit by a row of long ceiling lamps that
    /// hang at the heights of a sine wave, cool on the left and warm on the right. The lamps fade up when the app starts, a
    /// slow wave of brightness runs through them, and they swell for a moment when a step is completed.
    ///
    /// There are no real-time lights here. What each lamp adds to each point of the room is added up once, at start, and
    /// stored in the mesh, so the whole room, with the view outside, is four draw calls.
    /// </summary>
    public sealed class RoomLights : MonoBehaviour
    {
        public const int Lamps = 9;
        private const float LampGap = 1.4f, LampHeight = 4.45f, WaveHeight = 0.3f;
        private const float LampBack = -8.6f, LampFront = 4.5f, TubeRadius = 0.032f, GlowWidth = 0.22f;

        private static readonly Color Cool = new Color(0.55f, 0.82f, 1f), Warm = new Color(1f, 0.74f, 0.46f);
        private static readonly Color CoolLight = new Color(0.32f, 0.68f, 1f), WarmLight = new Color(1f, 0.57f, 0.27f);

        private const float StartSeconds = 2.2f, PulseSeconds = 1.6f, PulseSize = 0.35f;
        private static readonly int LevelId = Shader.PropertyToID("_Level");

        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private float _age, _pulse = 1f, _level = -1f;

        /// <summary>Where lamp i hangs: its height follows one period of a sine wave across the room.</summary>
        public static Vector2 LampAt(int i)
        {
            float x = (i - (Lamps - 1) / 2f) * LampGap;
            return new Vector2(x, LampHeight + WaveHeight * Mathf.Sin(2 * Mathf.PI * x / (LampGap * (Lamps - 1))));
        }

        private static Color LampColor(int i) => Color.Lerp(Cool, Warm, i / (Lamps - 1f)).linear;
        /// <summary>The colour a lamp throws on the room: stronger than the lamp itself looks, as a bright lamp looks nearly white.</summary>
        private static Color LightColor(int i) => Color.Lerp(CoolLight, WarmLight, i / (Lamps - 1f)).linear;

        /// <summary>Builds the room. Returns null when a shader is missing; the caller then draws a plain floor.</summary>
        public static RoomLights Build(Transform stage)
        {
            var room = Resources.Load<Shader>("FeelTheMath/FTM_Room");
            var lamp = Resources.Load<Shader>("FeelTheMath/FTM_Lamp");
            if (room == null || lamp == null)
            {
                Debug.LogWarning("[FeelTheMath] Room shaders missing; using a plain floor.");
                return null;
            }
            var go = new GameObject("Room");
            go.transform.SetParent(stage, false);
            var r = go.AddComponent<RoomLights>();
            r.Add("Hall", LectureHall.Build(), new Material(room));
            var outdoors = Resources.Load<Shader>("FeelTheMath/FTM_Outdoors");
            if (outdoors != null) r.Add("Outdoors", LectureHall.Outdoors(), new Material(outdoors));
            r.Add("Lamps", Tubes(), new Material(lamp));
            var glow = new Material(lamp) { renderQueue = (int)RenderQueue.Transparent - 100 };   // before the text
            glow.SetFloat("_Glow", GlowWidth);
            glow.SetFloat("_DstBlend", (float)BlendMode.One);
            glow.SetFloat("_ZWrite", 0);
            r.Add("Lamp glow", Glow(), glow);
            return r;
        }

        /// <summary>Lets the lamps swell once, for a completed step.</summary>
        public void Pulse() => _pulse = 0f;

        /// <summary>A material for something else in the room that has the lamps' light in its mesh. It brightens and dims with the room.</summary>
        internal Material Borrow()
        {
            var m = new Material(_materials[0].shader);
            if (_level >= 0) m.SetFloat(LevelId, _level);
            _materials.Add(m);
            return m;
        }

        internal void GiveBack(Material m)
        {
            _materials.Remove(m);
            Draw.Discard(m);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            _pulse = Mathf.Min(1f, _pulse + Time.deltaTime / PulseSeconds);
            float on = Mathf.SmoothStep(0.15f, 1f, _age / StartSeconds);
            float swell = Mathf.Sin(_pulse * Mathf.PI);
            float level = on * (1f + PulseSize * swell * swell);
            if (Mathf.Approximately(level, _level)) return;
            _level = level;
            foreach (var m in _materials) if (m.HasProperty(LevelId)) m.SetFloat(LevelId, level);   // the view outside keeps its own light
        }

        private void OnDestroy()
        {
            foreach (var m in _materials) Draw.Discard(m);
            foreach (var m in _meshes) Draw.Discard(m);
        }

        private void Add(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _materials.Add(material);
            _meshes.Add(mesh);
        }

        // ---------------------------------------------------------------- light

        /// <summary>
        /// Light from every lamp at a point of a surface facing <paramref name="normal"/>. A lamp is a line of small lights
        /// that fade with distance squared; adding them up along its length is an integral with an exact answer. Only the
        /// part of a lamp in front of the surface counts. Desks and rows cast no shadows.
        /// </summary>
        internal static Color LightAt(Vector3 p, Vector3 normal)
        {
            var sum = Color.black;
            for (int i = 0; i < Lamps; i++)
            {
                var at = LampAt(i);
                float dx = at.x - p.x, dy = at.y - p.y, side = dx * normal.x + dy * normal.y;
                float z1 = LampBack - p.z, z2 = LampFront - p.z;
                if (normal.z > 1e-4f) z1 = Mathf.Max(z1, -side / normal.z);
                else if (normal.z < -1e-4f) z2 = Mathf.Min(z2, -side / normal.z);
                else if (side <= 0) continue;
                if (z1 >= z2) continue;
                float side2 = dx * dx + dy * dy + 0.02f;   // the lamp has some thickness, so this is never 0
                float r1 = Mathf.Sqrt(side2 + z1 * z1), r2 = Mathf.Sqrt(side2 + z2 * z2);
                float light = side * (z2 / r2 - z1 / r1) / side2 + normal.z * (1 / r1 - 1 / r2);
                sum += LightColor(i) * Mathf.Max(0, light);
            }
            return sum;
        }

        // ---------------------------------------------------------------- lamps

        /// <summary>The lamps, with two thin rods each up to the ceiling.</summary>
        private static Mesh Tubes()
        {
            var b = new MeshBuilder();
            for (int i = 0; i < Lamps; i++)
            {
                var at = LampAt(i);
                var c = Color.Lerp(LampColor(i), Color.white, 0.55f) * 0.9f;
                c.a = i / (Lamps - 1f);
                Tube(b, new Vector3(at.x, at.y, LampBack), new Vector3(at.x, at.y, LampFront), TubeRadius, 8, 12, c);
                var rod = LampColor(i) * 0.05f;
                rod.a = c.a;
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = end * (LampFront - 0.5f);
                    Tube(b, new Vector3(at.x, at.y + TubeRadius, z), new Vector3(at.x, LectureHall.Ceiling, z), 0.006f, 4, 1, rod);
                }
            }
            return b.ToMesh("Lamps");
        }

        private static void Tube(MeshBuilder b, Vector3 from, Vector3 to, float radius, int sides, int pieces, Color c)
        {
            var turn = Quaternion.LookRotation(to - from);
            int first = b.Points.Count;
            for (int k = 0; k <= pieces; k++)
            for (int s = 0; s < sides; s++)
            {
                float angle = 2 * Mathf.PI * s / sides;
                b.Point(Vector3.Lerp(from, to, (float)k / pieces) + turn * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius, c, Vector2.zero);
            }
            for (int k = 0; k < pieces; k++)
            for (int s = 0; s < sides; s++)
            {
                int a = first + k * sides + s, d = first + k * sides + (s + 1) % sides;
                b.Quad(a, a + sides, d + sides, d);
            }
            for (int end = 0; end <= pieces; end += pieces)   // close both ends
            for (int s = 1; s < sides - 1; s++) b.Triangles.AddRange(new[] { first + end * sides, first + end * sides + s, first + end * sides + s + 1 });
        }

        /// <summary>A flat strip along each lamp; the shader widens it toward the eye's left and right.</summary>
        private static Mesh Glow()
        {
            var b = new MeshBuilder();
            const int pieces = 14;
            float from = LampBack - GlowWidth, to = LampFront + GlowWidth;
            for (int i = 0; i < Lamps; i++)
            {
                var at = LampAt(i);
                var c = LampColor(i);
                c.a = i / (Lamps - 1f);
                int first = b.Points.Count;
                for (int k = 0; k <= pieces; k++)
                {
                    float z = k == 0 ? from : k == pieces ? to : Mathf.Lerp(LampBack, LampFront, (k - 1f) / (pieces - 2f));
                    float inside = k == 0 || k == pieces ? 0 : 1;
                    // Three points across, so the brightness peaks on the lamp itself.
                    for (int s = -1; s <= 1; s++) b.Point(new Vector3(at.x, at.y, z), c, new Vector2(s, inside));
                }
                for (int k = 0; k < pieces; k++)
                for (int s = 0; s < 2; s++)
                {
                    int a = first + k * 3 + s;
                    b.Quad(a, a + 3, a + 4, a + 1);
                }
            }
            var mesh = b.ToMesh("Lamp glow");
            mesh.bounds = new Bounds(new Vector3(0, LampHeight, (LampBack + LampFront) / 2), new Vector3(2 * LectureHall.HalfWidth, 2, LampFront - LampBack + 2));
            return mesh;
        }
    }
}
