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

[InitializeOnLoad]
public static class HelixPhase3Capture
{
    const string Key = "Helix.Phase3.Capture";
    const string MetroKey = "Helix.Phase4.Capture";
    static bool metro;
    static bool urban;
    const string UrbanKey="Helix.Phase5.Capture";
    static string Output => urban ? "Screenshots/Phase5" : metro ? "Screenshots/Phase4" : "Screenshots/Phase3";
    static readonly Stack<IEnumerator> sequence = new();
    static AsyncOperation pendingScene;
    static int frame = -1;
    static double timeout;

    static HelixPhase3Capture()
    {
        if (SessionState.GetBool(Key, false))
        {
            metro = SessionState.GetBool(MetroKey,false);
            urban = SessionState.GetBool(UrbanKey,false);
            timeout = EditorApplication.timeSinceStartup + 180;
            EditorApplication.update += Tick;
        }
    }

    public static void Run() => Begin(false);
    public static void RunMetropolis() => Begin(true);
    public static void RunNeighborhoods() => Begin(true,true);

    static void Begin(bool captureMetro,bool captureUrban=false)
    {
        metro = captureMetro; urban=captureUrban;
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the capture from a separate batch Editor.");
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            throw new InvalidOperationException("The Unity capture requires a graphics device.");
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene("Assets/HelixCity/Scenes/Downtown.unity", OpenSceneMode.Single);
        for (int x = 0; x < 4; x++)
            for (int z = 0; z < 4; z++)
                EditorSceneManager.OpenScene($"Assets/HelixCity/Scenes/Sectors/Sector_{x}_{z}.unity", OpenSceneMode.Additive);
        Object.FindFirstObjectByType<ChunkStreamingController>().gameObject.SetActive(false);
        SessionState.SetBool(Key, true);
        SessionState.SetBool(MetroKey,metro);
        SessionState.SetBool(UrbanKey,urban);
        timeout = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup > timeout)
        {
            Debug.LogError("Timed out waiting for the benchmark captures.");
            Finish(1);
            return;
        }
        if (!Application.isPlaying || Time.frameCount < 8 || frame == Time.frameCount) return;
        frame = Time.frameCount;
        try
        {
            if (pendingScene != null && !pendingScene.isDone) return;
            pendingScene = null;
            if (sequence.Count == 0) sequence.Push(metro ? CaptureMetropolis() : Capture());
            while (sequence.Count != 0)
            {
                var top = sequence.Peek();
                if (!top.MoveNext()) { sequence.Pop(); continue; }
                if (top.Current is IEnumerator continuation) { sequence.Push(continuation); continue; }
                pendingScene = top.Current as AsyncOperation;
                return;
            }
            Finish(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Finish(1);
        }
    }

    static void Finish(int code)
    {
        SessionState.EraseBool(Key);
        SessionState.EraseBool(MetroKey);
        SessionState.EraseBool(UrbanKey);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(code);
    }

    static IEnumerator Capture()
    {
        var camera = Camera.main;
        var environment = Object.FindFirstObjectByType<EnvironmentController>();
        environment.hour = 16;
        for (int i = 0; i < 30; i++) yield return null;
        Save(camera, "01-downtown-street");

        camera.GetComponent<ThirdPersonCameraController>().enabled = false;
        Shot(camera, "02-helix-tower", new Vector3(-138,124,-238), new Vector3(4,144,12), 65);
        Shot(camera, "03-waterfront", new Vector3(261,66,-316), new Vector3(36,82,-90), 65);
        Shot(camera, "04-downtown-aerial", new Vector3(-365,380,-365), new Vector3(0,57,0), 55);
        Shot(camera, "07-switchback-street-oblique", new Vector3(15,3.8f,-67), new Vector3(-2,2.9f,-44), 64);
        Shot(camera, "08-observation-roof", new Vector3(12.1f,283.7f,24), new Vector3(6.6f,281.2f,15.5f), 70);
        Shot(camera, "09-liberty-park", new Vector3(-100,3.3f,-137), new Vector3(-132,3.0f,-116), 66);
        Shot(camera, "10-storefront-and-parked-car", new Vector3(-17,2.6f,-75), new Vector3(-7,2.7f,-41), 58);
        var benchmarkPosition = new Vector3(15,3.8f,-67);
        var benchmarkTarget = new Vector3(-2,2.9f,-44);
        environment.SetQuality(0);
        for (int i = 0; i < 5; i++) yield return null;
        Shot(camera, "11-switchback-low", benchmarkPosition, benchmarkTarget, 64);
        environment.SetQuality(2);
        for (int i = 0; i < 5; i++) yield return null;
        Shot(camera, "12-switchback-high", benchmarkPosition, benchmarkTarget, 64);
        environment.SetQuality(1);
        Shot(camera, "13-quay-market-frontage", new Vector3(36,3.0f,-55), new Vector3(32,2.9f,-42), 64);
        environment.hour = 20;
        for (int i = 0; i < 5; i++) yield return null;
        Shot(camera, "05-downtown-after-dark", new Vector3(174,98,-244), new Vector3(-15,130,2), 63);
        Shot(camera, "06-switchback-street-after-dark", new Vector3(15,3.8f,-67), new Vector3(-2,2.9f,-44), 64);
    }

    static IEnumerator CaptureMetropolis()
    {
        var camera = Camera.main;
        var environment = Object.FindFirstObjectByType<EnvironmentController>();
        environment.hour = 16;
        for (int i=0;i<30;i++) yield return null;
        Save(camera,"01-downtown-street-matched");
        camera.GetComponent<ThirdPersonCameraController>().enabled = false;
        camera.farClipPlane = 6000;
        Shot(camera,"02-metropolis-aerial",new Vector3(375,1330,-1660),new Vector3(-210,10,88),55);
        Shot(camera,"03-downtown-aerial-matched",new Vector3(-365,380,-365),new Vector3(0,57,0),55);
        Shot(camera,"04-helix-observation-deck",new Vector3(12.1f,283.7f,24),new Vector3(6.6f,281.2f,15.5f),70);
        Shot(camera,"05-stormgate-bridge-sidewalk",new Vector3(449,8.9f,-168.8f),new Vector3(648,15,-178),65);
        Shot(camera,"06-stormgate-bridge-aerial",new Vector3(500,157,-405),new Vector3(555,11,-180),64);
        Shot(camera,"07-downtown-estuary",new Vector3(435,163,-389),new Vector3(147,55,-38),60);
        var loadedDetail = new List<SectorReference>();
        yield return DetailAt(new Vector2(-505,-589),loadedDetail);
        Shot(camera,"08-old-town-foundation",new Vector3(-665,195,-826),new Vector3(-505,11,-589),61);
        yield return DetailAt(new Vector2(1055,297),loadedDetail);
        Shot(camera,"09-ironworks-foundation",new Vector3(960,204,77),new Vector3(1055,15,297), 60);
        yield return DetailAt(new Vector2(-790,575),loadedDetail);
        Shot(camera,"10-red-zone-foundation",new Vector3(-663,190,362),new Vector3(-790,25,575),60);
        yield return DetailAt(new Vector2(-60,753),loadedDetail);
        Shot(camera,"11-blackwall-foundation",new Vector3(-204,188,510),new Vector3(-60,28,753),60);
        yield return DetailAt(new Vector2(1010,-509),loadedDetail);
        Shot(camera,"12-stormgate-harbor-foundation",new Vector3(881,187,-787),new Vector3(1010,13,-509),60);
        if (urban)
        {
            Shot(camera,"17-cargo-quay",new Vector3(1450,92,-718),new Vector3(1270,5,-645),56);
            Shot(camera,"18-downtown-block-plan",new Vector3(-140,525,316),new Vector3(-157,0,288),53);
            foreach(var name in new[]{"Liberty Square","Titan Power Station","Spine Nest","Blackwall Citadel"})
            {
                var site=GameObject.Find(name);
                if(!site) continue;
                var p=site.transform.position;
                yield return DetailAt(MetroPlan.Flat(p),loadedDetail);
                Shot(camera,name.ToLowerInvariant().Replace(' ','-'),p+new Vector3(60,48,-66),p+new Vector3(0,9,0),62);
            }
        }
        yield return ClearDetails(loadedDetail);
        Shot(camera,"13-liberty-park",new Vector3(-156,5,-136),new Vector3(-116,1.5f,-119),68);
        environment.hour=20;
        for (int i=0;i<5;i++) yield return null;
        Shot(camera,"14-metropolis-at-night",new Vector3(470,178,-485),new Vector3(68,54,13),63);
        environment.hour=15.5f;
        yield return null;
        foreach (int quality in new[]{0,2})
        {
            environment.SetQuality(quality);
            for(int i=0;i<5;i++) yield return null;
            Shot(camera,quality==0?"15-bridge-low":"16-bridge-high",
                new Vector3(449,8.9f,-168.8f),new Vector3(648,15,-178),65);
        }

    }

    static IEnumerator DetailAt(Vector2 point,List<SectorReference> loaded)
    {
        foreach (var sector in loaded)
        {
            yield return SceneManager.UnloadSceneAsync(sector.scene);
            sector.proxy.SetActive(true);
        }
        loaded.Clear();
        var streamer=Object.FindFirstObjectByType<ChunkStreamingController>(FindObjectsInactive.Include);
        foreach (var sector in streamer.sectors)
        {
            if (!sector.proxy || Vector2.Distance(point,MetroPlan.Flat(sector.center))>315) continue;
            yield return SceneManager.LoadSceneAsync(sector.scene,LoadSceneMode.Additive);
            sector.proxy.SetActive(false);
            loaded.Add(sector);
        }
    }

    static IEnumerator ClearDetails(List<SectorReference> loaded)
    {
        foreach (var sector in loaded)
        {
            yield return SceneManager.UnloadSceneAsync(sector.scene);
            sector.proxy.SetActive(true);
        }
        loaded.Clear();
    }

    static void Shot(Camera camera, string name, Vector3 position, Vector3 target, float fov)
    {
        camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
        camera.fieldOfView = fov;
        Save(camera, name);
    }

    static void Save(Camera camera, string name)
    {
        var target = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,target.width,target.height), 0,0);
            pixels.Apply();
            File.WriteAllBytes($"{Output}/{name}.png", pixels.EncodeToPNG());
            Debug.Log("HELIX screenshot " + name);
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(pixels);
        }
    }
}
