using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectRex
{
    internal sealed class RexMesh
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        public Vector3 origin;
        public Quaternion rotation = Quaternion.identity;
        public bool Empty => vertices.Count == 0;

        Vector3 Point(Vector3 local) => origin + rotation * local;

        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color, Rect? tile = null)
        {
            int index = vertices.Count;
            vertices.Add(Point(a)); vertices.Add(Point(b)); vertices.Add(Point(c)); vertices.Add(Point(d));
            for (int i = 0; i < 4; i++) colors.Add(color);
            Rect rect = tile ?? new Rect(0, 0, 1, 1);
            uv.Add(new Vector2(rect.xMin, rect.yMin)); uv.Add(new Vector2(rect.xMax, rect.yMin));
            uv.Add(new Vector2(rect.xMax, rect.yMax)); uv.Add(new Vector2(rect.xMin, rect.yMax));
            triangles.Add(index); triangles.Add(index + 1); triangles.Add(index + 2);
            triangles.Add(index); triangles.Add(index + 2); triangles.Add(index + 3);
        }

        public void Box(Vector3 center, Vector3 size, Color32 color)
        {
            Vector3 lo = center - size * .5f, hi = center + size * .5f;
            Vector3 a = new Vector3(lo.x, lo.y, lo.z), b = new Vector3(hi.x, lo.y, lo.z);
            Vector3 c = new Vector3(hi.x, lo.y, hi.z), d = new Vector3(lo.x, lo.y, hi.z);
            Vector3 e = new Vector3(lo.x, hi.y, lo.z), f = new Vector3(hi.x, hi.y, lo.z);
            Vector3 g = new Vector3(hi.x, hi.y, hi.z), h = new Vector3(lo.x, hi.y, hi.z);
            Face(b, a, e, f, color); Face(c, b, f, g, color); Face(d, c, g, h, color);
            Face(a, d, h, e, color); Face(e, h, g, f, color); Face(a, b, c, d, color);
        }

        public void Cylinder(Vector3 center, float radius, float height, Color32 color, int sides = 12)
        {
            Vector3 a = center + Vector3.right * radius, up = Vector3.up * height;
            for (int i = 1; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides;
                Vector3 b = center + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
                Face(a, a + up, b + up, b, color);
                if (i > 2)
                {
                    Triangle(center + Vector3.right * radius + up, b + up, a + up, color);
                    Triangle(center + Vector3.right * radius, a, b, color);
                }
                a = b;
            }
        }

        void Triangle(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude < .0000001f) return;
            int index = vertices.Count;
            vertices.Add(Point(a)); vertices.Add(Point(b)); vertices.Add(Point(c));
            for (int i = 0; i < 3; i++) { colors.Add(color); uv.Add(Vector2.zero); }
            triangles.Add(index); triangles.Add(index + 1); triangles.Add(index + 2);
        }

        public void Bar(Vector3 a, Vector3 b, float thickness, Color32 tint)
        {
            Vector3 side = Vector3.Cross(b - a, Vector3.up);
            if (side.sqrMagnitude < .0001f) side = Vector3.right;
            side = side.normalized * thickness * .5f;
            Vector3 up = Vector3.Cross(side, b - a).normalized * thickness * .5f;
            Face(a - side - up, b - side - up, b + side - up, a + side - up, tint);
            Face(a + side + up, b + side + up, b - side + up, a - side + up, tint);
            Face(a - side + up, b - side + up, b - side - up, a - side - up, tint);
            Face(a + side - up, b + side - up, b + side + up, a + side + up, tint);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
