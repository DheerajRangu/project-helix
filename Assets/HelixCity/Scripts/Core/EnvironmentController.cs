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
            sun.intensity=Mathf.Lerp(.17f,overcast?.75f:1.32f,daylight);
            sun.color=Color.Lerp(new Color(.43f,.56f,.85f),new Color(1,.88f,.71f),daylight);
            RenderSettings.ambientLight=Color.Lerp(new Color(.26f,.32f,.46f),new Color(.61f,.65f,.72f),daylight);
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=overcast?.00073f:.00023f;
            RenderSettings.fogColor=Color.Lerp(new Color(.025f,.045f,.09f),overcast?new Color(.36f,.4f,.45f):new Color(.57f,.67f,.76f),daylight);
            if (Camera.main) Camera.main.backgroundColor=RenderSettings.fogColor;
            if (neighborhoodReflection) neighborhoodReflection.intensity = Mathf.Lerp(.045f, overcast ? .24f : .55f, daylight);
            if (plazaLights != null)
                foreach (var fixture in plazaLights)
                    if (fixture) fixture.intensity = (1 - daylight) * (quality == 0 ? 0 : 4.5f);
            Shader.SetGlobalFloat("_HelixNight",1-daylight);
            Shader.SetGlobalVector("_HelixSun", -sun.transform.forward);
            Shader.SetGlobalFloat("_HelixCloud", overcast ? 1 : .32f);
            Shader.SetGlobalFloat("_HelixWaterQuality",quality);
            smoothed=Mathf.Lerp(smoothed,Time.unscaledDeltaTime,.04f); fps=1/Mathf.Max(.001f,smoothed);
        }
    }
}
