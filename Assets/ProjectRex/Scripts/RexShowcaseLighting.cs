using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProjectRex
{
    internal sealed class RexShowcaseLighting : MonoBehaviour
    {
        static readonly Vector3[] Fixtures =
        {
            new(951.65f,9.70f,-549),new(968.36f,9.70f,-531),new(951.65f,9.70f,-513),
            new(968.36f,9.70f,-488),new(951.65f,9.70f,-470),new(968.36f,9.70f,-452),
            new(951.65f,9.70f,-434),new(968.36f,9.70f,-416),new(951.65f,9.70f,-398),
            new(889,7.75f,-411),new(899,7.75f,-392),new(922,7.75f,-413),new(922,7.75f,-393)
        };

        readonly Light[] lamps = new Light[6];
        readonly int[] nearest = new int[6];
        Vector3[] fixtures;
        RexWorld world;
        VolumeProfile profile;
        ReflectionProbe probe;
        float refresh;

        public void Initialize(RexWorld rex, Camera camera)
        {
            world = rex;
            var locations = new System.Collections.Generic.List<Vector3>(Fixtures);
            if (world.Neighborhood != null) locations.AddRange(world.Neighborhood.ShopLamps);
            fixtures = locations.ToArray();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 5;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
            var grade = profile.Add<ColorAdjustments>(true);
            grade.postExposure.value = .12f;
            grade.contrast.value = 7;
            grade.saturation.value = -6;
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = .21f;
            bloom.threshold.value = 1.28f;
            bloom.scatter.value = .48f;

            var lighting = new GameObject("Bazaar reflection and local lamps").transform;
            lighting.SetParent(transform,false);
            var reflector = new GameObject("Bazaar reflection probe");
            reflector.transform.SetParent(lighting,false);
            reflector.transform.position = new Vector3(960,8.4f,-468);
            probe = reflector.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.resolution = 64;
            probe.size = new Vector3(65,37,184);
            probe.farClipPlane = 195;
            probe.boxProjection = true;
            for (int i = 0; i < lamps.Length; i++)
            {
                var source = new GameObject($"Bazaar local lamp {i + 1}").AddComponent<Light>();
                source.transform.SetParent(lighting,false);
                source.color = new Color(1,.71f,.47f);
                source.type = LightType.Point;
                source.range = 12;
                source.shadows = LightShadows.None;
                source.intensity = 0;
                lamps[i] = source;
            }
            StartCoroutine(CaptureProbe());
        }

        IEnumerator CaptureProbe()
        {
            yield return new WaitForSeconds(1.45f);
            if (world.Environment.quality > 0)
            {
                probe.RenderProbe();
                world.Environment.neighborhoodReflection = probe;
            }
        }

        void LateUpdate()
        {
            float daylight = Mathf.Clamp01(Mathf.Sin((world.Environment.hour-6)/24*Mathf.PI*2)*2);
            int budget = world.Environment.quality==0 ? 0 : world.Environment.quality==2 && world.Neighborhood!=null ? 6 : 4;
            if (Time.unscaledTime>=refresh)
            {
                refresh=Time.unscaledTime+.40f;
                Vector3 point=world.Player.position;
                for (int i=0;i<nearest.Length;i++)
                {
                    nearest[i]=-1;
                    float closest=70*70;
                    for (int j=0;j<fixtures.Length;j++)
                    {
                        bool used=false;
                        for (int k=0;k<i;k++) used|=nearest[k]==j;
                        float distance=(fixtures[j]-point).sqrMagnitude;
                        if (used || distance>=closest) continue;
                        nearest[i]=j;
                        closest=distance;
                    }
                    if (nearest[i]>=0)
                    {
                        lamps[i].transform.position=fixtures[nearest[i]];
                        lamps[i].range=nearest[i]<Fixtures.Length?12:7;
                    }
                }
            }
            for (int i=0;i<lamps.Length;i++)
                lamps[i].intensity=nearest[i]<0 || i>=budget ? 0 : (nearest[i]<Fixtures.Length?2.8f:2.1f)*(1-daylight);
        }

        void OnDestroy()
        {
            if (profile) Destroy(profile);
        }
    }
}
