using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FeelTheMath.Core
{
    /// <summary>
    /// The room around the learner: floor, walls and a ceiling lit by a row of long lamps that hang at the heights of a
    /// sine wave, cool on the left and warm on the right. The lamps come on one after another when the app starts, a slow
    /// wave of brightness runs through them, and they swell for a moment when a step is completed.
    ///
    /// There are no real-time lights here. What each lamp adds to each point of the room is added up once, at start, and
    /// stored in the mesh, so the whole room is three draw calls.
    /// </summary>
    public sealed class RoomLights : MonoBehaviour
    {
        /// <summary>Half the room's width and depth, and the ceiling's height, metres. The learner can walk 2.5 m to each side and 3 m back.</summary>
        public const float Half = 5f, Ceiling = 3.7f;
        public const int Lamps = 9;
        private const float LampGap = 0.9f, LampHeight = 3.2f, WaveHeight = 0.25f;
        private const float LampBack = -3.6f, LampFront = 3.6f, TubeRadius = 0.028f, GlowWidth = 0.17f;

        private static readonly Color Cool = new Color(0.55f, 0.82f, 1f), Warm = new Color(1f, 0.74f, 0.46f);
        private static readonly Color CoolLight = new Color(0.32f, 0.68f, 1f), WarmLight = new Color(1f, 0.57f, 0.27f);
        private static readonly Color WallPaint = new Color(0.36f, 0.38f, 0.45f), CeilingPaint = new Color(0.32f, 0.36f, 0.45f), FloorPaint = new Color(0.33f, 0.35f, 0.42f);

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
            r.Add("Shell", Shell(), new Material(room));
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

        private void Update()
        {
            _age += Time.deltaTime;
            _pulse = Mathf.Min(1f, _pulse + Time.deltaTime / PulseSeconds);
            float on = Mathf.SmoothStep(0.15f, 1f, _age / StartSeconds);
            float swell = Mathf.Sin(_pulse * Mathf.PI);
            float level = on * (1f + PulseSize * swell * swell);
            if (Mathf.Approximately(level, _level)) return;
            _level = level;
            foreach (var m in _materials) m.SetFloat(LevelId, level);
        }

        private void OnDestroy()
        {
            foreach (var m in _materials) Remove(m);
            foreach (var m in _meshes) Remove(m);
        }

        private static void Remove(Object o)
        {
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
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
        /// that fade with distance squared; adding them up along its length is an integral with an exact answer.
        /// Every lamp is in front of every surface of the room, so no part of a lamp has to be left out.
        /// </summary>
        private static Color LightAt(Vector3 p, Vector3 normal)
        {
            float z1 = LampBack - p.z, z2 = LampFront - p.z;
            var sum = Color.black;
            for (int i = 0; i < Lamps; i++)
            {
                var at = LampAt(i);
                float dx = at.x - p.x, dy = at.y - p.y;
                float side2 = dx * dx + dy * dy + 0.02f;   // the lamp has some thickness, so this is never 0
                float r1 = Mathf.Sqrt(side2 + z1 * z1), r2 = Mathf.Sqrt(side2 + z2 * z2);
                float light = (dx * normal.x + dy * normal.y) * (z2 / r2 - z1 / r1) / side2 + normal.z * (1 / r1 - 1 / r2);
                sum += LightColor(i) * Mathf.Max(0, light);
            }
            return sum;
        }

        // ---------------------------------------------------------------- meshes

        private sealed class Build3D
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();

            public int Point(Vector3 p, Color c, Vector2 uv) { Points.Add(p); Colors.Add(c); Uvs.Add(uv); return Points.Count - 1; }

            public void Quad(int a, int b, int c, int d) => Triangles.AddRange(new[] { a, b, c, a, c, d });

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(Points);
                m.SetColors(Colors);
                m.SetUVs(0, Uvs);
                m.SetTriangles(Triangles, 0);
                m.RecalculateBounds();
                m.UploadMeshData(false);
                return m;
            }
        }

        /// <summary>Floor, ceiling and four walls, each facing inward.</summary>
        private static Mesh Shell()
        {
            var b = new Build3D();
            const float w = 2 * Half;
            // The left-hand corner as seen from inside, then the directions right and up.
            Surface(b, new Vector3(-Half, 0, -Half), Vector3.right * w, Vector3.forward * w, FloorPaint, 0.36f, 1.5f, 0.04f, _ => 1f);
            Surface(b, new Vector3(-Half, Ceiling, Half), Vector3.right * w, Vector3.back * w, CeilingPaint, 0.22f, 0.5f, 0.12f, _ => 1f);
            for (int i = 0; i < 4; i++)
            {
                var turn = Quaternion.Euler(0, 90 * i, 0);
                bool front = i == 0;
                Surface(b, turn * new Vector3(-Half, 0, Half), turn * Vector3.right * w, Vector3.up * Ceiling, WallPaint, 0.42f, 0.4f, 0.04f, p =>
                {
                    // Walls get darker toward the floor. The front one is darkest in the middle, behind the board and the
                    // 3D graph, so thin graph lines stay clear against it.
                    float high = Mathf.SmoothStep(0.3f, 1f, p.y / Ceiling);
                    return front ? high * Mathf.SmoothStep(0.35f, 1f, Mathf.Abs(p.x) / Half) : high;
                });
            }
            return b.ToMesh("Room shell");
        }

        private static void Surface(Build3D b, Vector3 corner, Vector3 right, Vector3 up, Color paint, float exposure, float grid, float ambient, System.Func<Vector3, float> shade)
        {
            const float cell = 0.2f;
            int nx = Mathf.CeilToInt(right.magnitude / cell), ny = Mathf.CeilToInt(up.magnitude / cell);
            var normal = Vector3.Cross(up, right).normalized;
            var base3 = paint.linear;
            int first = b.Points.Count;
            for (int y = 0; y <= ny; y++)
            for (int x = 0; x <= nx; x++)
            {
                float u = (float)x / nx, v = (float)y / ny;
                var p = corner + right * u + up * v;
                var light = LightAt(p, normal) * exposure;
                // Bright spots level off instead of clipping.
                float dim = shade(p);
                var c = new Color(base3.r * (Soft(light.r) + ambient) * dim, base3.g * (Soft(light.g) + ambient) * dim, base3.b * (Soft(light.b) + ambient) * dim, grid);
                b.Point(p, c, new Vector2(u * right.magnitude, v * up.magnitude));
            }
            for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++)
            {
                int a = first + y * (nx + 1) + x;
                b.Quad(a, a + nx + 1, a + nx + 2, a + 1);
            }
        }

        private static float Soft(float light) => light / (1f + light);

        /// <summary>The lamps, with two thin rods each up to the ceiling.</summary>
        private static Mesh Tubes()
        {
            var b = new Build3D();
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
                    Tube(b, new Vector3(at.x, at.y + TubeRadius, z), new Vector3(at.x, Ceiling, z), 0.006f, 4, 1, rod);
                }
            }
            return b.ToMesh("Lamps");
        }

        private static void Tube(Build3D b, Vector3 from, Vector3 to, float radius, int sides, int pieces, Color c)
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
            var b = new Build3D();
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
            mesh.bounds = new Bounds(new Vector3(0, LampHeight, 0), new Vector3(2 * Half, 2, 2 * Half));
            return mesh;
        }
    }
}
