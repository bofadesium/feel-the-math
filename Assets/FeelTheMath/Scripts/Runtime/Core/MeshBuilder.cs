using System.Collections.Generic;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>Collects coloured triangles and turns them into one mesh, so a whole hall can be one draw call.</summary>
    internal sealed class MeshBuilder
    {
        public readonly List<Vector3> Points = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public readonly List<int> Triangles = new List<int>();

        public int Point(Vector3 p, Color c, Vector2 uv) { Points.Add(p); Colors.Add(c); Uvs.Add(uv); return Points.Count - 1; }

        /// <summary>Corners in clockwise order, seen from the front.</summary>
        public void Quad(int a, int b, int c, int d)
        {
            Triangles.Add(a); Triangles.Add(b); Triangles.Add(c);
            Triangles.Add(a); Triangles.Add(c); Triangles.Add(d);
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (Points.Count > 65535) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(Points);
            m.SetColors(Colors);
            m.SetUVs(0, Uvs);
            m.SetTriangles(Triangles, 0);
            m.RecalculateBounds();
            m.UploadMeshData(false);
            return m;
        }
    }
}
