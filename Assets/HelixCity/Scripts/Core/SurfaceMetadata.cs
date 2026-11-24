using UnityEngine;
namespace HelixCity
{
    public enum SurfaceKind { Ground, Climbable, Roof, Water, Restricted }
    public sealed class SurfaceMetadata : MonoBehaviour
    {
        public SurfaceKind kind;
        public bool wallRunnable;
        public bool grappleCompatible;
    }
}
