using System.IO;
using System.Linq;
using HelixCity;
using UnityEditor;
using UnityEngine;

namespace HelixCity.EditorArt
{
    internal static class MetroLandscape
    {
        internal const string Folder = "Assets/HelixCity/Art/Metropolis";
        const int Tiles = 4;
        const int Intervals = 64;
        const float TileSize = MetroPlan.HalfExtent * 2 / Tiles;
        const float Step = TileSize / Intervals;

        public static void Place(Transform parent, Material landscape, Material water, UrbanSubdivision urban)
        {
            Directory.CreateDirectory(Folder);
            for (int z = 0; z < Tiles; z++)
                for (int x = 0; x < Tiles; x++)
                {
                    Vector3 origin = new Vector3(x * TileSize - MetroPlan.HalfExtent, 0, z * TileSize - MetroPlan.HalfExtent);
                    Mesh mesh = Bake(x, z, origin, urban);
                    var renderer = EnvironmentMesh.Instance(parent, mesh, origin, landscape);
                    renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
                    renderer.gameObject.AddComponent<SurfaceMetadata>().kind = SurfaceKind.Ground;
                }
            water.SetTexture("_ShoreMap", BuildShoreMap());
            EditorUtility.SetDirty(water);
        }

        static Mesh Bake(int x, int z, Vector3 origin, UrbanSubdivision urban)
        {
            int stride = Intervals + 1;
            var points = new Vector3[stride * stride];
            var colors = new Color32[points.Length];
            var normals = new Vector3[points.Length];
            var uv = new Vector2[points.Length];
            var indices = new int[Intervals * Intervals * 6];
            int index = 0;
            for (int row = 0; row <= Intervals; row++)
                for (int col = 0; col <= Intervals; col++)
                {
                    int at = row * stride + col;
                    var pos = new Vector2(origin.x + col * Step, origin.z + row * Step);
                    float height = urban.Height(pos);
                    points[at] = new Vector3(col * Step, height, row * Step);
                    uv[at] = pos / 24;
                    colors[at] = GroundTint(pos, height, urban);
                    float dx = urban.Height(pos + Vector2.right * Step) - urban.Height(pos - Vector2.right * Step);
                    float dz = urban.Height(pos + Vector2.up * Step) - urban.Height(pos - Vector2.up * Step);
                    normals[at] = new Vector3(-dx, 2 * Step, -dz).normalized;
                    if (row == Intervals || col == Intervals) continue;
                    indices[index++] = at; indices[index++] = at + stride; indices[index++] = at + 1;
                    indices[index++] = at + 1; indices[index++] = at + stride; indices[index++] = at + stride + 1;
                }
            var mesh = new Mesh { name = $"Mainland heightfield {x}_{z}", vertices = points, uv = uv, colors32 = colors,
                normals = normals, triangles = indices };
            mesh.RecalculateBounds();
            string path = $"{Folder}/Terrain_{x}_{z}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!existing) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        static Color GroundTint(Vector2 p, float h, UrbanSubdivision urban)
        {
            float noise = Mathf.PerlinNoise((p.x + 2000)*.008f, (p.y + 2000)*.008f);
            var park = Color.Lerp(new Color(.19f,.243f,.125f),new Color(.40f,.45f,.24f),noise);
            if (urban.UrbanGround(p,out int district))
            {
                Color zone = district switch
                {
                    1 => new Color(.46f,.39f,.32f),
                    2 => new Color(.43f,.41f,.37f),
                    3 => new Color(.40f,.34f,.29f),
                    4 => new Color(.43f,.46f,.43f),
                    5 => new Color(.50f,.47f,.41f),
                    _ => new Color(.49f,.48f,.43f)
                };
                return zone*(.88f+noise*.22f);
            }
            var sand = Color.Lerp(new Color(.51f,.46f,.34f),new Color(.69f,.61f,.45f),noise);
            var rock = Color.Lerp(new Color(.31f,.32f,.30f),new Color(.52f,.49f,.42f),noise);
            float beach = 1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(-2f,31f,MetroPlan.CoastDistance(p)));
            return Color.Lerp(Color.Lerp(park,rock,Mathf.InverseLerp(65,140,h)), sand, beach);
        }

        static Texture2D BuildShoreMap()
        {
            const int size = 256;
            const string path = Folder + "/Estuary shoreline.png";
            // The terrain, roads and shore mask all use the same deterministic source.
            {
                var texture = new Texture2D(size, size, TextureFormat.RGB24, false, true);
                for (int z = 0; z < size; z++)
                    for (int x = 0; x < size; x++)
                    {
                        var p = new Vector2((x+.5f)/size, (z+.5f)/size)* (MetroPlan.HalfExtent*2) -
                            Vector2.one*MetroPlan.HalfExtent;
                        float coast = MetroPlan.CoastDistance(p);
                        float gradient = Mathf.Clamp01(.5f + coast / 100);
                        texture.SetPixel(x,z,new Color(gradient,gradient,gradient));
                    }
                byte[] image = texture.EncodeToPNG();
                Object.DestroyImmediate(texture);
                if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(image))
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                File.WriteAllBytes(path, image);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.sRGBTexture = false;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
