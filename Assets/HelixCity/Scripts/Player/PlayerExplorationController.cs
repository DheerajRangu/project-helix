using UnityEngine;
using UnityEngine.InputSystem;
namespace HelixCity
{
    [RequireComponent(typeof(CharacterController), typeof(MobileInputController))]
    public sealed class PlayerExplorationController : MonoBehaviour
    {
        public WorldConfiguration configuration;
        public Transform cameraRig;
        public Vector3 respawnPosition = new Vector3(0, 3, -52);
        public bool flight;
        CharacterController controller;
        MobileInputController input;
        float vertical;
        public void Teleport(Vector3 p) { controller.enabled=false; transform.position=p; vertical=0; controller.enabled=true; }
        void Awake() { controller=GetComponent<CharacterController>(); input=GetComponent<MobileInputController>(); }
        void Update()
        {
            if(Debug.isDebugBuild && Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame) flight=!flight;
            Vector3 f=cameraRig.forward; f.y=0; f.Normalize(); Vector3 r=cameraRig.right; r.y=0; r.Normalize();
            Vector3 motion=f*input.Move.y+r*input.Move.x;
            if(motion.sqrMagnitude>.01f) transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(motion),Time.deltaTime*12);
            float speed=input.Sprint?configuration.sprintSpeed:configuration.walkSpeed;
            if(flight && Debug.isDebugBuild) { vertical=input.Ascend?15:0; speed*=3; }
            else { if(controller.isGrounded && vertical<0) vertical=-2; if(input.Jump && controller.isGrounded) vertical=8; vertical-=22*Time.deltaTime; }
            controller.Move((motion*speed+Vector3.up*vertical)*Time.deltaTime);
            if(transform.position.y < -15) Teleport(respawnPosition);
        }
    }
}
