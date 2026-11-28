using UnityEngine;

namespace ProjectRex
{
    internal sealed class RexRollingWheels : MonoBehaviour
    {
        Transform[] pivots;
        RexNeighborhood.Wheel[] wheels;
        Vector3 previousPosition;
        float travel;

        public void Initialize(Transform[] transforms, RexNeighborhood.Wheel[] references)
        {
            pivots = transforms;
            wheels = references;
        }

        void OnEnable() => previousPosition = transform.position;

        void LateUpdate()
        {
            Vector3 movement = transform.position-previousPosition;
            previousPosition = transform.position;
            if (pivots == null || movement.sqrMagnitude>9 || movement.sqrMagnitude<.000001f) return;

            travel += Vector3.Dot(movement,transform.forward);
            for (int i=0;i<pivots.Length;i++)
                pivots[i].localRotation = Quaternion.AngleAxis(Mathf.Repeat(travel/wheels[i].radius*Mathf.Rad2Deg,360),Vector3.right);
        }
    }
}
