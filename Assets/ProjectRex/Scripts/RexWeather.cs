using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectRex
{
    internal sealed class RexWeather : MonoBehaviour
    {
        static readonly string[] Forecasts={"Afternoon","Sunset","Night","Monsoon"};
        RexWorld world;
        Camera view;
        ParticleSystem rain;
        AudioSource market, coast;
        int preset;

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
        }

        AudioSource Bed(string name, AudioClip clip)
        {
            if (!clip) return null;
            var obj=new GameObject(name);
            obj.transform.SetParent(transform,false);
            var source=obj.AddComponent<AudioSource>();
            source.clip=clip;
            source.loop=true;
            source.spatialBlend=0;
            source.volume=0;
            source.Play();
            return source;
        }

        void LateUpdate()
        {
            if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
                Apply((preset+1)%Forecasts.Length);
            rain.transform.position=view.transform.position+Vector3.up*8f;
            var district=world.Layout.DistrictAt(RexLayout.Flat(world.Player.position)).id;
            if (market) market.volume=Mathf.MoveTowards(market.volume,district=="D05"?.34f:.04f,Time.deltaTime*.20f);
            if (coast) coast.volume=Mathf.MoveTowards(coast.volume,district=="D07"||district=="D08"?.36f:0,Time.deltaTime*.18f);
            if (preset==3)
            {
                float flash=Mathf.Repeat(Time.time,24);
                if (flash>12.6f && flash<12.85f)
                    world.Environment.sun.intensity+=Mathf.Sin((flash-12.6f)*Mathf.PI/.25f)*2.3f;
            }
        }

        void OnGUI()
        {
            if (rain && GUI.Button(new Rect(13,15,146,25),Forecasts[preset]+"  ·  Weather (T)"))
                Apply((preset+1)%Forecasts.Length);
        }

        void Apply(int next)
        {
            preset=next;
            world.Environment.hour=next==0?15.25f:next==1?17.65f:next==2?22.5f:14.2f;
            world.Environment.overcast=next==3;
            if (next==3) rain.Play();
            else rain.Stop(true,ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
