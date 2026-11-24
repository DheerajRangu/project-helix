using UnityEngine;

namespace HelixCity
{
    public sealed class VehicleWheels : MonoBehaviour
    {
        public Transform[] wheels;
        public bool[] steering;
        public float radius=.33f;
        Quaternion[] rest;
        Vector3 previous;
        float heading, phase, steer;
        void Awake()
        {
            rest=new Quaternion[wheels.Length];
            for(int i=0;i<wheels.Length;i++) rest[i]=wheels[i].localRotation;
        }
        void OnEnable()
        {
            previous=transform.position;
            heading=transform.eulerAngles.y;
        }
        void LateUpdate()
        {
            Vector3 motion=transform.position-previous;
            previous=transform.position;
            float current=transform.eulerAngles.y;
            float change=Mathf.DeltaAngle(heading,current);
            heading=current;
            if(motion.sqrMagnitude>4) return;
            phase=Mathf.Repeat(phase+Vector3.Dot(motion,transform.forward)*Mathf.Rad2Deg/radius,360);
            steer=Mathf.Lerp(steer,Mathf.Clamp(change*8,-29,29),1-Mathf.Exp(-9*Time.deltaTime));
            for(int i=0;i<wheels.Length;i++)
                wheels[i].localRotation=Quaternion.AngleAxis(steering[i]?steer:0,Vector3.up)*
                    rest[i]*Quaternion.AngleAxis(phase,Vector3.right);
        }
    }
}
