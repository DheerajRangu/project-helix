using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace HelixCity
{
    public sealed class EnvironmentController : MonoBehaviour
    {
        public WorldConfiguration configuration;
        public Light sun;
        public Light[] plazaLights;
        public ReflectionProbe neighborhoodReflection;
        public float hour=17;
        public bool overcast;
        public int quality=1;
        public float fps;
        float smoothed=.033f;
        void Start() { hour=configuration.startHour; SetQuality(quality); }
        public void SetQuality(int value)
        {
            quality = Mathf.Clamp(value, 0, 2);
            Application.targetFrameRate = quality == 2 && !Application.isMobilePlatform ? 60 : 30;
            QualitySettings.shadows=quality==0?UnityEngine.ShadowQuality.Disable:UnityEngine.ShadowQuality.All;
            QualitySettings.shadowDistance=quality==0?0:quality==1?65:120;
            QualitySettings.globalTextureMipmapLimit=quality==0?1:0;
            if(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
                {
                pipeline.renderScale=quality==0?.65f:quality==1?.85f:1;
                pipeline.shadowDistance=quality==0?0:quality==1?65:120;
            }
        }
        void Update()
        {
            hour=Mathf.Repeat(hour+Time.deltaTime*24/(Mathf.Max(1,configuration.dayMinutes)*60),24);
            float daylight=Mathf.Clamp01(Mathf.Sin((hour-6)/24*Mathf.PI*2)*2);
            float solarAngle = (hour - 6) * 15;
            sun.transform.rotation = Quaternion.Euler(Mathf.Max(12, Mathf.Sin(solarAngle * Mathf.Deg2Rad) * 58),
                Mathf.Lerp(55, -50, Mathf.InverseLerp(6, 18, hour)), 0);
            Color daytimeSun = overcast ? new Color(.89f,.92f,.95f) : new Color(1,.93f,.80f);
            Color daytimeAmbient = overcast ? new Color(.57f,.59f,.60f) : new Color(.64f,.66f,.68f);
            sun.intensity=Mathf.Lerp(.16f,overcast?.62f:1.26f,daylight);
            sun.color=Color.Lerp(new Color(.47f,.53f,.65f),daytimeSun,daylight);
            RenderSettings.ambientLight=Color.Lerp(new Color(.22f,.24f,.30f),daytimeAmbient,daylight);
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=overcast?.00142f:.00044f;
            RenderSettings.fogColor=Color.Lerp(new Color(.039f,.046f,.062f),overcast?new Color(.45f,.47f,.48f):new Color(.58f,.63f,.66f),daylight);
            if (Camera.main) Camera.main.backgroundColor=RenderSettings.fogColor;
            if (neighborhoodReflection) neighborhoodReflection.intensity = Mathf.Lerp(.045f, overcast ? .24f : .55f, daylight);
            if (plazaLights != null)
                foreach (var fixture in plazaLights)
                    if (fixture) fixture.intensity = (1 - daylight) * (quality == 0 ? 0 : 4.5f);
            Shader.SetGlobalFloat("_HelixNight",1-daylight);
            Shader.SetGlobalVector("_HelixSun", -sun.transform.forward);
            Shader.SetGlobalFloat("_HelixCloud", overcast ? 1 : .32f);
            Shader.SetGlobalFloat("_HelixDamp", overcast ? .85f : .16f);
            Shader.SetGlobalFloat("_HelixWaterQuality",quality);
            smoothed=Mathf.Lerp(smoothed,Time.unscaledDeltaTime,.04f); fps=1/Mathf.Max(.001f,smoothed);
        }
    }
}
