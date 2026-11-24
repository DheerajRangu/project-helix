using System;
using System.Collections;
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
    const string Output = "Screenshots/Phase3";
    static IEnumerator sequence;
    static int frame = -1;
    static double timeout;

    static HelixPhase3Capture()
    {
        if (SessionState.GetBool(Key, false))
        {
            timeout = EditorApplication.timeSinceStartup + 180;
            EditorApplication.update += Tick;
        }
    }

    public static void Run()
    {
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
            if (sequence == null) sequence = Capture();
            if (!sequence.MoveNext()) Finish(0);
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
