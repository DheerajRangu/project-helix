using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectRex
{
    public sealed class RexWeather : MonoBehaviour
    {
        static readonly string[] QualityLabels = {"Low","Medium","High"};
        static readonly string[] Forecasts={"Afternoon","Sunset","Night","Monsoon"};
        RexWorld world;
        Camera view;
        ParticleSystem rain;
        AudioSource market, coast, rainBed, thunder;
        float nextThunder, thunderSound;
        int preset;
        float rainIntensity = .78f;

        public bool RainPlaying => rain && rain.isPlaying;
        public bool RainAudible => rainBed && rainBed.isPlaying && rainBed.volume>.01f;

        public void Initialize(RexWorld rex, Camera camera, Material material)
        {
            world=rex;
            view=camera;
            var emitter=new GameObject("Local monsoon rain");
            emitter.transform.SetParent(transform,false);
            rain=emitter.AddComponent<ParticleSystem>();
            rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=rain.main;
            main.loop=true;
            main.playOnAwake=false;
            main.startLifetime=.7f;
            main.startSpeed=0;
            main.startSize=new ParticleSystem.MinMaxCurve(.012f,.032f);
            main.startColor=new Color(.7f,.82f,.86f,.62f);
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=1500;
            var shape=rain.shape;
            shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(13,.2f,13);
            var emission=rain.emission;
            emission.rateOverTime=1200;
            var wind=rain.velocityOverLifetime;
            wind.enabled=true;
            wind.space=ParticleSystemSimulationSpace.World;
            wind.x=-2.5f;
            wind.y=-16;
            wind.z=.8f;
            var renderer=emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=material;
            renderer.renderMode=ParticleSystemRenderMode.Stretch;
            renderer.cameraVelocityScale=0;
            renderer.lengthScale=5;
            renderer.velocityScale=.14f;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            market=Bed("Bazaar ambience",rex.marketAmbience);
            coast=Bed("Coastal ambience",rex.coastAmbience);
            if (rex.Neighborhood != null)
            {
                rainBed=Bed("Local rain ambience",rex.monsoonAmbience);
                thunder=Bed("Distant thunder",rex.monsoonThunder,false);
            }
        }

        AudioSource Bed(string name, AudioClip clip, bool looping=true)
        {
            if (!clip) return null;
            var obj=new GameObject(name);
            obj.transform.SetParent(transform,false);
            var source=obj.AddComponent<AudioSource>();
            source.clip=clip;
            source.loop=looping;
            source.spatialBlend=0;
            if (looping)
            {
                source.volume=0;
                source.Play();
            }
            return source;
        }

        void LateUpdate()
        {
            if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
                SetPreset((preset+1)%Forecasts.Length);
            rain.transform.position=view.transform.position+Vector3.up*8f;
            var district=world.Layout.DistrictAt(RexLayout.Flat(world.Player.position)).id;
            if (market) market.volume=Mathf.MoveTowards(market.volume,district=="D05"?.34f:.04f,Time.deltaTime*.20f);
            if (coast) coast.volume=Mathf.MoveTowards(coast.volume,district=="D07"||district=="D08"?.36f:0,Time.deltaTime*.18f);
            if (rainBed) rainBed.volume = Mathf.MoveTowards(rainBed.volume,preset==3?rainIntensity*.52f:0,Time.deltaTime*.34f);
            world.Neighborhood?.SetPuddles(preset==3 && rainIntensity>.22f);
            if (world.Neighborhood != null && preset==3)
            {
                Shader.SetGlobalFloat("_HelixDamp",Mathf.Lerp(.2f,1,rainIntensity));
                RenderSettings.fogDensity = Mathf.Lerp(.00115f,.0046f,rainIntensity);
                var emission=rain.emission;
                float budget=world.Environment.quality==0?650:world.Environment.quality==1?1150:1550;
                emission.rateOverTime=budget*rainIntensity;
                float afterFlash=Time.time-nextThunder;
                if (afterFlash>=0 && afterFlash<.25f)
                    world.Environment.sun.intensity+=Mathf.Sin(afterFlash*Mathf.PI/.25f)*rainIntensity*2.5f;
                if (Time.time>=thunderSound)
                {
                    if (thunder) thunder.PlayOneShot(thunder.clip,rainIntensity*.7f);
                    nextThunder=Time.time+Random.Range(20f,39f);
                    thunderSound=nextThunder+Random.Range(1.7f,3.4f);
                }
            }
            if (world.Neighborhood == null && preset==3)
            {
                float flash=Mathf.Repeat(Time.time,24);
                if (flash>12.6f && flash<12.85f)
                    world.Environment.sun.intensity+=Mathf.Sin((flash-12.6f)*Mathf.PI/.25f)*2.3f;
            }
        }

        void OnGUI()
        {
            if (rain && GUI.Button(new Rect(13,15,146,25),Forecasts[preset]+"  ·  Weather (T)"))
                SetPreset((preset+1)%Forecasts.Length);
            if (world.Neighborhood == null) return;

            int quality=GUI.Toolbar(new Rect(13,46,184,25),world.Environment.quality,QualityLabels);
            if (quality!=world.Environment.quality) world.Environment.SetQuality(quality);
            if (preset!=3) return;

            GUI.Label(new Rect(13,76,122,24),"Rain intensity");
            rainIntensity=GUI.HorizontalSlider(new Rect(13,101,146,18),rainIntensity,.15f,1);
        }

        public void SetPreset(int next)
        {
            if (next<0 || next>=Forecasts.Length || world==null) return;

            preset=next;
            world.Environment.hour=next==0?15.25f:next==1?17.65f:next==2?22.5f:14.2f;
            world.Environment.overcast=next==3;
            if (next==3)
            {
                rain.Play();
                nextThunder=Time.time+8;
                thunderSound=nextThunder+2.1f;
            }
            else rain.Stop(true,ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
