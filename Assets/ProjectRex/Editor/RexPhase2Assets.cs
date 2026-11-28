using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

namespace ProjectRex
{
    internal static class RexPhase2Assets
    {
        const string Art = "Assets/ProjectRex/Art/";
        const string Output = Art + "Generated/";
        const string Layout = Art + "Buildings/BazaarAvenue_Layout.json";
        const string Surfaces = Art + "Materials/Bazaar Surface Atlas.mat";
        const string Signs = Art + "Materials/Bazaar Signs.mat";
        const string Archive = Art + "Buildings/BazaarArchetypes.fbx";

        static TextAsset Load(string path) => AssetDatabase.LoadAssetAtPath<TextAsset>(path);

        public static void ValidateScene(RexWorld world)
        {
            using var data = new RexShowcase(world.showcaseLayout,world.showcaseGeometry,world.showcaseVehicles,
                world.showcaseSurfaces,world.showcaseSigns);
            if (world.showcasePeople == null || world.showcasePeople.Length < 4 || world.showcasePeople.Any(item => !item))
                throw new InvalidOperationException("The Phase 2 pedestrian wardrobe references are incomplete.");
            if (AssetImporter.GetAtPath(Archive) is not ModelImporter ||
                AssetDatabase.LoadAllAssetsAtPath(Archive).OfType<Mesh>().Count() < 30)
                throw new InvalidOperationException("The Phase 2 FBX gallery did not import all building meshes.");
            string atlas = Art + "Textures/Showcase_";
            foreach (string file in new[] {"BaseColor","Normal","MetalAOGloss","Signs"})
                if (!AssetDatabase.LoadAssetAtPath<Texture2D>(atlas+file+".png"))
                    throw new InvalidOperationException($"Missing imported {file} atlas.");
            if (AssetImporter.GetAtPath(atlas+"Normal.png") is not TextureImporter normal ||
                normal.textureType != TextureImporterType.NormalMap)
                throw new InvalidOperationException("The Phase 2 normal atlas must import as a normal map.");
        }

        [MenuItem("Project REX/Bake Bazaar Phase 2 prefabs")]
        public static void Bake()
        {
            var plan = RexShowcase.ReadLayout(Load(Layout));
            var surface = AssetDatabase.LoadAssetAtPath<Material>(Surfaces);
            var signs = AssetDatabase.LoadAssetAtPath<Material>(Signs);
            if (!surface || !signs) throw new InvalidOperationException("Import the Phase 2 material atlases first.");

            var buildings = Prepare("Buildings","BazaarArchitecture");
            foreach (var entry in plan.buildings)
            {
                string key = "arch_"+entry.id.Split('-').Last();
                Write("Buildings",entry.id,entry.name,buildings,key,key+"_sign",key+"_far",key+"_farSign",
                    surface,signs,new Vector3(entry.width,entry.height,entry.depth));
            }

            var fleet = Prepare("Vehicles","BazaarVehicles");
            foreach (var entry in plan.vehicles)
                Write("Vehicles",entry.id,entry.id,fleet,entry.mesh,null,entry.far,null,surface,signs,
                    new Vector3(entry.width,entry.height,entry.length));

            foreach (var kit in new[] {("StreetProps","BazaarStalls"),("Vegetation","BazaarTrees"),
                         ("Infrastructure","BazaarUtility"),("Decals","BazaarRoadWear")})
            {
                var meshes = Prepare(kit.Item1,kit.Item2);
                foreach (var key in meshes.Keys)
                    Write(kit.Item1,key,key,meshes,key,null,null,null,surface,signs,Vector3.zero);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("PROJECT REX generated 30 building, 9 vehicle and 17 prop prefabs.");
        }

        static Dictionary<string, Mesh> Prepare(string folder,string file)
        {
            var batch = RexShowcase.ReadMeshes(Load(Art+folder+"/"+file+".bytes"));
            string destination = Output + folder + "/";
            Directory.CreateDirectory(destination);
            AssetDatabase.Refresh();
            foreach (var key in batch.Keys.ToArray())
            {
                var newMesh = batch[key];
                string path = destination+key+".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!existing) AssetDatabase.CreateAsset(newMesh,path);
                else
                {
                    EditorUtility.CopySerialized(newMesh,existing);
                    Object.DestroyImmediate(newMesh);
                    batch[key] = existing;
                }
            }
            return batch;
        }

        static void Write(string folder,string id,string name,Dictionary<string,Mesh> meshes,string near,string sign,
            string far,string farSign,Material surface,Material signs,Vector3 collider)
        {
            var prefab = new GameObject(name);
            try
            {
                RexShowcase.SetLods(prefab,meshes,near,sign,far,farSign,surface,signs);
                if (collider != Vector3.zero)
                {
                    var box = prefab.AddComponent<BoxCollider>();
                    box.center = Vector3.up*(collider.y*.5f);
                    box.size = collider;
                }
                if (!PrefabUtility.SaveAsPrefabAsset(prefab, Output+folder+"/"+id+".prefab"))
                    throw new InvalidOperationException($"Could not save showcase prefab {id}.");
            }
            finally { Object.DestroyImmediate(prefab); }
        }
    }
}
