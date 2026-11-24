using UnityEngine;
namespace HelixCity
{
    public sealed class ThirdPersonCameraController : MonoBehaviour
    {
        public Transform target;
        public MobileInputController input;
        public float distance=8;
        float yaw=25, pitch=6;
        readonly RaycastHit[] hits=new RaycastHit[24];
        void LateUpdate()
        {
            if(!target) return;
            yaw+=input.Look.x; pitch=Mathf.Clamp(pitch-input.Look.y,-25,70);
            Quaternion rotation=Quaternion.Euler(pitch,yaw,0);
            Vector3 pivot=target.position+Vector3.up*1.6f;
            Vector3 direction=rotation*Vector3.back;
            float safe=distance;
            int n=Physics.SphereCastNonAlloc(pivot,.22f,direction,hits,distance,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++) if(!hits[i].transform.IsChildOf(target)) safe=Mathf.Min(safe,Mathf.Max(.35f,hits[i].distance-.15f));
            transform.SetPositionAndRotation(pivot+direction*safe,rotation);
        }
    }
}
