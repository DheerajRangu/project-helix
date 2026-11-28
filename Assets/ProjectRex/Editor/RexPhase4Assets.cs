using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace ProjectRex
{
    public static class RexPhase4Assets
    {
        const string KaelRoot="Assets/HelixCity/Art/Production/Characters/HC_CHAR_001_V2/HC_CHAR_001_V2_KaelVoss";
        const string Candidate="Assets/ProjectRex/Resources/RexKaelCandidate.prefab";
        const string Output="Assets/ProjectRex/Art/Generated/Phase4Fleet/";

        [MenuItem("Project REX/Bake and validate Rudrapur Phase 4")]
        public static void BakeAndValidate()
        {
            RexEditor.Validate();
            RexPhase2Assets.Bake();
            PrepareKael();
            var scene=SceneManager.GetSceneByPath(RexEditor.Scene);
            bool temporary=!scene.isLoaded;
            if (temporary) scene=EditorSceneManager.OpenScene(RexEditor.Scene,OpenSceneMode.Additive);
            try
            {
                var world=scene.GetRootGameObjects().Select(root=>root.GetComponent<RexWorld>()).Single(item=>item);
                ValidateImports(world);
                BakeFleet(world);
            }
            finally
            {
                if (temporary) EditorSceneManager.CloseScene(scene,true);
            }
            AssetDatabase.SaveAssets();
        }

        static void PrepareKael()
        {
            string path=KaelRoot+"_LOD0.fbx";
            if (AssetImporter.GetAtPath(path) is not ModelImporter rig)
                throw new InvalidOperationException("Kael V2 LOD0 needs to import before the candidate can be baked.");
            if (rig.animationType!=ModelImporterAnimationType.Human ||
                rig.avatarSetup!=ModelImporterAvatarSetup.CreateFromThisModel)
            {
                rig.animationType=ModelImporterAnimationType.Human;
                rig.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
                rig.SaveAndReimport();
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Candidate));
            AssetDatabase.Refresh();
            KaelVossV2Prefab.Build(Candidate);
        }

        static void ValidateImports(RexWorld world)
        {
            foreach (var material in new[] {world.architecture,world.asphalt,world.pavement,world.water,
                         world.sky,world.rain,world.showcaseSurfaces,world.neighborhoodSigns})
                if (!material || !material.shader || ShaderUtil.ShaderHasError(material.shader))
                    throw new InvalidOperationException("Rudrapur material has a missing shader or a native shader import error.");

            const string signPath="Assets/ProjectRex/Art/Phase3/NeighborhoodSignage.png";
            if (AssetImporter.GetAtPath(signPath) is not TextureImporter sign ||
                !sign.sRGBTexture || !sign.mipmapEnabled || !AssetDatabase.LoadAssetAtPath<Texture2D>(signPath))
                throw new InvalidOperationException("Phase 3 neighborhood signs need sRGB texture import with mipmaps.");

            var candidate=AssetDatabase.LoadAssetAtPath<GameObject>(Candidate);
            var animator=candidate ? candidate.GetComponentInChildren<Animator>() : null;
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman ||
                !animator.runtimeAnimatorController || animator.applyRootMotion)
                throw new InvalidOperationException("Kael V2 needs a valid Humanoid avatar and capsule-driven animations.");
        }

        static void BakeFleet(RexWorld world)
        {
            Directory.CreateDirectory(Output);
            AssetDatabase.Refresh();
            using var fleet=new RexNeighborhood(world.neighborhoodLayout,world.neighborhoodGeometry,
                world.neighborhoodFleet,world.showcaseSurfaces,world.neighborhoodSigns);
            foreach (string id in fleet.VehicleIds)
            {
                var root=new GameObject("Rudrapur "+id);
                try
                {
                    Vector3 size=fleet.MountVehicle(root.transform,id);
                    var collider=root.AddComponent<BoxCollider>();
                    collider.center=Vector3.up*size.y*.5f;
                    collider.size=size;
                    foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                        filter.sharedMesh=Persist(filter.sharedMesh,Output+filter.sharedMesh.name+".asset");
                    foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                        if (renderer.sharedMaterial!=world.showcaseSurfaces)
                            renderer.sharedMaterial=Persist(renderer.sharedMaterial,Output+"Rickshaw Enamel.mat");

                    var lod=root.GetComponent<LODGroup>();
                    if (!lod || lod.lodCount!=2 || !PrefabUtility.SaveAsPrefabAsset(root,Output+id+".prefab"))
                        throw new InvalidOperationException("Unable to bake the LOD prefab for "+id);
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
        }

        static T Persist<T>(T source,string path) where T : UnityEngine.Object
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset)
            {
                EditorUtility.CopySerialized(source,asset);
                return asset;
            }
            asset=UnityEngine.Object.Instantiate(source);
            asset.name=source.name;
            AssetDatabase.CreateAsset(asset,path);
            return asset;
        }
    }
}
