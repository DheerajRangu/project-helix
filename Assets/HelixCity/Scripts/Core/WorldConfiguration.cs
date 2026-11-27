using UnityEngine;
namespace HelixCity
{
    [CreateAssetMenu(menuName = "Helix/World Configuration")]
    public sealed class WorldConfiguration : ScriptableObject
    {
        public int seed = 17321;
        [Range(0, 40)] public int vehicles = 12;
        [Range(0, 80)] public int pedestrians = 24;
        public float loadDistance = 180;
        public float unloadDistance = 250;
        [Range(0, 24)] public float startHour = 15.75f;
        public float dayMinutes = 24;
        public float walkSpeed = 4.5f;
        public float sprintSpeed = 9;
        public static readonly float[] Roads = { -180, -60, 60, 180 };
        public static readonly string[] Districts = { "Downtown Helix", "Old Town", "Ironworks", "Red Zone", "Blackwall", "Stormgate Harbor" };
    }
}
