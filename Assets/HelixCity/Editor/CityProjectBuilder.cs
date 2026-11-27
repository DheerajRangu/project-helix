using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HelixCity;
using HelixCity.EditorArt;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class CityProjectBuilder
{
    const string Root="Assets/HelixCity/";
    const string InfillArt=Root+"Art/Production/SwitchbackInfill/";
    static Material asphalt, concrete, trim, accent, grass, metal;
    static readonly List<EditorBuildSettingsScene> buildScenes=new List<EditorBuildSettingsScene>();
    static Material Mat(string name, Color color, string shader="Universal Render Pipeline/Lit")
    {
        string path=Root+"Art/Materials/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat) { mat=new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(mat,path); }
        if(mat.shader.name != shader) mat.shader=Shader.Find(shader);
        if(mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",color); mat.enableInstancing=true; return mat;
    }
    [MenuItem("Helix/Generate Downtown (replaces generated scenes)")]
    public static void Generate()
    {
        if(EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode before generating.");
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Root+"Art/Materials"); Directory.CreateDirectory(Root+"Prefabs/Buildings");
        Directory.CreateDirectory(Root+"Scenes/Sectors");
        AssetDatabase.Refresh();
        ProductionArt.PrepareCharacter();
        var config=AssetDatabase.LoadAssetAtPath<WorldConfiguration>(Root+"Settings/World.asset");
        if(!config) { config=ScriptableObject.CreateInstance<WorldConfiguration>(); AssetDatabase.CreateAsset(config,Root+"Settings/World.asset"); }
        var plots=CityLayout.Create(config.seed); var errors=CityLayout.Validate(plots);
        errors.AddRange(MetroPlan.Validate());
        var urban = UrbanSubdivision.Build(config.seed);
        errors.AddRange(urban.Validate());
        if(errors.Count>0) throw new InvalidOperationException(string.Join("\n",errors));
        ConfigurePipeline();
        var facades = new DowntownFacadeArt();
        asphalt=UrbanMat("Asphalt", new Color(.77f,.78f,.80f), "Asphalt", new Vector2(1.4f,1.4f), .16f);
        UrbanMaterialTiles.ApplyScanned(asphalt, "asphalt_track", new Vector2(2.6f,2.6f));
        asphalt.SetFloat("_Weathering", .64f);
        asphalt.SetFloat("_DampPatches", .8f);
        concrete=Mat("Concrete", new Color(.92f,.90f,.86f), "Helix/Urban Surface");
        UrbanMaterialTiles.ApplyScanned(concrete, "pavement_01", new Vector2(3.6f,3.6f));
        concrete.SetFloat("_Weathering", .42f);
        var foundationConcrete=Mat("Weathered poured concrete", new Color(.73f,.72f,.69f), "Helix/Urban Surface");
        UrbanMaterialTiles.ApplyScanned(foundationConcrete, "concrete_wall_008", new Vector2(4,4));
        foundationConcrete.SetFloat("_Weathering", .48f);
        trim=Mat("Structural steel",new Color(.18f,.21f,.23f));
        var glazing=new[] {
            Mat("Facade Atlantic",new Color(.23f,.37f,.43f),"Helix/Facade"),
            Mat("Facade pewter",new Color(.36f,.37f,.35f),"Helix/Facade"),
            Mat("Facade blue hour",new Color(.24f,.31f,.41f),"Helix/Facade"),
            Mat("Facade champagne",new Color(.44f,.37f,.29f),"Helix/Facade")
        };
        accent=Mat("Helix copper",new Color(.77f,.24f,.09f)); grass=Mat("Park",new Color(.18f,.29f,.14f)); metal=Mat("Metal",new Color(.28f,.32f,.34f));
        var white=Mat("Markings",new Color(.85f,.83f,.68f)); var brick=Mat("Brick", new Color(.96f,.90f,.86f), "Helix/Urban Surface");
        UrbanMaterialTiles.ApplyScanned(brick, "brick_wall_001", new Vector2(3,3));
        brick.SetFloat("_Weathering", .50f);
        var shopEnamel = new[] {
            Mat("Orris forest green enamel", new Color(.22f,.40f,.29f)),
            Mat("Switchback oxblood enamel", new Color(.53f,.17f,.13f)),
            Mat("Quay Market navy enamel", new Color(.19f,.31f,.43f))
        };
        var signalRed=SignalMaterial("Signal red",new Color(.34f,.04f,.03f));
        var signalAmber=SignalMaterial("Signal amber",new Color(.35f,.17f,.025f));
        var signalGreen=SignalMaterial("Signal green",new Color(.025f,.31f,.06f));
        var bootstrap=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        bootstrap.name="Downtown"; buildScenes.Clear();
        var world=new GameObject("Retained world foundation").transform;
        var water = Mat("Estuary water",new Color(.041f,.15f,.19f),"Helix/Estuary Water");
        var ocean=Geometry.Box("Metropolitan estuary",world,new Vector3(0,MetroPlan.WaterLevel-.15f,0),new Vector3(20000,.3f,20000),water,false);
        MarkStatic(ocean); ocean.AddComponent<SurfaceMetadata>().kind=SurfaceKind.Water;
        var platform=Geometry.Box("Coastal platform",world,new Vector3(0,-2,0),new Vector3(400,4,400),foundationConcrete);
        MarkStatic(platform); platform.AddComponent<SurfaceMetadata>().kind=SurfaceKind.Ground;
        var landscape = Mat("Metropolitan terrain", Color.white, "Helix/Metropolitan terrain");
        MetroLandscape.Place(world, landscape, water, urban);
        var riprap = UrbanMat("Estuary riprap", new Color(.43f,.41f,.37f), "Asphalt", new Vector2(2.7f,2.7f), .13f);
        RenderSettings.skybox=Mat("Estuary sky",Color.white,"Helix/Estuary Sky");
        var photographedSky=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Art/ThirdParty/PolyHaven/kloofendal_48d_partly_cloudy_1k.hdr");
        if (!photographedSky) throw new InvalidOperationException("The scanned daylight sky is missing.");
        RenderSettings.skybox.SetTexture("_DaySky", photographedSky);
        EditorUtility.SetDirty(RenderSettings.skybox);
        foreach (var facade in glazing)
        {
            facade.SetTexture("_DaySky", photographedSky);
            EditorUtility.SetDirty(facade);
        }
        var bark = UrbanMat("Avenue bark", new Color(.32f,.24f,.17f), "Asphalt", new Vector2(.64f,.95f), .11f);
        var avenueTrees = new AvenueTreeKit(bark);
        Roads(world,white,signalRed,signalAmber,signalGreen);
        AddPlazaStreet(world, white, avenueTrees);
        BenchmarkStreet.Place(world,trim,concrete,Mat("Avenue shelter finish",new Color(.26f,.34f,.36f)),white);
        var pool = Mat("Liberty fountain blue-green",new Color(.14f,.39f,.42f));
        pool.SetFloat("_Smoothness",.82f);
        var bronze = Mat("Liberty bronze sculpture",new Color(.32f,.29f,.19f));
        bronze.SetFloat("_Metallic",.65f);
        LibertyParkArt.Place(world, avenueTrees, grass, concrete, riprap, pool, bronze);
        Geometry.Box("Tower plaza",world,new Vector3(0,.1f,0),new Vector3(91,.2f,91),concrete);
        WaterfrontDressing.Place(world, concrete, metal, Mat("Weathered timber",new Color(.39f,.25f,.14f)), grass);
        var sun=new GameObject("Sun").AddComponent<Light>(); sun.type=LightType.Directional; sun.shadows=LightShadows.Soft;
        RenderSettings.ambientMode=AmbientMode.Flat;
        var player=new GameObject("Explorer"); player.transform.position=new Vector3(0,3,-52);
        var cc=player.AddComponent<CharacterController>(); cc.height=1.8f; cc.center=Vector3.up*.9f; cc.radius=.32f; cc.stepOffset=.3f;
        var input=player.AddComponent<MobileInputController>(); var movement=player.AddComponent<PlayerExplorationController>(); movement.configuration=config;
        new HelixCity.EditorArt.PopulationArt().Explorer(player.transform);
        var cam=new GameObject("Main Camera").AddComponent<Camera>(); cam.tag="MainCamera"; cam.nearClipPlane=.1f; cam.farClipPlane=3400; cam.fieldOfView=65; cam.clearFlags=CameraClearFlags.Skybox; cam.gameObject.AddComponent<AudioListener>();
        var cameraController=cam.gameObject.AddComponent<ThirdPersonCameraController>(); cameraController.target=player.transform; cameraController.input=input; movement.cameraRig=cam.transform;
        var env=new GameObject("Environment").AddComponent<EnvironmentController>(); env.sun=sun; env.configuration=config;
        env.overcast=true;
        var infill=env.gameObject.AddComponent<SwitchbackInfill>();
        infill.model=AssetDatabase.LoadAssetAtPath<GameObject>(InfillArt+"SwitchbackInfill.fbx");
        infill.atlas=AssetDatabase.LoadAssetAtPath<Material>(InfillArt+"Switchback Atlas.mat");
        infill.layout=AssetDatabase.LoadAssetAtPath<TextAsset>(InfillArt+"GeometryReport.json");
        if (!infill.model || !infill.atlas || !infill.layout) throw new InvalidOperationException("The Switchback infill art is missing.");
        env.neighborhoodReflection = CreateNeighborhoodReflection(world, photographedSky);
        env.plazaLights=world.GetComponentsInChildren<Light>().Where(l=>l.type==LightType.Spot).ToArray();
        var ambience=new GameObject("District ambience").AddComponent<DistrictAmbience>();
        ambience.listener=player.transform;
        ambience.districtBeds=Enumerable.Range(0,6).Select(i=>AssetDatabase.LoadAssetAtPath<AudioClip>(
            $"Assets/HelixCity/Art/Production/Ambience/District {i}.wav")).ToArray();
        ambience.first=ambience.gameObject.AddComponent<AudioSource>();
        ambience.second=ambience.gameObject.AddComponent<AudioSource>();
        foreach(var source in new[]{ambience.first,ambience.second})
        { source.playOnAwake=false; source.loop=true; source.spatialBlend=0; }
        Population(world,config);
        MetroTransport.Place(world,asphalt,concrete,white,Mat("Centre line paint",new Color(.86f,.58f,.13f)),trim,riprap);
        NeighborhoodArt.Place(world,urban,asphalt,concrete,white,new[]{brick,trim,riprap,accent,glazing[2]},player.transform);

        var streaming=new GameObject("Sector streaming").AddComponent<ChunkStreamingController>(); streaming.player=player.transform; streaming.configuration=config;
        var hud=new GameObject("Navigation and development controls").AddComponent<CityHUD>(); hud.player=movement; hud.environment=env; hud.streaming=streaming; hud.configuration=config;
        var profiler=hud.gameObject.AddComponent<DevelopmentProfile>();
        profiler.environment=env; profiler.streaming=streaming; hud.profiler=profiler;
        PlayerSettings.enableFrameTimingStats=true;
        string bootstrapPath=Root+"Scenes/Downtown.unity";
        EditorSceneManager.SaveScene(bootstrap,bootstrapPath); buildScenes.Add(new EditorBuildSettingsScene(bootstrapPath,true));
        var shopMetal = Mat("Storefront anodized aluminium", new Color(.30f,.32f,.31f));
        shopMetal.SetFloat("_Metallic", .61f);
        shopMetal.SetFloat("_Smoothness", .43f);
        var shopGlass = Mat("Smoked shop display glazing", new Color(.15f,.21f,.23f));
        shopGlass.SetFloat("_Smoothness", .74f);
        shopGlass.SetFloat("_Metallic", .26f);
        var storefronts = new StorefrontKit(shopMetal, shopGlass, concrete);
        var roofServices = new RoofServiceKit(shopMetal, trim);
        var refs=new List<SectorReference>();
        for(int sx=0;sx<4;sx++) for(int sz=0;sz<4;sz++)
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            string name=$"Sector_{sx}_{sz}"; var sector=new GameObject(name);
            SceneManager.MoveGameObjectToScene(sector,scene);
            for(int i=0;i<plots.Count;i++)
            {
                var p=plots[i];
                if(Mathf.Clamp(Mathf.FloorToInt((p.center.x+200)/100),0,3)!=sx || Mathf.Clamp(Mathf.FloorToInt((p.center.z+200)/100),0,3)!=sz) continue;
                var building=ModularBuildingGenerator.Create(p,p.style==0?brick:trim,metal,glazing[p.variant%glazing.Length],p.shop?shopEnamel[p.variant]:accent);
                if (p.shop && p.variant != 0) storefronts.Apply(building, p, brick, shopEnamel[p.variant]);
                if (p.landmark)
                    roofServices.Place(building, new Vector3(7, p.size.y + 40.24f, 5));
                else if (p.shop && p.variant != 0)
                    roofServices.Place(building, new Vector3(-7, p.size.y + .24f, -3));
                facades.Apply(building, p, i);
                MarkStatic(building);
                SceneManager.MoveGameObjectToScene(building,scene); building.transform.SetParent(sector.transform,true);
                PrefabUtility.SaveAsPrefabAssetAndConnect(building,Root+$"Prefabs/Buildings/Building_{i:00}.prefab",InteractionMode.AutomatedAction);
            }
            string path=Root+"Scenes/Sectors/"+name+".unity"; EditorSceneManager.SaveScene(scene,path); EditorSceneManager.CloseScene(scene,true);
            buildScenes.Add(new EditorBuildSettingsScene(path,true)); refs.Add(new SectorReference { scene=name,center=new Vector3(-150+sx*100,0,-150+sz*100) });
        }
        var metro = new MetroArchitecture(
            new[] {concrete,brick,riprap,brick,concrete,trim},
            new[] {glazing[0],glazing[3],glazing[1],glazing[1],glazing[2],glazing[0]},
            trim, new[] {
                Mat("Downtown skyline",new Color(.28f,.37f,.40f),"Helix/Metro silhouette"),
                Mat("Old Town skyline",new Color(.43f,.34f,.28f),"Helix/Metro silhouette"),
                Mat("Ironworks skyline",new Color(.40f,.39f,.33f),"Helix/Metro silhouette"),
                Mat("Red Zone skyline",new Color(.34f,.26f,.25f),"Helix/Metro silhouette"),
                Mat("Research skyline",new Color(.40f,.46f,.48f),"Helix/Metro silhouette"),
                Mat("Harbor skyline",new Color(.33f,.40f,.39f),"Helix/Metro silhouette"),
            });
        metro.Place(world,config.seed,refs,buildScenes,urban);
        streaming.sectors=refs.ToArray();
        EditorSceneManager.MarkSceneDirty(bootstrap); EditorSceneManager.SaveScene(bootstrap);
        EditorBuildSettings.scenes=buildScenes.Concat(EditorBuildSettings.scenes.Where(scene =>
            scene.path.StartsWith("Assets/ProjectRex/Scenes/", StringComparison.Ordinal))).ToArray();
        PlayerSettings.companyName="Helix Studio"; PlayerSettings.productName="Helix City";
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.helix.city");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS,"com.helix.city");
        File.WriteAllText("Assets/HelixCity/Documentation/GenerationReport.txt",$"Seed {config.seed}\nBuildings {plots.Count+metro.Count}\nDowntown core {plots.Count}\nExpansion shells {metro.Count}\nMetropolitan templates {MetroArchitecture.TemplateCount}\nBlocks {urban.Blocks.Count}\nLocal street links {urban.Streets.Count}\nDeveloped zone square metres {urban.Blocks.Sum(b=>b.area):0}\nDistrict expansion counts {string.Join(",",metro.Counts)}\nSectors {refs.Count}\nLayout errors {errors.Count}\nGenerated {DateTime.UtcNow:u}\nRuntime/device validation still required.\n");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EnableInputSystem();
        Debug.Log("HELIX: Generated Downtown. Open Downtown scene and press Play. Run Helix/Validate Generated Project next.");
    }
    static ReflectionProbe CreateNeighborhoodReflection(Transform world, Texture2D panorama)
    {
        string path = DowntownFacadeArt.Output + "Daylight reflection.hdr";
        if (!File.Exists(path) && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(panorama), path))
            throw new IOException("Could not create the Downtown environment reflection texture.");
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureShape != TextureImporterShape.TextureCube || importer.maxTextureSize != 512)
        {
            importer.textureShape = TextureImporterShape.TextureCube;
            importer.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            importer.maxTextureSize = 512;
            importer.sRGBTexture = false;
            importer.SaveAndReimport();
        }
        var probe = new GameObject("Downtown photographed environment").AddComponent<ReflectionProbe>();
        probe.transform.SetParent(world, false);
        probe.transform.localPosition = new Vector3(0, 36, 0);
        probe.size = new Vector3(300, 100, 300);
        probe.mode = ReflectionProbeMode.Custom;
        probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
        probe.intensity = .55f;
        return probe;
    }
    static void ConfigurePipeline()
    {
        string rendererPath=Root+"Settings/MobileRenderer.asset", pipelinePath=Root+"Settings/MobileURP.asset";
        var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
        if(!renderer) { renderer=ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(renderer,rendererPath); }
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
        if(!pipeline)
        {
            pipeline=UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline,pipelinePath);
        }
        else
        {
            var serialized=new SerializedObject(pipeline);
            var renderers=serialized.FindProperty("m_RendererDataList");
            if(renderers==null) throw new InvalidOperationException("URP renderer list is unavailable.");
            renderers.arraySize=1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue=renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        pipeline.msaaSampleCount=2; pipeline.shadowDistance=65;
        GraphicsSettings.defaultRenderPipeline=pipeline; QualitySettings.renderPipeline=pipeline;
    }
    static void MarkStatic(GameObject root)
    {
        const StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
        foreach (var item in root.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(item.gameObject, flags);
    }

    static void EnableInputSystem()
    {
        var settings=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if(settings.Length==0) throw new InvalidOperationException("Project settings asset is unavailable.");
        var serialized=new SerializedObject(settings[0]);
        var active=serialized.FindProperty("activeInputHandler");
        if(active==null) throw new InvalidOperationException("Unity Input System setting is unavailable.");
        active.intValue=1;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static Material UrbanMat(string name, Color color, string tile, Vector2 metres, float smoothness)
    {
        var material = Mat(name, color, "Helix/Urban Surface");
        UrbanMaterialTiles.Apply(material, tile, metres, smoothness);
        return material;
    }

    static void Roads(Transform parent,Material white,Material signalRed,Material signalAmber,Material signalGreen)
    {
        // The north–south strips own the intersections. East–west strips meet their edges.
        foreach (float road in WorldConfiguration.Roads)
        {
            MarkStatic(Geometry.Box("North–south carriageway", parent, new Vector3(road, .015f, 0),
                new Vector3(20, .03f, 380), asphalt));
            for (int segment = 0; segment < 3; segment++)
                MarkStatic(Geometry.Box("East–west carriageway", parent,
                    new Vector3(-120 + segment * 120, .015f, road), new Vector3(100, .03f, 20), asphalt));
        }
        var yellow = Mat("Centre line paint", new Color(.86f,.58f,.13f));
        for(int x=0;x<3;x++) for(int z=0;z<3;z++)
            MarkStatic(Geometry.Box("Continuous block sidewalk",parent,new Vector3(-120+x*120,.1f,-120+z*120),new Vector3(100,.2f,100),concrete));
        foreach(float r in WorldConfiguration.Roads)
        {
            for(float t=-175;t<=175;t+=5)
            {
                bool intersection=false; foreach(float cross in WorldConfiguration.Roads) if(Mathf.Abs(t-cross)<13) intersection=true;
                if(intersection) continue;
                MarkStatic(Geometry.Box("Lane dash",parent,new Vector3(r,.045f,t),new Vector3(.16f,.015f,2.6f),yellow,false));
                MarkStatic(Geometry.Box("Lane dash",parent,new Vector3(t,.045f,r),new Vector3(2.6f,.015f,.16f),yellow,false));
            }
            foreach(float s in WorldConfiguration.Roads)
            {
                for(int stripe=-3;stripe<=3;stripe++) for(int side=-1;side<=1;side+=2)
                {
                    MarkStatic(Geometry.Box("Crosswalk",parent,new Vector3(r+stripe*1.3f,.05f,s+side*8),new Vector3(.65f,.02f,2.5f),white,false));
                    MarkStatic(Geometry.Box("Crosswalk",parent,new Vector3(r+side*8,.05f,s+stripe*1.3f),new Vector3(2.5f,.02f,.65f),white,false));
                }
                for(int side=-1;side<=1;side+=2)
                {
                    MarkStatic(Geometry.Box("Signal mast",parent,new Vector3(r+side*11,2.5f,s+side*11),new Vector3(.18f,5,.18f),metal));
                    for(int axis=0;axis<2;axis++)
                    {
                        var head=Geometry.Box("Traffic signal head",parent,new Vector3(r+side*11+axis*.5f,4.8f,s+side*11),new Vector3(.55f,1.25f,.48f),metal,false);
                        var signal=head.AddComponent<TrafficSignalController>(); signal.northSouth=axis==0;
                        signal.redLamp=SignalLens(head.transform,"Red lens",.36f,signalRed);
                        signal.amberLamp=SignalLens(head.transform,"Amber lens",0,signalAmber);
                        signal.greenLamp=SignalLens(head.transform,"Green lens",-.36f,signalGreen);
                    }
                }
            }
            for(float t=-150;t<=150;t+=60)
            {
                MarkStatic(Geometry.Box("Streetlight",parent,new Vector3(r+11,3,t),new Vector3(.18f,6,.18f),metal));
                MarkStatic(Geometry.Box("Lamp head",parent,new Vector3(r+10,6,t),new Vector3(2,.2f,.6f),white,false));
                // Emissive looking geometry only: no per-prop dynamic lights.
            }
        }
    }
    static void AddPlazaStreet(Transform parent, Material white, AvenueTreeKit trees)
    {
        var curb = UrbanMat("Plaza granite curb", new Color(.52f,.52f,.48f), "Paving", new Vector2(4,4), .26f);
        var patch = UrbanMat("Repaired asphalt", new Color(.145f,.15f,.15f), "Asphalt", new Vector2(1.4f,1.4f), .13f);
        var dark = Mat("Street cast iron", new Color(.13f,.16f,.17f));
        var timber = Mat("Street oiled wood", new Color(.38f,.22f,.11f));
        var soil = Mat("Planter soil", new Color(.24f,.16f,.10f));
        var lamp = SignalMaterial("Warm plaza diffuser", new Color(.9f,.68f,.41f));
        lamp.SetColor("_EmissionColor", new Color(.75f,.40f,.15f));

        var street = new GameObject("Switchback Street streetscape").transform;
        street.SetParent(parent, false);
        PlazaStreetDressing.Place(street, white, curb, patch, dark, timber, soil, trees, lamp);
        MarkStatic(street.gameObject);
    }

    static Material SignalMaterial(string name,Color color)
    {
        var material=Mat(name,color);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor",Color.black);
        return material;
    }

    static Renderer SignalLens(Transform head,string name,float vertical,Material material)
    {
        var lens=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lens.name=name;
        lens.transform.SetParent(head,false);
        lens.transform.localPosition=new Vector3(0,vertical,.253f);
        lens.transform.localScale=new Vector3(.29f,.29f,.11f);
        UnityEngine.Object.DestroyImmediate(lens.GetComponent<Collider>());
        lens.GetComponent<Renderer>().sharedMaterial=material;
        return lens.GetComponent<Renderer>();
    }

    static void Population(Transform parent,WorldConfiguration config)
    {
        new HelixCity.EditorArt.PopulationArt().Populate(parent,config);
    }
    [MenuItem("Helix/Build Android Development APK")]
    public static void BuildAndroid()
    {
        var enabled=new List<string>();
        foreach(var scene in EditorBuildSettings.scenes) if(scene.enabled) enabled.Add(scene.path);
        if(enabled.Count==0) throw new InvalidOperationException("Generate Downtown before building.");
        Directory.CreateDirectory("Builds");
        if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))
            throw new InvalidOperationException("Could not activate the Android build target.");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle=false;
        var options=new BuildPlayerOptions
        {
            scenes=enabled.ToArray(),
            locationPathName="Builds/HelixCity-Android.apk",
            target=BuildTarget.Android,
            options=BuildOptions.Development | BuildOptions.CompressWithLz4
        };
        var report=BuildPipeline.BuildPlayer(options);
        if(report.summary.result!=BuildResult.Succeeded)
            throw new InvalidOperationException("Android build failed: "+report.summary.result+". Check the Editor build log.");
        Debug.Log($"HELIX Android APK built at {options.locationPathName} ({report.summary.totalSize/1048576} MB, {report.summary.totalTime}).");
    }

    [MenuItem("Helix/Validate Generated Project")]
    public static void Validate()
    {
        var config=AssetDatabase.LoadAssetAtPath<WorldConfiguration>(Root+"Settings/World.asset");
        if(!config) throw new InvalidOperationException("Generate first");
        var errors=MetroPlan.Validate();
        var urban = UrbanSubdivision.Build(config.seed);
        errors.AddRange(urban.Validate());
        for(int seed=-50;seed<50;seed++)
            errors.AddRange(CityLayout.Validate(CityLayout.Create(seed)));
        var plots=CityLayout.Create(config.seed);
        var repeated=CityLayout.Create(config.seed);
        if(plots.Count!=32) errors.Add("Expected 32 reserved building plots, got "+plots.Count);
        for(int i=0;i<plots.Count;i++)
            if(plots[i].center!=repeated[i].center || plots[i].size!=repeated[i].size || plots[i].variant!=repeated[i].variant)
                errors.Add("Seed "+config.seed+" did not reproduce plot "+i);
        var towerStyles=new HashSet<int>();
        foreach(var plot in plots) if(!plot.shop && !plot.landmark) towerStyles.Add(plot.variant);
        if(towerStyles.Count!=9) errors.Add("The slice does not include all nine tower silhouettes.");
        foreach(var scene in EditorBuildSettings.scenes) if(!File.Exists(scene.path)) errors.Add("Missing scene "+scene.path);
        var guids=AssetDatabase.FindAssets("t:Prefab",new[]{Root+"Prefabs"});
        foreach(string guid in guids)
        {
            var go=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if(go.GetComponentsInChildren<Collider>().Length==0) errors.Add(go.name+": no collision");
            foreach(var renderer in go.GetComponentsInChildren<Renderer>()) foreach(var mat in renderer.sharedMaterials)
                if(!mat || !mat.shader || !mat.shader.isSupported) errors.Add(go.name+": missing/unsupported material");
        }
        var kitAssets = AssetDatabase.FindAssets("t:Mesh", new[] { EnvironmentMesh.Folder });
        if (kitAssets.Length != 12) errors.Add($"Expected 12 baked pilot meshes, found {kitAssets.Length}.");
        foreach (string id in kitAssets)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(id));
            if (!mesh || mesh.vertexCount == 0) { errors.Add("Missing or empty pilot mesh " + id); continue; }
            var uvs = mesh.uv;
            if (uvs.Length != mesh.vertexCount) errors.Add(mesh.name + ": incomplete UVs");
            foreach (Vector2 uv in uvs)
                if (float.IsNaN(uv.x) || float.IsInfinity(uv.x) || float.IsNaN(uv.y) || float.IsInfinity(uv.y))
                { errors.Add(mesh.name + ": invalid UVs"); break; }
            for (int slot = 0; slot < mesh.subMeshCount; slot++)
                if (mesh.GetIndexCount(slot) == 0) errors.Add(mesh.name + ": empty material slot " + slot);
        }
        if(errors.Count>0) throw new InvalidOperationException(string.Join("\n",errors));
        Debug.Log($"HELIX static validation passed: 100 deterministic layouts, {guids.Length} building prefabs, {kitAssets.Length} pilot meshes and {EditorBuildSettings.scenes.Length} scenes. Play-mode/mobile validation is separate.");
    }
}
