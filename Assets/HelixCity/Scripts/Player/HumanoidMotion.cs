using UnityEngine;

namespace HelixCity
{
    [RequireComponent(typeof(Animator))]
    public sealed class HumanoidMotion : MonoBehaviour
    {
        static readonly int Speed=Animator.StringToHash("Speed");
        static readonly int Vertical=Animator.StringToHash("Vertical");
        static readonly int Grounded=Animator.StringToHash("Grounded");
        Animator animator;
        CharacterController motor;
        Vector3 previous;
        void Awake()
        {
            animator=GetComponent<Animator>();
            motor=GetComponentInParent<CharacterController>();
        }
        void OnEnable() => previous=transform.position;
        void Update()
        {
            float dt=Time.deltaTime;
            if(dt<.0001f) return;
            Vector3 displacement=transform.position-previous;
            previous=transform.position;
            if(displacement.sqrMagnitude>4) displacement=Vector3.zero;
            animator.SetFloat(Speed,new Vector2(displacement.x,displacement.z).magnitude/dt,.12f,dt);
            animator.SetFloat(Vertical,displacement.y/dt);
            animator.SetBool(Grounded,!motor || motor.isGrounded);
        }
    }
}
