using HelixCity;
using UnityEngine;

namespace ProjectRex
{
    [RequireComponent(typeof(Animator))]
    internal sealed class RexCharacterAnimation : MonoBehaviour
    {
        static readonly int Speed=Animator.StringToHash("Speed");
        static readonly int Vertical=Animator.StringToHash("Vertical");
        static readonly int Grounded=Animator.StringToHash("Grounded");
        static readonly int Ground=Animator.StringToHash("Ground locomotion");
        Animator animator;
        RexTraversalController motor;
        Transform posePivot;
        float strideGain=1;

        public static void Bind(GameObject character, Transform pivot)
        {
            if (!character.TryGetComponent(out Animator animator))
                animator=character.GetComponentInChildren<Animator>();
            if (!animator) return;

            animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var legacy=animator.GetComponent<HumanoidMotion>();
            if (legacy) legacy.enabled=false;
            animator.gameObject.AddComponent<RexCharacterAnimation>().posePivot=pivot;
        }

        void Awake() => animator=GetComponent<Animator>();

        void LateUpdate()
        {
            if (!motor) motor=GetComponentInParent<RexTraversalController>();
            if (!motor || !animator.runtimeAnimatorController) return;

            var state=motor.State;
            float lean=state switch
            {
                RexTraversalController.Mode.Charging => 6+10*motor.ChargeFraction,
                RexTraversalController.Mode.SuperSprint => Mathf.InverseLerp(7,18,motor.HorizontalSpeed)*11,
                RexTraversalController.Mode.AirDash => 16,
                RexTraversalController.Mode.WallRun => 12,
                _ => 0
            };
            float settle=state==RexTraversalController.Mode.Charging ? -.11f*motor.ChargeFraction : 0;
            float blend=1-Mathf.Exp(-13*Time.deltaTime);
            posePivot.localRotation=Quaternion.Slerp(posePivot.localRotation,Quaternion.Euler(lean,0,0),blend);
            posePivot.localPosition=Vector3.up*Mathf.Lerp(posePivot.localPosition.y,settle,blend);
            bool running=state is RexTraversalController.Mode.WallRun or RexTraversalController.Mode.Rooftop;
            animator.SetBool(Grounded,motor.OnGround || running);
            animator.SetFloat(Speed,running ? 6.2f : Mathf.Min(9,motor.HorizontalSpeed),.09f,Time.deltaTime);
            animator.SetFloat(Vertical,running ? 0 : motor.VerticalSpeed,.07f,Time.deltaTime);
            float gain=animator.GetCurrentAnimatorStateInfo(0).shortNameHash==Ground &&
                state==RexTraversalController.Mode.SuperSprint ? Mathf.Clamp(motor.HorizontalSpeed/9,1,2.10f) : 1;
            strideGain=Mathf.MoveTowards(strideGain,gain,Time.deltaTime*4);
            animator.speed=strideGain;
        }
    }
}
