using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectRex
{
    public sealed class RexShowcase : IDisposable
    {
        [Serializable]
        public sealed class Layout
        {
            public int version;
            public int[] removedPlots;
            public Group[] groups;
            public Vehicle[] vehicles;
            public Building[] buildings;
            public bool westMarket;
            public float marketEntranceZ;
        }

        [Serializable]
        public sealed class Group
        {
            public string id, near, sign, far, farSign, collision, wet;
            public float x, z;
            public ColliderBox[] boxes;
        }

        [Serializable]
        public sealed class Vehicle
        {
            public string id, mesh, far;
            public float width, height, length;
        }

        [Serializable]
        public sealed class Building { public string id, name; public float x, z, width, height, depth; }

        [Serializable]
        public sealed class ColliderBox
        {
            public float x, y, z, sx, sy, sz;
        }

        readonly Layout plan;
        readonly Dictionary<string, Mesh> streets, vehicles;
        readonly Material surfaces, signage;
        readonly HashSet<int> replacedPlots;
        readonly Dictionary<string, Vehicle> fleet;
        public bool ReplacesWestMarket => plan.westMarket;
        public float MarketEntranceZ => plan.marketEntranceZ;

        public RexShowcase(TextAsset layout, TextAsset streetGeometry, TextAsset vehicleGeometry,
            Material material, Material signs)
        {
            if (!layout || !streetGeometry || !vehicleGeometry || !material || !signs)
                throw new InvalidDataException("Incomplete Bazaar Avenue source assets.");
            plan = ReadLayout(layout);
            replacedPlots = new HashSet<int>(plan.removedPlots);
            fleet = new Dictionary<string, Vehicle>();
            foreach (var vehicle in plan.vehicles) fleet.Add(vehicle.id, vehicle);
            surfaces = material;
            signage = signs;
            streets = ReadMeshes(streetGeometry);
            try
            {
                vehicles = ReadMeshes(vehicleGeometry);
                foreach (var group in plan.groups)
                {
                    Require(streets, group.near, true);
                    Require(streets, group.far, true);
                    Require(streets, group.sign, false);
                    Require(streets, group.farSign, false);
                    Require(streets, group.collision, false);
                }
                foreach (var record in plan.vehicles)
                {
                    Require(vehicles, record.mesh, true);
                    Require(vehicles, record.far, true);
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public static Layout ReadLayout(TextAsset data)
        {
            var result = JsonUtility.FromJson<Layout>(data.text);
            if (result == null || result.version != 2 || result.removedPlots == null ||
                result.groups == null || result.groups.Length == 0 || result.buildings == null ||
                result.buildings.Length != 30 || result.vehicles == null || result.vehicles.Length != 9)
                throw new InvalidDataException("Bazaar Avenue layout version or inventory is invalid.");
            return result;
        }

        static void Require(Dictionary<string, Mesh> data, string key, bool required)
        {
            if ((!string.IsNullOrEmpty(key) || required) && (string.IsNullOrEmpty(key) || !data.ContainsKey(key)))
                throw new InvalidDataException($"Missing showcase mesh {key}.");
        }

        public bool ReplacesPlot(int index) => replacedPlots.Contains(index);

        public static bool CoversAvenue(Vector2 p) => Mathf.Abs(p.x - 960) < 11 && p.y > -560 && p.y < -384;

        public void Mount(Transform parent, Rect tile, bool near)
        {
            foreach (var group in plan.groups)
            {
                if (!tile.Contains(new Vector2(group.x, group.z))) continue;
                var obj = new GameObject(group.id);
                obj.transform.SetParent(parent, false);
                if (near)
                {
                    SetLods(obj, streets, group.near, group.sign, group.far, group.farSign, surfaces, signage);
                    if (!string.IsNullOrEmpty(group.collision))
                    {
                        var ramps = new GameObject("Roof approach and link surfaces");
                        ramps.transform.SetParent(obj.transform, false);
                        ramps.AddComponent<MeshCollider>().sharedMesh = streets[group.collision];
                    }
                    foreach (var box in group.boxes ?? Array.Empty<ColliderBox>())
                    {
                        var collision = new GameObject("Simplified exterior collision");
                        collision.transform.SetParent(obj.transform, false);
                        collision.transform.position = new Vector3(box.x, box.y, box.z);
                        var bounds=collision.AddComponent<BoxCollider>();
                        bounds.size=new Vector3(box.sx,box.sy,box.sz);
                        foreach (var building in plan.buildings)
                        {
                            if (Mathf.Abs(building.x-box.x)>.04f || Mathf.Abs(building.z-box.z)>.04f ||
                                Mathf.Abs(building.depth-box.sx)>.04f || Mathf.Abs(building.width-box.sz)>.04f)
                                continue;
                            collision.AddComponent<RexClimbable>().Initialize(building.id,bounds);
                            break;
                        }
                    }
                }
                else
                {
                    MountMesh(obj.transform, streets, group.far, surfaces);
                    MountMesh(obj.transform, streets, group.farSign, signage);
                }
            }
        }

        public Vector3 MountVehicle(Transform parent, string id)
        {
            var record = fleet[id];
            SetLods(parent.gameObject, vehicles, record.mesh, null, record.far, null, surfaces, null, .055f, .006f);
            return new Vector3(record.width, record.height, record.length);
        }

        public static void SetLods(GameObject root, Dictionary<string, Mesh> data,
            string near, string sign, string far, string farSign, Material surfaces, Material signage,
            float nearLimit=.18f, float farLimit=.008f)
        {
            var nearRenderers = new List<Renderer>();
            var farRenderers = new List<Renderer>();
            AddRenderer(nearRenderers, MountMesh(root.transform, data, near, surfaces));
            AddRenderer(nearRenderers, MountMesh(root.transform, data, sign, signage));
            AddRenderer(farRenderers, MountMesh(root.transform, data, far, surfaces));
            AddRenderer(farRenderers, MountMesh(root.transform, data, farSign, signage));
            if (farRenderers.Count == 0 || nearRenderers.Count == 0) return;
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(new[] {new LOD(nearLimit, nearRenderers.ToArray()),new LOD(farLimit, farRenderers.ToArray())});
            group.RecalculateBounds();
        }

        static void AddRenderer(List<Renderer> renderers, Renderer item)
        {
            if (item) renderers.Add(item);
        }

        static MeshRenderer MountMesh(Transform parent, Dictionary<string, Mesh> data, string key, Material mat)
        {
            if (string.IsNullOrEmpty(key) || !data.TryGetValue(key, out var mesh)) return null;
            var obj = new GameObject(key);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            return renderer;
        }

        public static Dictionary<string, Mesh> ReadMeshes(TextAsset file)
        {
            if (!file) throw new ArgumentNullException(nameof(file));
            var result = new Dictionary<string, Mesh>();
            using var raw = new MemoryStream(file.bytes, false);
            using var zipped = new GZipStream(raw, CompressionMode.Decompress);
            using var reader = new BinaryReader(zipped);
            try
            {
                if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "RXP2")
                    throw new InvalidDataException("Unexpected Bazaar mesh header.");
                int count = reader.ReadInt32();
                if (count < 1 || count > 130) throw new InvalidDataException("Invalid Bazaar mesh count.");
                for (int record = 0; record < count; record++)
                {
                    int length = reader.ReadUInt16();
                    if (length <= 0 || length > 128) throw new InvalidDataException("Invalid mesh name.");
                    string name = Encoding.ASCII.GetString(reader.ReadBytes(length));
                    int vertices = reader.ReadInt32(), indices = reader.ReadInt32();
                    if (vertices < 3 || vertices > 500000 || indices < 3 || indices % 3 != 0 || indices > 1300000)
                        throw new InvalidDataException($"Invalid geometry lengths for {name}.");
                    var positions = new Vector3[vertices];
                    var normals = new Vector3[vertices];
                    var uv = new Vector2[vertices];
                    var triangles = new int[indices];
                    for (int i = 0; i < vertices; i++)
                    {
                        positions[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                        normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                        uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                    }
                    for (int i = 0; i < indices; i++)
                    {
                        triangles[i] = reader.ReadInt32();
                        if ((uint)triangles[i] >= vertices) throw new InvalidDataException($"Invalid index in {name}.");
                    }

                    var mesh = new Mesh {name = name, indexFormat = vertices > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16};
                    result.Add(name,mesh);
                    mesh.vertices = positions;
                    mesh.normals = normals;
                    mesh.uv = uv;
                    mesh.triangles = triangles;
                    if (!name.EndsWith("_collision",StringComparison.Ordinal)) mesh.RecalculateTangents();
                }
                if (reader.BaseStream.ReadByte() != -1) throw new InvalidDataException("Extra data after Bazaar mesh inventory.");
            }
            catch
            {
                Release(result);
                throw;
            }
            return result;
        }

        public static void Release(Dictionary<string, Mesh> data)
        {
            if (data == null) return;
            foreach (var mesh in data.Values)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(mesh);
                else UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        public void Dispose()
        {
            Release(streets); Release(vehicles);
        }
    }
}
