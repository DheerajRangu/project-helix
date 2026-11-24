using UnityEngine;
namespace HelixCity
{
    public sealed class RouteAgent : MonoBehaviour
    {
        public Vector3[] route;
        public float speed=7;
        public bool pedestrian;
        public bool usesDowntownSignals = true;
        public Transform simulationFocus;
        public int next;
        readonly RaycastHit[] hits=new RaycastHit[12];
        void Update()
        {
            if (simulationFocus)
            {
                var offset=simulationFocus.position-transform.position;
                offset.y=0;
                if(offset.sqrMagnitude>175*175) return;
            }
            if(route==null || route.Length<2) return;
            Vector3 delta=route[next]-transform.position;
            if(delta.magnitude<.25f) { next=(next+1)%route.Length; delta=route[next]-transform.position; }
            if(delta.sqrMagnitude<.001f) return;
            var dir=delta.normalized;
            if(!pedestrian)
            {
                bool ns=Mathf.Abs(dir.z)>.5f;
                // All intersections share a synchronized two-phase controller with all-red clearance.
                if (usesDowntownSignals) foreach(float r in WorldConfiguration.Roads)
                {
                    float ahead=ns?(r-transform.position.z)*Mathf.Sign(dir.z):(r-transform.position.x)*Mathf.Sign(dir.x);
                    if(ahead>10 && ahead<15 && !TrafficSignalController.Green(ns)) return;
                }
                int n=Physics.SphereCastNonAlloc(transform.position+Vector3.up*.85f,.3f,dir,hits,5,~0,QueryTriggerInteraction.Ignore);
                for(int i=0;i<n;i++) if(!hits[i].transform.IsChildOf(transform) &&
                    !(hits[i].normal.y > .65f && hits[i].collider.GetComponent<SurfaceMetadata>()?.kind == SurfaceKind.Ground)) return;
            }
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(dir),
                (pedestrian?410:185)*Time.deltaTime);
            transform.position=Vector3.MoveTowards(transform.position,route[next],speed*Time.deltaTime);
        }
    }
}
