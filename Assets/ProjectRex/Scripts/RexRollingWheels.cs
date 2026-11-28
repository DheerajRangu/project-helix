using UnityEngine;

namespace ProjectRex
{
    internal sealed class RexRollingWheels : MonoBehaviour
    {
        [SerializeField] Transform[] pivots;
        [SerializeField] float[] radii;
        Vector3 previousPosition;
        float travel;

        public void Initialize(Transform[] transforms, RexNeighborhood.Wheel[] references)
        {
            pivots = transforms;
            radii = new float[references.Length];
            for (int i=0;i<references.Length;i++) radii[i]=references[i].radius;
        }

        void OnEnable() => previousPosition = transform.position;

        void LateUpdate()
        {
            Vector3 movement = transform.position-previousPosition;
            previousPosition = transform.position;
            if (pivots == null || movement.sqrMagnitude>9 || movement.sqrMagnitude<.000001f) return;

            travel += Vector3.Dot(movement,transform.forward);
            for (int i=0;i<pivots.Length;i++)
                pivots[i].localRotation = Quaternion.AngleAxis(Mathf.Repeat(travel/radii[i]*Mathf.Rad2Deg,360),Vector3.right);
        }
    }
}
