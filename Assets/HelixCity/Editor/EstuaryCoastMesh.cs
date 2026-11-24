using UnityEditor;
using UnityEngine;

internal static class EstuaryCoastMesh
{
    const int Samples = 128;
    const int Rings = 4;

    public static GameObject Place(Transform parent, Material land, Material stone, Material seabed)
    {
        var vertices = new Vector3[(Samples + 1) * Rings];
        var uv = new Vector2[vertices.Length];
        var strips = new int[Rings - 1][];
        for (int ring = 0; ring < strips.Length; ring++)
            strips[ring] = new int[Samples * 6];
        for (int i = 0; i <= Samples; i++)
        {
            float angle = (i % Samples) * Mathf.PI * 2 / Samples;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float squareEdge = 199.96f / Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
            float reach = Reach(angle, direction.y);
            AddVertex(0, squareEdge, -.045f);
            AddVertex(1, squareEdge + reach * .53f, -.48f);
            AddVertex(2, squareEdge + reach, -2.82f);
            AddVertex(3, squareEdge + reach + 13, -5.2f);
            if (i == Samples) continue;
            for (int ring = 0; ring < strips.Length; ring++)
            {
                int near = ring * (Samples + 1) + i;
                int far = near + Samples + 1;
                int index = i * 6;
                strips[ring][index] = near;
                strips[ring][index + 1] = near + 1;
                strips[ring][index + 2] = far;
                strips[ring][index + 3] = far;
                strips[ring][index + 4] = near + 1;
                strips[ring][index + 5] = far + 1;
            }

            void AddVertex(int ring, float radius, float elevation)
            {
                int index = ring * (Samples + 1) + i;
                vertices[index] = new Vector3(direction.x * radius, elevation, direction.y * radius);
                uv[index] = direction * radius / 16;
            }
        }

        var mesh = new Mesh { name = "Downtown estuary bank", vertices = vertices, uv = uv, subMeshCount = strips.Length };
        for (int ring = 0; ring < strips.Length; ring++)
            mesh.SetTriangles(strips[ring], ring);
        mesh.RecalculateNormals();
        // Share the normals at the duplicated texture seam.
        var normals = mesh.normals;
        for (int ring = 0; ring < Rings; ring++)
        {
            int first = ring * (Samples + 1), last = first + Samples;
            normals[first] = normals[last] = (normals[first] + normals[last]).normalized;
        }
        mesh.normals = normals;
        mesh.RecalculateBounds();

        const string path = "Assets/HelixCity/Art/DowntownEstuaryBank.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing)
        {
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            mesh = existing;
        }
        else AssetDatabase.CreateAsset(mesh, path);

        var coast = new GameObject("Irregular estuary embankment");
        coast.transform.SetParent(parent, false);
        coast.AddComponent<MeshFilter>().sharedMesh = mesh;
        coast.AddComponent<MeshRenderer>().sharedMaterials = new[] { land, stone, seabed };
        coast.AddComponent<MeshCollider>().sharedMesh = mesh;
        coast.AddComponent<HelixCity.SurfaceMetadata>().kind = HelixCity.SurfaceKind.Ground;
        return coast;
    }

    // Mirrored in EstuaryWater.shader so foam follows the generated waterline.
    static float Reach(float angle, float north) => Mathf.Lerp(13, 48, north * .5f + .5f)
        + 10 * Mathf.Sin(3 * angle + .4f) + 5 * Mathf.Sin(7 * angle - .7f);
}
