using System.IO;
using UnityEditor;
using UnityEngine;

internal static class UrbanMaterialTiles
{
    const int Resolution = 128;
    const string DirectoryPath = "Assets/HelixCity/Art/UrbanTiles";

    public static void Apply(Material material, string name, Vector2 metres, float smoothness)
    {
        Directory.CreateDirectory(DirectoryPath);
        string albedoPath = $"{DirectoryPath}/{name}.png";
        string normalPath = $"{DirectoryPath}/{name}-normal.png";
        if (!File.Exists(albedoPath) || !File.Exists(normalPath))
            Generate(name, albedoPath, normalPath);

        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.SetVector("_TileMeters", new Vector4(metres.x, metres.y, 0, 0));
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
    }

    public static void ApplyScanned(Material material, string name, Vector2 metres)
    {
        string prefix = $"Assets/HelixCity/Art/ThirdParty/PolyHaven/{name}";
        material.SetTexture("_BaseMap", LoadScan(prefix + "_diffuse.jpg", TextureImporterType.Default, true));
        material.SetTexture("_BumpMap", LoadScan(prefix + "_nor_gl.jpg", TextureImporterType.NormalMap, false));
        material.SetTexture("_SurfaceMap", LoadScan(prefix + "_arm.jpg", TextureImporterType.Default, false));
        material.SetVector("_TileMeters", new Vector4(metres.x, metres.y, 0, 0));
        material.SetFloat("_ScannedSurface", 1);
        material.EnableKeyword("_HELIX_SCANNED_SURFACE");
        EditorUtility.SetDirty(material);
    }

    static Texture2D LoadScan(string path, TextureImporterType type, bool sRGB)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) throw new FileNotFoundException("Missing locally imported CC0 texture", path);
        if (importer.textureType != type || importer.sRGBTexture != sRGB || importer.anisoLevel != 2
            || importer.maxTextureSize != 1024)
        {
            importer.textureType = type;
            importer.sRGBTexture = sRGB;
            importer.anisoLevel = 2;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void Generate(string name, string albedoPath, string normalPath)
    {
        var albedo = new Texture2D(Resolution, Resolution, TextureFormat.RGB24, false);
        var height = new float[Resolution * Resolution];
        var random = new System.Random(8421);
        for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
            {
                float u = x / (float)Resolution, v = y / (float)Resolution;
                float grain = (float)random.NextDouble();
                float stain = .5f + .24f * Mathf.Sin(2 * Mathf.PI * (u + 2 * v))
                    + .17f * Mathf.Cos(2 * Mathf.PI * (3 * u - v));
                float mortar = 0;
                if (name == "Brick")
                {
                    int row = y / 16;
                    int column = (x + (row % 2) * 16) % 32;
                    mortar = column < 2 || y % 16 < 2 ? 1 : 0;
                    stain += .15f * Mathf.Sin((row * 17 + (x + (row % 2) * 16) / 32 % 4) * 7);
                }
                if (name == "Paving")
                    mortar = x % 32 == 0 || y % 32 == 0 ? .65f : 0;

                float contrast = name == "Asphalt" ? .35f : .18f;
                float value = .85f + (grain - .5f) * contrast + (stain - .5f) * .18f - mortar * .24f;
                albedo.SetPixel(x, y, new Color(value, value, value));
                height[y * Resolution + x] = grain * .19f - mortar * .78f + stain * .15f;
            }

        var normal = new Texture2D(Resolution, Resolution, TextureFormat.RGB24, false, true);
        float Sample(int x, int y) => height[((y + Resolution) % Resolution) * Resolution + (x + Resolution) % Resolution];
        for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
            {
                var n = new Vector3((Sample(x - 1, y) - Sample(x + 1, y)) * .42f,
                    (Sample(x, y - 1) - Sample(x, y + 1)) * .42f, 1).normalized;
                normal.SetPixel(x, y, new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f));
            }
        File.WriteAllBytes(albedoPath, albedo.EncodeToPNG());
        File.WriteAllBytes(normalPath, normal.EncodeToPNG());
        Object.DestroyImmediate(albedo);
        Object.DestroyImmediate(normal);
        Import(albedoPath, TextureImporterType.Default);
        Import(normalPath, TextureImporterType.NormalMap);
    }

    static void Import(string path, TextureImporterType type)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = type;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.anisoLevel = 2;
        importer.SaveAndReimport();
    }
}
