using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectRex
{
    public sealed class RexTraversalEffects : MonoBehaviour
    {
        TrailRenderer trail;
        ParticleSystem dust;

        public void Initialize(Material particleMaterial)
        {
            if (!particleMaterial) return;

            var anchor=new GameObject("Copper traversal trail");
            anchor.transform.SetParent(transform,false);
            anchor.transform.localPosition=new Vector3(0,.82f,-.20f);
            trail=anchor.AddComponent<TrailRenderer>();
            trail.sharedMaterial=particleMaterial;
            trail.shadowCastingMode=ShadowCastingMode.Off;
            trail.receiveShadows=false;
            trail.time=.29f;
            trail.minVertexDistance=.17f;
            trail.startWidth=.17f;
            trail.endWidth=.012f;
            trail.startColor=new Color(1,.32f,.15f,.56f);
            trail.endColor=new Color(.50f,.085f,.041f,0);
            trail.emitting=false;

            var emitter=new GameObject("Traversal foot dust");
            emitter.transform.SetParent(transform,false);
            emitter.transform.localPosition=new Vector3(0,.08f,-.19f);
            dust=emitter.AddComponent<ParticleSystem>();
            dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=dust.main;
            main.playOnAwake=false;
            main.loop=true;
            main.maxParticles=28;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.18f,.36f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.4f,1.4f);
            main.startSize=new ParticleSystem.MinMaxCurve(.08f,.23f);
            main.startColor=new Color(.65f,.48f,.34f,.25f);
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=dust.shape;
            shape.shapeType=ParticleSystemShapeType.Cone;
            shape.angle=43;
            shape.radius=.27f;
            shape.rotation=new Vector3(-90,0,0);
            var emission=dust.emission;
            emission.rateOverTime=0;
            var renderer=emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=particleMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            dust.Play();
        }

        public void SetMotion(RexTraversalController.Mode state, float speed, bool grounded)
        {
            if (!trail) return;
            bool fast=state==RexTraversalController.Mode.SuperSprint && speed>9;
            trail.emitting=fast || state==RexTraversalController.Mode.AirDash;
            var emission=dust.emission;
            emission.rateOverTime=fast && grounded ? 17 : 0;
        }

        public void Land()
        {
            if (dust) dust.Emit(12);
        }

        public void Clear()
        {
            if (trail) trail.Clear();
            if (dust) dust.Clear();
        }
    }
}
