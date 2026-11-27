using System;
using System.Linq;
using UnityEngine;

namespace HelixCity
{
    public sealed class SwitchbackInfill : MonoBehaviour
    {
        public GameObject model;
        public Material atlas;
        public TextAsset layout;

        void Awake()
        {
            if (!model || !atlas || !layout)
            {
                Debug.LogError("Switchback infill requires its model, atlas and placement data.", this);
                return;
            }

            var data = JsonUtility.FromJson<Layout>(layout.text);
            if (data?.buildings == null || data.buildings.Length != 8)
            {
                Debug.LogError("Switchback placement data must contain eight buildings.", this);
                return;
            }

            var instance = Instantiate(model, transform);
            instance.name = "Switchback Avenue infill";
            var nodes = instance.GetComponentsInChildren<Transform>(true);
            var north = nodes.SingleOrDefault(node => node.name == "NorthAxis");
            var buildings = nodes.Where(node => node.name.StartsWith("Building_", StringComparison.Ordinal)).ToArray();
            if (!north || buildings.Length != 8)
            {
                Debug.LogError("Switchback infill import lost its orientation marker or building hierarchy.", this);
                Destroy(instance);
                return;
            }

            var modelNorth = Vector3.ProjectOnPlane(north.position - instance.transform.position, Vector3.up);
            if (modelNorth.sqrMagnitude < .0001f)
            {
                Debug.LogError("Switchback infill orientation marker is too close to its origin.", this);
                Destroy(instance);
                return;
            }
            instance.transform.localScale *= 10 / modelNorth.magnitude;
            instance.transform.Rotate(Vector3.up, Vector3.SignedAngle(modelNorth, Vector3.forward, Vector3.up), Space.World);

            foreach (var placement in data.buildings)
            {
                var building = buildings.SingleOrDefault(node => node.name == placement.name);
                var front = building ? building.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(node => node.name.StartsWith("Front_", StringComparison.Ordinal)) : null;
                if (!front)
                {
                    Debug.LogError($"Switchback building {placement.name} is missing its frontage marker.", this);
                    Destroy(instance);
                    return;
                }

                building.position = new Vector3(placement.x, .2f, placement.z);
                var modelFront = Vector3.ProjectOnPlane(front.position - building.position, Vector3.up);
                var streetFront = Quaternion.Euler(0, placement.yaw, 0) * Vector3.forward;
                building.Rotate(Vector3.up, Vector3.SignedAngle(modelFront, streetFront, Vector3.up), Space.World);

                var near = FindMesh(building, "Near_");
                var far = FindMesh(building, "Far_");
                var wall = FindMesh(building, "Collision_");
                if (!near || !far || !wall || !wall.sharedMesh ||
                    !near.TryGetComponent(out MeshRenderer nearRenderer) || !far.TryGetComponent(out MeshRenderer farRenderer))
                {
                    Debug.LogError($"Switchback building {building.name} is missing an imported mesh.", this);
                    Destroy(instance);
                    return;
                }

                nearRenderer.sharedMaterial = atlas;
                farRenderer.sharedMaterial = atlas;
                nearRenderer.enabled = farRenderer.enabled = true;
                if (wall.TryGetComponent(out MeshRenderer wallRenderer)) wallRenderer.enabled = false;
                wall.gameObject.AddComponent<MeshCollider>().sharedMesh = wall.sharedMesh;

                var group = building.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(.13f, new Renderer[] { nearRenderer }), new LOD(.012f, new Renderer[] { farRenderer }) });
                group.RecalculateBounds();
            }
        }

        [Serializable]
        sealed class Layout
        {
            public Placement[] buildings = Array.Empty<Placement>();
        }

        [Serializable]
        sealed class Placement
        {
            public string name = string.Empty;
            public float x, z, yaw;
        }

        static MeshFilter FindMesh(Transform building, string prefix)
        {
            return building.GetComponentsInChildren<MeshFilter>(true)
                .FirstOrDefault(mesh => mesh.name.StartsWith(prefix, StringComparison.Ordinal));
        }
    }
}
