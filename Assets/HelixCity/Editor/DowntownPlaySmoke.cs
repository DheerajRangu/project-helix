using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HelixCity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Execute without -quit. A Play session crosses a domain reload, so keep the run
// request in SessionState until the simulation finishes and the report is on disk.
[InitializeOnLoad]
public static class DowntownPlaySmoke
{
    const string Pending = "Helix.DowntownPlaySmoke.Pending";
    const string ScenePath = "Assets/HelixCity/Scenes/Downtown.unity";
    const string ReportPath = "Logs/DowntownPlaySmoke.json";
    const string ImagePath = "Logs/DowntownCamera.png";

    [Serializable]
    sealed class Results
    {
        public string unityVersion;
        public bool passed;
        public string failure;
        public List<string> checks = new List<string>();
        public List<string> errors = new List<string>();
        public string capture;
    }

    static Results results;
    static IEnumerator simulation;
    static Camera captureCamera;
    static RenderTexture captureTarget;
    static double deadline;
    static int lastFrame;
    static string stage;

    static DowntownPlaySmoke()
    {
        if (SessionState.GetBool(Pending, false)) BeginMonitoring();
    }

    // Batch only: never replace an interactive user's current scene or shut down their Editor.
    public static void Run()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Start a separate batch Editor in Edit Mode.");

        Directory.CreateDirectory("Logs");
        if (File.Exists(ReportPath)) File.Delete(ReportPath);
        if (File.Exists(ImagePath)) File.Delete(ImagePath);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        SessionState.SetBool(Pending, true);
        BeginMonitoring();
        EditorApplication.EnterPlaymode();
    }

    static void BeginMonitoring()
    {
        results = new Results { unityVersion = Application.unityVersion };
        stage = "enter Play Mode";
        deadline = EditorApplication.timeSinceStartup + 180;
        lastFrame = -1;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
    }

    static void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (results.errors.Count < 12) results.errors.Add(message + "\n" + stack);
    }

    static void Tick()
    {
        try
        {
            if (results.errors.Count > 0) throw new InvalidOperationException("Unity logged an error during " + stage);
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Timed out during " + stage);
            if (!Application.isPlaying || Time.frameCount < 2 || Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            if (simulation == null) simulation = DriveScene();
            if (!simulation.MoveNext()) Finish(null);
        }
        catch (Exception e) { Finish(e.ToString()); }
    }

    static void Check(bool ok, string description)
    {
        if (!ok) throw new InvalidOperationException(description);
        results.checks.Add(description);
    }

    static bool Loaded(string name)
    {
        var scene = SceneManager.GetSceneByName(name);
        return scene.IsValid() && scene.isLoaded;
    }

    static IEnumerator DriveScene()
    {
        stage = "runtime initialization";
        var hud = Object.FindFirstObjectByType<CityHUD>();
        Check(hud && hud.environment && hud.streaming && hud.player, "Downtown bootstraps the player, environment, streamer and HUD.");
        var player = hud.player;
        var motor = player.GetComponent<CharacterController>();
        var agents = Object.FindObjectsByType<RouteAgent>(FindObjectsSortMode.None);
        var startPositions = new Vector3[agents.Length];
        for (int i = 0; i < agents.Length; i++) startPositions[i] = agents[i].transform.position;
        float startHour = hud.environment.hour;
        var humanoid=player.GetComponentInChildren<Animator>();
        Check(humanoid && humanoid.avatar && humanoid.avatar.isValid && humanoid.avatar.isHuman &&
            humanoid.runtimeAnimatorController && !humanoid.applyRootMotion,
            "The protagonist has an imported Humanoid Avatar and capsule-driven locomotion.");
        Check(Mathf.Approximately(motor.height,1.8f) && Mathf.Approximately(motor.radius,.32f),
            "The new model retains the original player capsule.");
        var wheels=new List<(Transform transform,Quaternion pose)>();
        foreach(var car in Object.FindObjectsByType<VehicleWheels>(FindObjectsSortMode.None))
            if(car.GetComponent<RouteAgent>())
                foreach(var wheel in car.wheels) wheels.Add((wheel,wheel.localRotation));
        stage = "initial sector activation and grounded spawn";
        while (!Loaded("Sector_0_0") || !Loaded("Sector_2_2") || !motor.isGrounded) yield return null;
        Check(player.transform.position.y > -1, "The explorer lands on retained Downtown ground.");
        Check(GameObject.Find("HELIX TOWER") != null, "The landmark is present in a loaded additive sector.");
        bool hasRoof = false;
        foreach (var surface in Object.FindObjectsByType<SurfaceMetadata>(FindObjectsSortMode.None))
        {
            if (surface.kind != SurfaceKind.Roof || !surface.TryGetComponent(out Collider roof)) continue;
            var top = roof.bounds.center + Vector3.up * (roof.bounds.extents.y + 2);
            if (roof.Raycast(new Ray(top, Vector3.down), out RaycastHit hit, 3) && hit.normal.y > .9f) { hasRoof = true; break; }
        }
        Check(hasRoof, "A streamed building has a collidable roof surface.");

        stage = "walking through the Input System";
        var input = player.GetComponent<MobileInputController>();
        var origin = player.transform.position;
        input.SetAutomatedInput(Vector2.up);
        while (Vector2.Distance(new Vector2(origin.x, origin.z), new Vector2(player.transform.position.x, player.transform.position.z)) < 1.5f) yield return null;
        input.SetAutomatedInput(Vector2.zero);
        Check(true, "The movement input moves the explorer at least 1.5 metres across the sidewalk.");
        Check(humanoid.GetFloat("Speed")>.6f,"Controller travel drives the imported locomotion blend tree.");
        float floor = player.transform.position.y;
        input.SetAutomatedInput(Vector2.zero, true);
        stage = "jump and landing";
        while (player.transform.position.y < floor + .35f) yield return null;
        input.SetAutomatedInput(Vector2.zero);
        while (!motor.isGrounded) yield return null;
        Check(Mathf.Abs(player.transform.position.y - floor) < .35f, "The jump input lifts the explorer and gravity returns it to the pavement.");

        stage = "opening the district map";
        hud.ToggleMap();
        Check(hud.mapOpen, "The HUD toggle opens the district map in Play Mode.");
        hud.ToggleMap();
        Check(!hud.mapOpen, "The HUD toggle closes the district map in Play Mode.");

        stage = "traffic and pedestrian movement";
        bool carMoved = false, pedestrianMoved = false;
        while (!carMoved || !pedestrianMoved)
        {
            for (int i = 0; i < agents.Length; i++)
            {
                if (Vector3.Distance(startPositions[i], agents[i].transform.position) < 1) continue;
                if (agents[i].pedestrian) pedestrianMoved = true;
                else carMoved = true;
            }
            yield return null;
        }
        Check(true, "A traffic vehicle and a sidewalk pedestrian each travel at least one metre.");
        Check(wheels.Exists(w=>w.transform && Quaternion.Angle(w.pose,w.transform.localRotation)>4),
            "A moving vehicle rotates its imported wheel pivots.");
        Check(!Mathf.Approximately(startHour, hud.environment.hour), "The world clock advances during play.");

        stage = "game camera capture";
        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
        {
            captureCamera = Camera.main;
            captureTarget = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            var request = new RenderPipeline.StandardRequest { destination = captureTarget };
            RenderPipeline.SubmitRenderRequest(captureCamera, request);
            CaptureImage();
            RestoreCamera();
        }

        stage = "observation lift round trip";
        var lift = ObservationLift.Active;
        Check(lift && !lift.TryRide(player), "The observation lift refuses riders outside its two approach areas.");
        player.Teleport(lift.StreetPosition);
        Check(lift.TryRide(player), "The observation lift carries the explorer from the plaza to the observation deck.");
        while (!motor.isGrounded) yield return null;
        Check(Vector3.Distance(player.transform.position, lift.RoofPosition) < .4f,
            "The explorer stands on the observation deck after the lift ride.");
        Check(lift.TryRide(player) && lift.IsNearStreet(player.transform.position),
            "The roof lift returns the explorer to the plaza with developer flight off.");

        stage = "streamed pilot assets and occluded sign";
        while (!Loaded("Sector_2_1")) yield return null;
        var market = GameObject.Find("Quay Market");
        Check(market && market.GetComponentInChildren<DepthSign>(), "Quay Market loads with its depth-tested sign.");
        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            CheckSignOcclusion(market.transform.Find("Street and roof detail/QUAY MARKET").GetComponent<MeshRenderer>());

        stage = "sector loading and unloading after crossing the city";
        player.Teleport(new Vector3(170, 3, 170));
        while (!Loaded("Sector_3_3") || Loaded("Sector_0_0") || !motor.isGrounded) yield return null;
        Check(player.transform.position.y > -1, "After crossing Downtown the northeast sector loads, the southwest unloads, and the explorer lands.");

        stage = "metropolitan road collision and proxy";
        var roadMesh = GameObject.Find("Metropolis carriageways").GetComponent<MeshCollider>();
        int samples = 0;
        foreach (var road in MetroPlan.Roads)
        {
            var a = MetroPlan.Nodes[road.a];
            var b = MetroPlan.Nodes[road.b];
            for (int sample = 1; sample < 8; sample++)
            {
                var point = Vector3.Lerp(a,b,sample/8f);
                if (Mathf.Max(Mathf.Abs(point.x),Mathf.Abs(point.z)) < 191) continue;
                if (!roadMesh.Raycast(new Ray(point+Vector3.up*2,Vector3.down),out var hit,4)
                    || Mathf.Abs(hit.point.y-point.y)>.15f)
                    throw new InvalidOperationException($"Road deck collider missing on link {road.a}–{road.b} at {point}.");
                samples++;
            }
        }
        Check(samples > 380, $"{samples} ray samples find continuous collidable metropolitan road surfaces.");

        SectorReference east = null;
        foreach (var sector in hud.streaming.sectors)
            if (sector.proxy && sector.center.x > 700 && Mathf.Abs(sector.center.z-MetroPlan.BridgeZ)<175
                && (east == null || sector.center.x < east.center.x)) east = sector;
        Check(east != null && east.proxy.activeSelf && !Loaded(east.scene),
            "The eastern shore skyline is visible before its detail scene loads.");

        stage = "walking across Stormgate Bridge";
        float lane = MetroPlan.BridgeZ + 11.2f;
        player.Teleport(new Vector3(MetroPlan.BridgeWest+.5f,MetroPlan.BridgeHeight(MetroPlan.BridgeWest+.5f)+.5f,lane));
        while (!motor.isGrounded) yield return null;
        input.ToggleSprint();
        bool crossingTraffic = false;
        float firstX = player.transform.position.x;
        var bridgeCar = GameObject.Find("Stormgate traffic Meridian Saloon").GetComponent<RouteAgent>();
        while (player.transform.position.x < MetroPlan.BridgeEast+2)
        {
            var position = player.transform.position;
            CheckBridgeHeight(position);
            var desired = new Vector3(1,0,Mathf.Clamp((lane-position.z)*1.6f,-.65f,.65f)).normalized;
            var forward = Vector3.ProjectOnPlane(player.cameraRig.forward,Vector3.up).normalized;
            var right = Vector3.ProjectOnPlane(player.cameraRig.right,Vector3.up).normalized;
            input.SetAutomatedInput(new Vector2(Vector3.Dot(desired,right),Vector3.Dot(desired,forward)));
            float carX = bridgeCar.transform.position.x;
            crossingTraffic |= carX > MetroPlan.BridgeEast+10;
            yield return null;
        }
        input.SetAutomatedInput(Vector2.zero);
        input.ToggleSprint();
        Check(player.transform.position.x-firstX > 250 && !player.flight,
            "The third-person explorer traverses more than 250 metres of Stormgate Bridge on foot.");
        Check(crossingTraffic,"A vehicle follows the approach and crosses Stormgate Bridge under simulation.");
        stage = "eastern shore streaming and skyline handoff";
        player.Teleport(new Vector3(817,4,MetroPlan.BridgeZ));
        while (!Loaded(east.scene) || east.proxy.activeSelf || !motor.isGrounded) yield return null;
        Check(true,"The eastern shore loads collidable building detail and hides its merged skyline proxy.");
        player.Teleport(new Vector3(0,3,-52));
        while (Loaded(east.scene) || !east.proxy.activeSelf) yield return null;
        Check(true,"The east sector unloads and its distant skyline returns.");

        stage = "local street and civic site collision";
        var urban=UrbanSubdivision.Build(hud.configuration.seed);
        var local=GameObject.Find("Neighbourhood road and sidewalk ribbons").GetComponent<MeshCollider>();
        int checkedLinks=0;
        foreach(var edge in urban.Streets)
        {
            for(int point=1;point<=3;point++)
            {
                var sample=Vector2.Lerp(edge.a,edge.b,point*.25f);
                if(!local.Raycast(new Ray(new Vector3(sample.x,2,sample.y),Vector3.down),out var hit,4)
                    || hit.point.y<.04f || hit.point.y>.16f)
                    throw new InvalidOperationException("Missing local road or junction collision at "+sample+"; hit height "+hit.point.y);
            }
            checkedLinks++;
        }
        Check(checkedLinks==urban.Streets.Count && checkedLinks>100,
            $"All {checkedLinks} local road links have collision at three points.");
        foreach(var name in new[]{"Liberty Square","Titan Power Station","Spine Nest","Blackwall Citadel","Stormgate cargo quay"})
        {
            var site=GameObject.Find(name);
            if(!site || !site.GetComponentInChildren<Collider>())
                throw new InvalidOperationException("Missing generated civic site or collision: "+name);
        }
        Check(true,"Four civic landmarks and the cargo wharf have collision.");
        var count=Object.FindObjectsByType<RouteAgent>(FindObjectsSortMode.None);
        Check(Array.Exists(count,agent=>agent.simulationFocus && !agent.pedestrian) &&
            Array.Exists(count,agent=>agent.simulationFocus && agent.pedestrian),
            "The local population contains bounded vehicle and sidewalk routes.");
    }

    static void CheckBridgeHeight(Vector3 position)
    {
        if (position.y < MetroPlan.BridgeHeight(position.x)-.75f
            || Mathf.Abs(position.z-MetroPlan.BridgeZ) > 12.6f)
            throw new InvalidOperationException("Explorer dropped below or left the bridge at " + position);
    }

    static void CheckSignOcclusion(MeshRenderer sign)
    {
        const int isolationLayer = 30;
        var originalLayer = sign.gameObject.layer;
        var cameraObject = new GameObject("Sign depth check camera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.cullingMask = 1 << isolationLayer;
        camera.fieldOfView = 35;
        camera.transform.position = sign.transform.position + Vector3.back * 5;
        camera.transform.rotation = Quaternion.identity;
        var occluder = GameObject.CreatePrimitive(PrimitiveType.Cube);
        occluder.layer = isolationLayer;
        occluder.transform.position = sign.transform.position + Vector3.back * 2;
        occluder.transform.localScale = new Vector3(12,5,.3f);
        var target = RenderTexture.GetTemporary(180, 100, 24);
        var image = new Texture2D(180,100,TextureFormat.RGB24,false);
        var previous = RenderTexture.active;
        try
        {
            sign.gameObject.layer = isolationLayer;
            occluder.SetActive(false);
            sign.enabled = false;
            var blank = Frame();
            sign.enabled = true;
            Check(Different(blank, Frame()), "The market sign renders visible glyphs with a clear line of sight.");
            occluder.SetActive(true);
            sign.enabled = false;
            var covered = Frame();
            sign.enabled = true;
            Check(!Different(covered, Frame()), "An opaque foreground object fully occludes the market sign.");
        }
        finally
        {
            sign.enabled = true;
            sign.gameObject.layer = originalLayer;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(occluder);
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(image);
        }

        Color32[] Frame()
        {
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0,0,180,100),0,0);
            image.Apply();
            return image.GetPixels32();
        }

        static bool Different(Color32[] first, Color32[] second)
        {
            for (int i = 0; i < first.Length; i++)
                if (Mathf.Abs(first[i].r - second[i].r) > 5 || Mathf.Abs(first[i].g - second[i].g) > 5
                    || Mathf.Abs(first[i].b - second[i].b) > 5) return true;
            return false;
        }
    }

    static void CaptureImage()
    {
        var previousActive = RenderTexture.active;
        var image = new Texture2D(captureTarget.width, captureTarget.height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = captureTarget;
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            image.Apply();
            var colors = new HashSet<Color32>();
            var pixels = image.GetPixels32();
            for (int i = 0; i < pixels.Length; i += 97) colors.Add(pixels[i]);
            Check(colors.Count > 16, "The gameplay camera renders a nonuniform frame.");
            File.WriteAllBytes(ImagePath, image.EncodeToPNG());
            results.capture = ImagePath;
        }
        finally { RenderTexture.active = previousActive; Object.DestroyImmediate(image); }
    }

    static void RestoreCamera()
    {
        if (captureTarget) RenderTexture.ReleaseTemporary(captureTarget);
        captureTarget = null;
    }

    static void Finish(string failure)
    {
        SessionState.EraseBool(Pending);
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        RestoreCamera();
        if (EditorApplication.isPlaying)
            Object.FindFirstObjectByType<MobileInputController>()?.ClearAutomatedInput();
        results.passed = failure == null;
        results.failure = failure;
        File.WriteAllText(ReportPath, JsonUtility.ToJson(results, true));
        Debug.Log("HELIX play smoke " + (results.passed ? "passed" : "failed during " + stage + "\n" + failure) + " — " + ReportPath);
        EditorApplication.Exit(results.passed ? 0 : 1);
    }
}
