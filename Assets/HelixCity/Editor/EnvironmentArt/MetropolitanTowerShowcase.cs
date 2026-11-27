using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HelixCity;
using HelixCity.EditorArt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class MetropolitanTowerShowcase
{
    const string Production = "Assets/HelixCity/Art/Production/";
    const string PolyHaven = "Assets/HelixCity/Art/ThirdParty/PolyHaven/";
    const string ScenePath = "Assets/HelixCity/Scenes/Helix_Asset_Showcase.unity";
    const string CaptureKey = "Helix.HC_ARCH_001.Capture";
    static int frames;

    static MetropolitanTowerShowcase()
    {
        if (SessionState.GetBool(CaptureKey, false))
            EditorApplication.update += CaptureWhenPlaying;
    }

    [MenuItem("Helix/Build Metropolitan Tower Showcase")]
    public static void Build() => BuildVersion("HC_ARCH_001", ScenePath);

    [MenuItem("Helix/Build Metropolitan Tower V2 Showcase")]
    public static void BuildV2() => BuildVersion("HC_ARCH_001_V2", V2ScenePath);

    [MenuItem("Helix/Build Metropolitan Tower V3 Showcase")]
    public static void BuildV3() => BuildVersion("HC_ARCH_001_V3", V3ScenePath);

    const string V3ScenePath = "Assets/HelixCity/Scenes/Helix_Asset_Showcase_V3.unity";

    const string V2ScenePath = "Assets/HelixCity/Scenes/Helix_Asset_Showcase_V2.unity";

    static void BuildVersion(string id, string scenePath)
    {
        string assetRoot = Production + id + "/";
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject(id + " Metropolitan Art Deco Office Tower");
        var heights = new[] { .44f, .19f, .063f, .005f };
        var levels = new List<LOD>();
        var palette = new Dictionary<string, Material>();
        for (int i = 0; i < heights.Length; i++)
        {
            var visual = Import(assetRoot, id, "LOD" + i, root.transform);
            var renderers = visual.GetComponentsInChildren<MeshRenderer>();
            foreach (var renderer in renderers)
            {
                renderer.sharedMaterials = renderer.sharedMaterials
                    .Select(source => Resolve(assetRoot, source.name, palette)).ToArray();
            }
            levels.Add(new LOD(heights[i], renderers));
        }

        string collisionId = id == "HC_ARCH_001_V3" ? "HC_ARCH_001_V2" : id;
        var collision = Import(Production + collisionId + "/", collisionId, "Collision", root.transform);
        foreach (var filter in collision.GetComponentsInChildren<MeshFilter>())
        {
            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            filter.GetComponent<MeshRenderer>().enabled = false;
            if (id != "HC_ARCH_001" && filter.name.StartsWith("Hull ", StringComparison.Ordinal))
            {
                var metadata = filter.gameObject.AddComponent<SurfaceMetadata>();
                metadata.kind = SurfaceKind.Climbable;
                metadata.wallRunnable = true;
            }
        }

        var group = root.AddComponent<LODGroup>();
        group.SetLODs(levels.ToArray());
        group.RecalculateBounds();
        var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(root,
            assetRoot + id + ".prefab", InteractionMode.AutomatedAction);
        if (!prefab)
            throw new InvalidOperationException("Tower prefab could not be saved.");

        var pavement = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pavement.name = "Showcase paving";
        pavement.transform.position = new Vector3(0, -.5f, 0);
        pavement.transform.localScale = new Vector3(155, 1, 150);
        pavement.GetComponent<Renderer>().sharedMaterial =
            AssetDatabase.LoadAssetAtPath<Material>("Assets/HelixCity/Art/Materials/Weathered poured concrete.mat");

        var sun = new GameObject("Daylight").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 2.15f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(39, -31, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.64f, .69f, .76f);
        RenderSettings.skybox = new Material(Shader.Find("Skybox/Procedural"));

        var player = new GameObject("Explorer");
        player.transform.SetPositionAndRotation(new Vector3(10, .15f, -38), Quaternion.Euler(0, -12, 0));
        var capsule = player.AddComponent<CharacterController>();
        capsule.height = 1.8f;
        capsule.radius = .32f;
        capsule.center = Vector3.up * .9f;
        var input = player.AddComponent<MobileInputController>();
        var movement = player.AddComponent<PlayerExplorationController>();
        movement.configuration = AssetDatabase.LoadAssetAtPath<WorldConfiguration>("Assets/HelixCity/Settings/World.asset");
        new PopulationArt().Explorer(player.transform);

        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.SetPositionAndRotation(player.transform.position + new Vector3(3, 3, -9),
            Quaternion.Euler(-13, -16, 0));
        camera.fieldOfView = 67;
        var follow = camera.gameObject.AddComponent<ThirdPersonCameraController>();
        follow.target = player.transform;
        follow.input = input;
        movement.cameraRig = camera.transform;
        if (!EditorSceneManager.SaveScene(scene, scenePath))
            throw new InvalidOperationException("Showcase scene could not be saved.");
        AssetDatabase.SaveAssets();
    }

    static GameObject Import(string assetRoot, string id, string name, Transform parent)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(assetRoot + $"{id}_{name}.fbx");
        if (!model)
            throw new FileNotFoundException($"Missing tower {name} FBX.");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        instance.name = name;
        return instance;
    }

    static Material Resolve(string assetRoot, string name, Dictionary<string, Material> palette)
    {
        if (palette.TryGetValue(name, out var existing))
            return existing;

        if (assetRoot.EndsWith("HC_ARCH_001_V3/", StringComparison.Ordinal))
        {
            var baked = MetropolitanArchitecturalMaterials.Resolve(name);
            if (baked)
            {
                palette.Add(name, baked);
                return baked;
            }
        }
        var path = assetRoot + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        var (color, metallic, smoothness) = name switch
        {
            "Limestone" => (new Color(.76f,.69f,.56f), 0f, .21f),
            "Stone trim" => (new Color(.87f,.81f,.68f), 0f, .35f),
            "Granite" => (new Color(.38f,.32f,.29f), 0f, .33f),
            "Bronze" => (new Color(.62f,.43f,.24f), .68f, .67f),
            "Glazing" => (new Color(.32f,.46f,.53f), .38f, .81f),
            "Warm glazing" => (new Color(.53f,.47f,.37f), .35f, .77f),
            "Roof membrane" => (new Color(.30f,.31f,.30f), 0f, .10f),
            _ => (new Color(.23f,.25f,.27f), .72f, .62f)
        };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        if (name is "Limestone" or "Stone trim" or "Granite")
        {
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PolyHaven + "concrete_wall_008_diffuse.jpg"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PolyHaven + "concrete_wall_008_nor_gl.jpg"));
            var maskPath = assetRoot + "Stone Mask.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(maskPath);
            if (importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                importer.SaveAndReimport();
            }
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetTexture("_OcclusionMap", mask);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
        }
        EditorUtility.SetDirty(material);
        palette.Add(name, material);
        return material;
    }

    public static void Capture() => CaptureScene(ScenePath);

    public static void CaptureV2() => CaptureScene(V2ScenePath);

    public static void CaptureV3() => CaptureScene(V3ScenePath);

    static void CaptureScene(string path)
    {
        EditorSceneManager.OpenScene(path);
        SessionState.SetBool(CaptureKey, true);
        EditorApplication.update += CaptureWhenPlaying;
        EditorApplication.EnterPlaymode();
    }

    static void CaptureWhenPlaying()
    {
        if (!EditorApplication.isPlaying || ++frames < 70)
            return;
        EditorApplication.update -= CaptureWhenPlaying;
        SessionState.EraseBool(CaptureKey);
        var target = RenderTexture.GetTemporary(1600, 1000, 24);
        var prior = RenderTexture.active;
        try
        {
            var camera = Camera.main;
            camera.GetComponent<ThirdPersonCameraController>().enabled = false;
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerExplorationController>();
            player.Teleport(new Vector3(8, .05f, -31));
            camera.transform.SetPositionAndRotation(new Vector3(15, 2.8f, -38), Quaternion.Euler(-12,-20,0));
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            string id = camera.gameObject.scene.path switch
            {
                V3ScenePath => "HC_ARCH_001_V3",
                V2ScenePath => "HC_ARCH_001_V2",
                _ => "HC_ARCH_001"
            };
            string directory = "Screenshots/" + id;
            Directory.CreateDirectory(directory);
            File.WriteAllBytes($"{directory}/{id}_Unity_PlayMode.png", image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
        finally
        {
            RenderTexture.active = prior;
            RenderTexture.ReleaseTemporary(target);
        }
    }
}
