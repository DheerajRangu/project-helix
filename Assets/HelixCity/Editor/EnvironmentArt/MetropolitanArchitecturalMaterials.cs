using System.IO;
using UnityEditor;
using UnityEngine;

internal static class MetropolitanArchitecturalMaterials
{
    const string Directory = "Assets/HelixCity/Art/Production/ArchitecturalMaterials/";

    public static Material Resolve(string name)
    {
        var family = name switch
        {
            "Limestone" => "Limestone",
            "Stone trim" => "Trim",
            "Granite" => "Granite",
            "Bronze" => "Bronze",
            "Glazing" or "Warm glazing" => "WindowAtlas",
            _ => null
        };
        if (family == null)
            return null;

        string path = Directory + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", Texture(family, "BaseColor", true));
        material.SetTexture("_BumpMap", Texture(family, "Normal", false, TextureImporterType.NormalMap));
        var packed = Texture(family, "MetalSmooth", false);
        material.SetTexture("_MetallicGlossMap", packed);
        material.SetTexture("_OcclusionMap", packed);
        material.SetFloat("_Smoothness", 1);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_OCCLUSIONMAP");

        if (name == "Warm glazing")
        {
            material.SetTexture("_EmissionMap", Texture(family, "Emission", false));
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static Texture2D Texture(string family, string channel, bool srgb,
        TextureImporterType type = TextureImporterType.Default)
    {
        var path = Directory + family + "_" + channel + ".png";
        if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            throw new FileNotFoundException(path);
        if (importer.textureType != type || importer.sRGBTexture != srgb
            || importer.maxTextureSize != 1024 || importer.wrapMode != TextureWrapMode.Repeat)
        {
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.maxTextureSize = 1024;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
