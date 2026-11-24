using UnityEngine;

namespace HelixCity
{
    public sealed class ObservationLift : MonoBehaviour
    {
        public static ObservationLift Active { get; private set; }
        public Vector3 streetStop;
        public Vector3 roofStop;
        const float ReachSquared = 3.2f * 3.2f;

        public Vector3 StreetPosition => transform.TransformPoint(streetStop);
        public Vector3 RoofPosition => transform.TransformPoint(roofStop);

        void OnEnable() => Active = this;

        void OnDisable()
        {
            if (Active == this) Active = null;
        }

        public bool IsNearStreet(Vector3 position) => (position - StreetPosition).sqrMagnitude <= ReachSquared;
        public bool IsNearRoof(Vector3 position) => (position - RoofPosition).sqrMagnitude <= ReachSquared;

        public bool TryRide(PlayerExplorationController player)
        {
            if (!player) return false;
            Vector3 position = player.transform.position;
            if (IsNearStreet(position)) player.Teleport(RoofPosition);
            else if (IsNearRoof(position)) player.Teleport(StreetPosition);
            else return false;
            return true;
        }
    }
}
