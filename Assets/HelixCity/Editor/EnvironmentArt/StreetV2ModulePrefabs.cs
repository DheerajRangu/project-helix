using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal static class StreetV2ModulePrefabs
{
    const string AssetRoot = "Assets/HelixCity/Art/Production/StreetV2/";
    const string PrefabRoot = AssetRoot + "Prefabs/";

    [MenuItem("Helix/Build Street V2 module prefabs")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(AssetRoot + "Prefabs"))
            AssetDatabase.CreateFolder(AssetRoot.TrimEnd('/'), "Prefabs");

        foreach (string file in Directory.EnumerateFiles(AssetRoot, "*.fbx").OrderBy(path => path))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(file.Replace('\\', '/'));
            if (!model)
                throw new InvalidOperationException("Unable to import " + file);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                bool collision = name.StartsWith("Collision_", StringComparison.Ordinal);
                foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (collision)
                    {
                        filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                        if (renderer)
                            renderer.enabled = false;
                    }
                    else if (renderer)
                    {
                        renderer.sharedMaterials = renderer.sharedMaterials.Select(Resolve).ToArray();
                    }
                }
                if (!PrefabUtility.SaveAsPrefabAsset(instance, PrefabRoot + name + ".prefab"))
                    throw new InvalidOperationException("Unable to save the prefab for " + name);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }
        AssetDatabase.SaveAssets();
    }

    static Material Resolve(Material source)
    {
        if (!source)
            return null;
        string id = source.name;
        string family = id switch
        {
            "Stone" => "Limestone",
            "Trim" => "Stone trim",
            "Concrete" => "Granite",
            "Glass" or "Glass pale" => "Glazing",
            _ => id
        };
        var shared = MetropolitanArchitecturalMaterials.Resolve(family);
        if (shared)
            return shared;

        string path = PrefabRoot + id + ".mat";
        var result = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!result)
        {
            result = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(result, path);
        }
        if (source.HasProperty("_Color"))
            result.SetColor("_BaseColor", source.GetColor("_Color"));
        result.SetFloat("_Smoothness", id == "Steel" ? .4f : .18f);
        result.SetFloat("_Metallic", id == "Steel" ? .55f : 0);
        EditorUtility.SetDirty(result);
        return result;
    }
}
