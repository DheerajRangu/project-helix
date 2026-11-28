using UnityEngine;

namespace ProjectRex
{
    [DisallowMultipleComponent]
    public sealed class RexClimbable : MonoBehaviour
    {
        public string BuildingId { get; private set; }
        public BoxCollider Surface { get; private set; }

        public void Initialize(string id, BoxCollider surface)
        {
            BuildingId = id;
            Surface = surface;
        }
    }
}
