using UnityEngine;
namespace HelixCity
{
    public sealed class ThirdPersonCameraController : MonoBehaviour
    {
        public Transform target;
        public MobileInputController input;
        [Range(3.5f,8)] public float distance=5.8f;
        [Range(.45f,1.8f)] public float sensitivity=1;
        public float FieldOfViewBoost { get; set; }
        public float TraversalLift { get; set; }
        Camera lens;
        float baseFieldOfView;
        float currentDistance;
        Vector3 currentPivot;
        bool initialized;
        float yaw=25, pitch=6;
        readonly RaycastHit[] hits=new RaycastHit[24];
        public void SetStartHeading(float heading) => yaw=heading;

        void LateUpdate()
        {
            if(!target || !input) return;
            if (!initialized)
            {
                lens=GetComponent<Camera>();
                if (lens) baseFieldOfView=lens.fieldOfView;
            }
            yaw+=input.Look.x*sensitivity; pitch=Mathf.Clamp(pitch-input.Look.y*sensitivity,-25,70);
            Quaternion rotation=Quaternion.Euler(pitch,yaw,0);
            Vector3 desired=target.position+Vector3.up*(1.43f+TraversalLift);
            if(!initialized || (currentPivot-desired).sqrMagnitude>20)
            {
                initialized=true;
                currentPivot=desired;
                currentDistance=distance;
            }
            currentPivot=Vector3.Lerp(currentPivot,desired,1-Mathf.Exp(-16*Time.deltaTime));
            Vector3 pivot=currentPivot;
            Vector3 direction=rotation*Vector3.back;
            float safe=distance;
            int n=Physics.SphereCastNonAlloc(pivot,.22f,direction,hits,distance,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++) if(!hits[i].transform.IsChildOf(target)) safe=Mathf.Min(safe,Mathf.Max(.35f,hits[i].distance-.15f));
            currentDistance=safe<currentDistance?safe:Mathf.Lerp(currentDistance,safe,1-Mathf.Exp(-9*Time.deltaTime));
            if (lens && (FieldOfViewBoost>0 || Mathf.Abs(lens.fieldOfView-baseFieldOfView)>.01f))
                lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,baseFieldOfView+FieldOfViewBoost,1-Mathf.Exp(-7*Time.deltaTime));
            transform.SetPositionAndRotation(pivot+direction*currentDistance,rotation);
        }
    }
}
