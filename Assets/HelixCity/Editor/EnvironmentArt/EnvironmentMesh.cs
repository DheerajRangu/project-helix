using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HelixCity.EditorArt
{
    internal sealed class EnvironmentMesh
    {
        public const string Folder = "Assets/HelixCity/Art/EnvironmentKit";
        readonly List<Vector3> vertices = new();
        readonly List<Vector2> uv = new();
        readonly List<int>[] surfaces;

        public EnvironmentMesh(int slots)
        {
            surfaces = new List<int>[slots];
            for (int slot = 0; slot < slots; slot++) surfaces[slot] = new List<int>();
        }

        public void Face(int slot, Vector3 outward, params Vector3[] points)
        {
            var horizontal = Vector3.Cross(Vector3.up, outward);
            if (horizontal.sqrMagnitude < .01f) horizontal = Vector3.right;
            horizontal.Normalize();
            var vertical = Vector3.Cross(outward.normalized, horizontal);
            var coordinates = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++)
                coordinates[i] = new Vector2(Vector3.Dot(points[i], horizontal), Vector3.Dot(points[i], vertical));
            Face(slot, outward, points, coordinates);
        }

        public void Face(int slot, Vector3 outward, Vector3[] points, Vector2[] coordinates)
        {
            int start = vertices.Count;
            vertices.AddRange(points);
            uv.AddRange(coordinates);
            bool reverse = Vector3.Dot(Vector3.Cross(points[1] - points[0], points[2] - points[0]), outward) < 0;
            for (int i = 1; i < points.Length - 1; i++)
            {
                surfaces[slot].Add(start);
                surfaces[slot].Add(start + (reverse ? i + 1 : i));
                surfaces[slot].Add(start + (reverse ? i : i + 1));
            }
        }

        public void Extrude(int slot, Vector2[] section, float front, float back)
        {
            var a = new Vector3[section.Length];
            var b = new Vector3[section.Length];
            Vector2 center = Vector2.zero;
            for (int i = 0; i < section.Length; i++)
            {
                center += section[i] / section.Length;
                a[i] = new Vector3(section[i].x, section[i].y, front);
                b[i] = new Vector3(section[i].x, section[i].y, back);
            }
            Face(slot, Vector3.back, a);
            Face(slot, Vector3.forward, b);
            for (int i = 0; i < section.Length; i++)
            {
                int next = (i + 1) % section.Length;
                Vector2 outward = (section[i] + section[next]) / 2 - center;
                Face(slot, outward, a[i], a[next], b[next], b[i]);
            }
        }

        public void FrameBar(int slot, float x, float y, float width, float height, float front, float back)
        {
            float l = x - width / 2, r = x + width / 2, b = y - height / 2, t = y + height / 2;
            float cut = Mathf.Min(width, height, .10f) * .17f;
            Extrude(slot, new[] { new Vector2(l + cut,b), new Vector2(r - cut,b), new Vector2(r,b + cut),
                new Vector2(r,t - cut), new Vector2(r - cut,t), new Vector2(l + cut,t),
                new Vector2(l,t - cut), new Vector2(l,b + cut) }, front, back);
        }

        public void Branch(int slot, Vector3 from, Vector3 to, float baseRadius, float tipRadius, int sides)
        {
            Vector3 axis = (to - from).normalized;
            Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .85f ? Vector3.forward : Vector3.up).normalized;
            Vector3 v = Vector3.Cross(axis, u);
            for (int i = 0; i < sides; i++)
            {
                Vector3 Radial(int corner)
                {
                    float phase = corner * (Mathf.PI * 2 / sides);
                    return u * Mathf.Cos(phase) + v * Mathf.Sin(phase);
                }
                Vector3 first = Radial(i), second = Radial(i + 1);
                Face(slot, first + second, from + first * baseRadius, from + second * baseRadius,
                    to + second * tipRadius, to + first * tipRadius);
            }
        }

        public Mesh Save(string name, string folder = Folder)
        {
            Directory.CreateDirectory(folder);
            var mesh = new Mesh { name = name, subMeshCount = surfaces.Length };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            for (int slot = 0; slot < surfaces.Length; slot++) mesh.SetTriangles(surfaces[slot], slot);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            string path = $"{folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!existing)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        public static MeshRenderer Instance(Transform parent, Mesh mesh, Vector3 position, params Material[] materials)
        {
            var obj = new GameObject(mesh.name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            return renderer;
        }
    }
}
