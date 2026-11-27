using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HelixCity;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace HelixCity.EditorArt
{
    internal static class ProductionArt
    {
        const string Root="Assets/HelixCity/Art/Production/";
        static readonly string[] Vehicles={"Meridian","Signal","Pioneer","Quay","Shuttle"};
        static readonly Color[] Paint={
            new(.09f,.22f,.29f),new(.81f,.52f,.055f),new(.28f,.065f,.064f),new(.65f,.64f,.57f),new(.075f,.34f,.32f)};
        static readonly float[] Radius={.33f,.33f,.37f,.37f,.40f};
        static readonly Vector3[] Sizes={
            new(1.82f,1.47f,4.57f),new(1.81f,1.49f,4.47f),new(1.95f,1.75f,4.71f),
            new(1.99f,2.20f,5.02f),new(2.17f,2.50f,6.21f)};
        static readonly Color[] Wardrobe={
            new(.28f,.13f,.075f),new(.20f,.27f,.32f),new(.14f,.17f,.23f),new(.30f,.29f,.165f),
            new(.24f,.208f,.18f),new(.24f,.125f,.19f),new(.076f,.086f,.105f)};

        public static void PrepareCharacter()
        {
            string path=Root+"Characters/HelixCharacter.fbx";
            if(AssetImporter.GetAtPath(path) is not ModelImporter importer || importer.clipAnimations.Length!=0) return;
            var clips=importer.defaultClipAnimations;
            foreach(var clip in clips)
            {
                string take=clip.name.Split('|').Last();
                clip.loopTime=take is "Idle" or "Walk" or "Jog" or "Sprint";
                clip.loopPose=clip.loopTime;
                clip.lockRootHeightY=clip.lockRootPositionXZ=clip.lockRootRotation=true;
            }
            if(clips.Length==0) return;
            importer.clipAnimations=clips;
            importer.SaveAndReimport();
        }

        public static GameObject Human(int kind) =>
            BuildHuman(kind, Root + "Characters/HelixCharacter.fbx", false);

        [MenuItem("Helix/Characters/Build Kael Voss candidate")]
        public static void BuildKaelVoss()
        {
            const string directory = Root + "Characters/KaelVoss/";
            var root = BuildHuman(6, directory + "KaelVoss.fbx", true);
            if (!root)
                throw new FileNotFoundException("Import KaelVoss.fbx before building the candidate prefab.");

            try
            {
                root.name = "Kael Voss";
                if (!PrefabUtility.SaveAsPrefabAsset(root, directory + "KaelVoss.prefab"))
                    throw new InvalidOperationException("Could not save the Kael Voss candidate prefab.");
                AssetDatabase.SaveAssets();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static GameObject BuildHuman(int kind, string path, bool isKael)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!asset) return null;
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(asset);
            var root=new GameObject(CivilianKit.Names[kind]);
            visual.transform.SetParent(root.transform,false);
            var height=visual.GetComponentsInChildren<SkinnedMeshRenderer>().Max(r=>r.bounds.size.y);
            if(height>.2f) visual.transform.localScale*=(isKael ? 1.82f : 1.80f)/height;
            var animator=visual.GetComponent<Animator>();
            if(!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException("The production character FBX did not import a valid Humanoid avatar.");
            animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
            animator.runtimeAnimatorController=Controller(isKael ? Root + "Characters/HelixCharacter.fbx" : path);
            visual.AddComponent<HumanoidMotion>();
            var lods=new List<Renderer>[] {new(),new(),new()};
            foreach(var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (isKael)
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(KaelMaterial).ToArray();
                else
                    SetMaterials(renderer,kind,true);
                renderer.quality=SkinQuality.Bone4;
                string name=renderer.name;
                lods[name.Contains("LOD2")?2:name.Contains("LOD1")?1:0].Add(renderer);
            }
            if(lods[1].Count!=0 && lods[2].Count!=0)
            {
                var group=root.AddComponent<LODGroup>();
                group.SetLODs(new[]{
                    new LOD(.12f,lods[0].ToArray()),new LOD(.045f,lods[1].ToArray()),new LOD(.008f,lods[2].ToArray())});
                group.RecalculateBounds();
            }
            if(kind!=6)
            {
                var collider=root.AddComponent<CapsuleCollider>();
                collider.radius=.23f; collider.height=1.8f; collider.center=Vector3.up*.9f;
            }
            return root;
        }

        static Material KaelMaterial(Material source)
        {
            if (!source)
                return null;
            string directory = Root + "Characters/KaelVoss/";
            string path = directory + source.name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
                return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (source.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", source.GetColor("_BaseColor"));
            else if (source.HasProperty("_Color"))
                material.SetColor("_BaseColor", source.GetColor("_Color"));
            material.SetFloat("_Smoothness", source.name.Contains("metal", StringComparison.Ordinal) ? .57f : .25f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        public static GameObject Vehicle(int kind)
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Vehicles/"+Vehicles[kind]+".fbx");
            if(!model) return null;
            var root=new GameObject(VehicleKit.Names[kind]);
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(model,root.transform);
            var renderers=visual.GetComponentsInChildren<MeshRenderer>();
            foreach(var renderer in renderers) SetMaterials(renderer,kind,false);
            var far=renderers.Where(renderer=>renderer.name.Contains("LOD1",StringComparison.Ordinal)).ToArray();
            if(far.Length>0)
            {
                var group=root.AddComponent<LODGroup>();
                group.SetLODs(new[]{new LOD(.10f,renderers.Except(far).Cast<Renderer>().ToArray()),
                    new LOD(.008f,far)});
                group.RecalculateBounds();
            }
            var wheelNodes=visual.GetComponentsInChildren<Transform>()
                .Where(t=>t.name.StartsWith("Wheel_",StringComparison.Ordinal) && t.childCount>0).ToArray();
            if(wheelNodes.Length!=4) throw new InvalidOperationException(model.name+" does not have four wheel pivots.");
            var roll=root.AddComponent<VehicleWheels>();
            roll.wheels=wheelNodes;
            roll.steering=wheelNodes.Select(w=>w.name.Contains("Front",StringComparison.Ordinal)).ToArray();
            roll.radius=Radius[kind];
            var size=Sizes[kind];
            var collider=root.AddComponent<BoxCollider>();
            collider.size=new Vector3(size.x,size.y-.22f,size.z);
            collider.center=Vector3.up*(size.y+.22f)*.5f;
            return root;
        }

        internal static AnimatorController Controller(string model)
        {
            const string path=Root+"Characters/Locomotion.controller";
            var existing=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if(existing) return existing;
            var clips=AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>()
                .Where(c=>!c.name.StartsWith("__preview__",StringComparison.Ordinal)).ToArray();
            AnimationClip Clip(string name) => clips.FirstOrDefault(c=>c.name==name || c.name.EndsWith("|"+name,StringComparison.Ordinal))
                ?? throw new InvalidOperationException($"Missing {name} in {model}. Found: {string.Join(", ",clips.Select(c=>c.name))}");
            foreach(string name in new[]{"Idle","Walk","Jog","Sprint","Rise","Fall","Land"}) Clip(name);
            var controller=AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
            controller.AddParameter("Vertical",AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded",AnimatorControllerParameterType.Bool);
            var machine=controller.layers[0].stateMachine;
            var move=machine.AddState("Ground locomotion");
            var mix=new BlendTree{name="Metres per second",blendType=BlendTreeType.Simple1D,blendParameter="Speed",
                useAutomaticThresholds=false};
            AssetDatabase.AddObjectToAsset(mix,controller);
            mix.AddChild(Clip("Idle"),0);
            mix.AddChild(Clip("Walk"),1.4f);
            mix.AddChild(Clip("Jog"),4.5f);
            mix.AddChild(Clip("Sprint"),9);
            move.motion=mix;
            machine.defaultState=move;
            var rise=machine.AddState("Jump rise");rise.motion=Clip("Rise");
            var fall=machine.AddState("Airborne descent");fall.motion=Clip("Fall");
            var land=machine.AddState("Landing");land.motion=Clip("Land");
            AnimatorStateTransition Link(AnimatorState from,AnimatorState to,float duration=.12f)
            {
                var link=from.AddTransition(to);
                link.hasExitTime=false;link.hasFixedDuration=true;link.duration=duration;
                return link;
            }
            var up=Link(move,rise);up.AddCondition(AnimatorConditionMode.IfNot,0,"Grounded");
            up.AddCondition(AnimatorConditionMode.Greater,.35f,"Vertical");
            var down=Link(move,fall);down.AddCondition(AnimatorConditionMode.IfNot,0,"Grounded");
            down.AddCondition(AnimatorConditionMode.Less,.36f,"Vertical");
            Link(rise,land).AddCondition(AnimatorConditionMode.If,0,"Grounded");
            Link(rise,fall).AddCondition(AnimatorConditionMode.Less,0,"Vertical");
            Link(fall,land).AddCondition(AnimatorConditionMode.If,0,"Grounded");
            var recovery=Link(land,move,.10f);recovery.hasExitTime=true;recovery.exitTime=.72f;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static void SetMaterials(Renderer renderer,int kind,bool human)
        {
            var slots=renderer.sharedMaterials;
            for(int i=0;i<slots.Length;i++)
            {
                var original=slots[i];
                if(!original) continue;
                string name=original.name;
                if(!human && name.Length>4 && name[^4]=='.' && int.TryParse(name.Substring(name.Length-3),out _))
                    name=name.Substring(0,name.Length-4);
                Color color=original.HasProperty("_Color")?original.GetColor("_Color"):original.color;
                float metallic=0, smooth=.30f;
                if(human && name.Contains("jacket",StringComparison.OrdinalIgnoreCase)) color=Wardrobe[kind];
                if(!human)
                {
                    if(name=="Paint"){color=Paint[kind];metallic=.38f;smooth=.70f;}
                    else if(name.Contains("glass")){color=new Color(.14f,.23f,.29f);metallic=.36f;smooth=.81f;}
                    else if(name.Contains("alloy")){metallic=.68f;smooth=.55f;}
                    else if(name=="Rubber") smooth=.10f;
                }
                string id=(human?"Human ":"Vehicle ")+name+
                    ((human && name.Contains("jacket",StringComparison.OrdinalIgnoreCase)) || (!human && name=="Paint") ? " "+kind : "");
                slots[i]=Material(id,color,metallic,smooth);
            }
            renderer.sharedMaterials=slots;
        }

        static Material Material(string name,Color color,float metallic,float smooth)
        {
            Directory.CreateDirectory(Root+"Materials");
            string path=Root+"Materials/"+name.Replace(":","-")+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material)
            {
                material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material,path);
            }
            material.SetColor("_BaseColor",color);
            material.SetFloat("_Metallic",metallic);
            material.SetFloat("_Smoothness",smooth);
            if(name.Contains("lens",StringComparison.OrdinalIgnoreCase))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",color*.31f);
            }
            material.enableInstancing=true;
            EditorUtility.SetDirty(material);
            return material;
        }
    }

    internal sealed class ProductionModelImport : AssetPostprocessor
    {
        bool IsCharacter=>assetPath.Contains("/Art/Production/Characters/",StringComparison.Ordinal);
        void OnPreprocessModel()
        {
            if(!assetPath.Contains("/Art/Production/",StringComparison.Ordinal)) return;
            var importer=(ModelImporter)assetImporter;
            importer.importCameras=false;
            importer.importLights=false;
            importer.importBlendShapes=assetPath.EndsWith("HC_CHAR_001_V2_KaelVoss_LOD0.fbx", StringComparison.Ordinal);
            importer.importAnimation=IsCharacter;
            importer.animationType=IsCharacter?ModelImporterAnimationType.Human:ModelImporterAnimationType.None;
            importer.avatarSetup=IsCharacter?ModelImporterAvatarSetup.CreateFromThisModel:ModelImporterAvatarSetup.NoAvatar;
            importer.meshCompression=ModelImporterMeshCompression.Low;
            if(!IsCharacter) return;
            var clips=importer.defaultClipAnimations;
            foreach(var clip in clips)
            {
                if(clip.name.Contains('|')) clip.name=clip.name.Split('|').Last();
                clip.loopTime=clip.name is "Idle" or "Walk" or "Jog" or "Sprint";
                clip.loopPose=clip.loopTime;
                clip.lockRootHeightY=true;clip.lockRootPositionXZ=true;clip.lockRootRotation=true;
            }
            if(clips.Length>0) importer.clipAnimations=clips;
        }
    }
}
