using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HelixCity;
using HelixCity.EditorArt;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class KaelVossV2Prefab
{
    const string Directory = "Assets/HelixCity/Art/Production/Characters/HC_CHAR_001_V2/";
    const string Model = Directory + "HC_CHAR_001_V2_KaelVoss";
    const string ExistingCharacter = "Assets/HelixCity/Art/Production/Characters/HelixCharacter.fbx";

    [MenuItem("Helix/Characters/Build Kael Voss V2 candidate")]
    public static void Build() => Build(Model + ".prefab");

    internal static void Build(string destination)
    {
        var root = new GameObject("Kael Voss V2");
        try
        {
            var near = Instantiate("_LOD0", root.transform);
            var animator = near.GetComponent<Animator>();
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException("The Kael V2 close model must import with a valid Humanoid Avatar.");

            animator.runtimeAnimatorController = ProductionArt.Controller(ExistingCharacter);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            near.AddComponent<HumanoidMotion>();

            var close = near.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (close.Length == 0)
                throw new InvalidOperationException("Kael V2 has no close-range skinned meshes.");

            var bounds = close[0].bounds;
            foreach (var renderer in close)
                bounds.Encapsulate(renderer.bounds);
            root.transform.localScale = Vector3.one * (1.82f / bounds.size.y);

            // The extra FBXs use the same exported source skeleton. Retarget their
            // renderers to the nearby rig so one Animator feeds all distance levels.
            var bones = near.GetComponentsInChildren<Transform>()
                .GroupBy(bone => bone.name).ToDictionary(set => set.Key, set => set.First());
            var palette = new Dictionary<string, Material>();
            SetMaterials(close, palette);
            var middle = Attach("_LOD1", near.transform, bones, palette);
            var far = Attach("_LOD2", near.transform, bones, palette);
            var visuals = Attach("_FluxModules", near.transform, bones, palette);
            foreach (var renderer in visuals)
                renderer.gameObject.SetActive(false);

            var group = root.AddComponent<LODGroup>();
            group.SetLODs(new[]
            {
                new LOD(.12f, close.Concat(visuals).Cast<Renderer>().ToArray()),
                new LOD(.045f, middle.Cast<Renderer>().ToArray()),
                new LOD(.008f, far.Cast<Renderer>().ToArray())
            });
            group.RecalculateBounds();

            if (!PrefabUtility.SaveAsPrefabAsset(root, destination))
                throw new InvalidOperationException("Unity could not save the Kael V2 candidate prefab.");
            AssetDatabase.SaveAssets();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static GameObject Instantiate(string suffix, Transform parent)
    {
        string path = Model + suffix + ".fbx";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!asset)
            throw new FileNotFoundException("Missing Kael V2 model.", path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        instance.name = suffix.TrimStart('_');
        return instance;
    }

    static SkinnedMeshRenderer[] Attach(string suffix, Transform parent,
        IReadOnlyDictionary<string, Transform> bones, Dictionary<string, Material> palette)
    {
        var imported = Instantiate(suffix, parent);
        var renderers = imported.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (renderers.Length == 0)
            throw new InvalidOperationException("No renderers in Kael V2 " + suffix);

        // Disconnect the imported FBX before reparenting mesh objects out of its rig.
        PrefabUtility.UnpackPrefabInstance(imported, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var group = new GameObject(imported.name);
        group.transform.SetParent(parent, false);
        foreach (var renderer in renderers)
        {
            renderer.bones = renderer.bones.Select(bone => ResolveBone(bone, bones)).ToArray();
            renderer.rootBone = ResolveBone(renderer.rootBone, bones);
            renderer.transform.SetParent(group.transform, true);
        }
        Object.DestroyImmediate(imported);
        SetMaterials(renderers, palette);
        return renderers;
    }

    static Transform ResolveBone(Transform source, IReadOnlyDictionary<string, Transform> bones)
    {
        if (!source)
            return null;
        if (bones.TryGetValue(source.name, out var bone))
            return bone;
        throw new InvalidOperationException("Kael V2 bone is absent from the close model: " + source.name);
    }

    static void SetMaterials(IEnumerable<SkinnedMeshRenderer> renderers, Dictionary<string, Material> palette)
    {
        foreach (var renderer in renderers)
        {
            renderer.quality = SkinQuality.Bone4;
            renderer.sharedMaterials = renderer.sharedMaterials.Select(source => ResolveMaterial(source, palette)).ToArray();
        }
    }

    static Material ResolveMaterial(Material source, Dictionary<string, Material> palette)
    {
        if (!source)
            throw new InvalidOperationException("Kael V2 has an unassigned material slot.");
        string name = source.name;
        if (palette.TryGetValue(name, out var material))
            return material;

        string path = Directory + name + ".mat";
        material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }

        string family = name.StartsWith("KaelV2 Skin", StringComparison.Ordinal) ? "Skin"
            : name.StartsWith("KaelV2 Wardrobe", StringComparison.Ordinal) || name.StartsWith("KaelV2 Hair", StringComparison.Ordinal)
                ? "WardrobeAtlas" : null;
        if (family != null)
        {
            var packed = Texture(family, "MetalSmooth", false);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", Texture(family, "BaseColor", true));
            material.SetTexture("_BumpMap", Texture(family, "Normal", false, TextureImporterType.NormalMap));
            material.SetTexture("_MetallicGlossMap", packed);
            material.SetTexture("_OcclusionMap", packed);
            material.SetFloat("_Smoothness", 1);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
        }
        else
        {
            var (tint, glow) = name switch
            {
                "KaelV2 Dormant copper" => (new Color(.24f, .078f, .038f), 0),
                "KaelV2 Copper Flux" => (new Color(.8f, .10f, .028f), 2.2f),
                "KaelV2 Cyan Ion" => (new Color(.023f, .49f, .96f), 3.2f),
                "KaelV2 Violet Mass" => (new Color(.39f, .06f, .81f), 2.7f),
                _ => (new Color(.32f, .135f, .091f), 0)
            };
            material.SetColor("_BaseColor", tint);
            if (glow > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", tint * glow);
            }
        }
        palette.Add(name, material);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Texture2D Texture(string family, string channel, bool srgb,
        TextureImporterType type = TextureImporterType.Default)
    {
        string path = Directory + $"Textures/{family}_{channel}.png";
        if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            throw new FileNotFoundException("Missing Kael V2 material map.", path);

        int maxSize = family == "WardrobeAtlas" ? 2048 : 1024;
        if (importer.textureType != type || importer.sRGBTexture != srgb ||
            importer.maxTextureSize != maxSize || importer.npotScale != TextureImporterNPOTScale.None)
        {
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.maxTextureSize = maxSize;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
