using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ProjectRex
{
    public sealed class RexNeighborhood : IDisposable
    {
        [Serializable]
        sealed class Layout
        {
            public int version;
            public RexShowcase.Group[] groups;
            public Vehicle[] vehicles;
            public Shop[] shops;
        }

        [Serializable]
        sealed class Shop
        {
            public float x, z;
            public bool open;
        }

        [Serializable]
        sealed class Vehicle
        {
            public string id, mesh, far;
            public float width, height, length;
            public Wheel[] wheels;
        }

        [Serializable]
        internal sealed class Wheel
        {
            public string mesh, far;
            public float x, y, z, radius;
        }

        readonly Layout plan;
        readonly Dictionary<string, Mesh> streets, fleet;
        readonly Dictionary<string, Vehicle> vehicles = new Dictionary<string, Vehicle>();
        readonly Material surfaces, signs;
        public IEnumerable<string> VehicleIds => vehicles.Keys;
        public IReadOnlyList<Vector3> ShopLamps { get; }
        Material wetRoad, rickshawFinish;
        bool raining;
        readonly List<Renderer> puddleSections = new List<Renderer>();

        public RexNeighborhood(TextAsset layout, TextAsset streetMeshes, TextAsset fleetMeshes, Material surfaces, Material signs)
        {
            if (!layout || !streetMeshes || !fleetMeshes || !surfaces || !signs)
                throw new InvalidDataException("Rudrapur Phase 3 has incomplete asset references.");

            this.surfaces = surfaces;
            this.signs = signs;
            plan = JsonUtility.FromJson<Layout>(layout.text);
            if (plan == null || plan.version != 3 || plan.groups == null || plan.groups.Length == 0 ||
                plan.vehicles == null || plan.vehicles.Length != 9)
                throw new InvalidDataException("Rudrapur Phase 3 layout inventory is invalid.");

            var lamps = new List<Vector3>();
            foreach (var shop in plan.shops ?? Array.Empty<Shop>())
                if (shop.open) lamps.Add(new Vector3(shop.x+(shop.x<960?.55f:-.55f),6.44f,shop.z));
            ShopLamps = lamps;
            streets = RexShowcase.ReadMeshes(streetMeshes);
            try
            {
                fleet = RexShowcase.ReadMeshes(fleetMeshes);
                foreach (var group in plan.groups)
                {
                    if (!string.IsNullOrEmpty(group.near)) Require(streets,group.near,group.far);
                    if (!string.IsNullOrEmpty(group.wet)) Require(streets,group.wet,group.wet);
                    if (!string.IsNullOrEmpty(group.sign)) Require(streets,group.sign,group.farSign);
                }
                foreach (var vehicle in plan.vehicles)
                {
                    int expected = vehicle.id == "auto" ? 3 : vehicle.id == "motorcycle" || vehicle.id == "scooter" ? 2 : 4;
                    if (vehicle.wheels == null || vehicle.wheels.Length != expected || vehicles.ContainsKey(vehicle.id))
                        throw new InvalidDataException($"Invalid Phase 3 wheel inventory for {vehicle.id}.");
                    Require(fleet,vehicle.mesh,vehicle.far);
                    foreach (var wheel in vehicle.wheels)
                    {
                        if (wheel.radius <= 0) throw new InvalidDataException($"Invalid wheel radius for {vehicle.id}.");
                        Require(fleet,wheel.mesh,wheel.far);
                    }
                    vehicles.Add(vehicle.id,vehicle);
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        static void Require(Dictionary<string, Mesh> data, string first, string second)
        {
            if (string.IsNullOrEmpty(first) || string.IsNullOrEmpty(second) ||
                !data.ContainsKey(first) || !data.ContainsKey(second))
                throw new InvalidDataException($"Missing Phase 3 mesh pair {first}, {second}.");
        }

        public void Mount(Transform parent, Rect tile, bool near)
        {
            foreach (var group in plan.groups)
            {
                if (!tile.Contains(new Vector2(group.x,group.z))) continue;
                if (!near && string.IsNullOrEmpty(group.far)) continue;

                var root = new GameObject(group.id);
                root.transform.SetParent(parent,false);
                if (near)
                {
                    RexShowcase.SetLods(root,streets,group.near,group.sign,group.far,group.farSign,surfaces,signs);
                    if (!string.IsNullOrEmpty(group.wet))
                    {
                        if (!wetRoad)
                        {
                            wetRoad = new Material(surfaces) {name="Rudrapur wet road"};
                            wetRoad.SetFloat("_WetOnly",1);
                        }
                        var puddles = MeshPart(root.transform,streets,group.wet,wetRoad);
                        puddles.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        puddles.enabled = raining;
                        puddleSections.RemoveAll(section => !section);
                        puddleSections.Add(puddles);
                    }
                    foreach (var box in group.boxes ?? Array.Empty<RexShowcase.ColliderBox>())
                    {
                        var exterior = new GameObject("Phase 3 building collision");
                        exterior.transform.SetParent(root.transform,false);
                        exterior.transform.position = new Vector3(box.x,box.y,box.z);
                        exterior.AddComponent<BoxCollider>().size = new Vector3(box.sx,box.sy,box.sz);
                    }
                }
                else
                {
                    MeshPart(root.transform,streets,group.far,surfaces);
                    if (!string.IsNullOrEmpty(group.farSign)) MeshPart(root.transform,streets,group.farSign,signs);
                }
            }
        }

        public void SetPuddles(bool wet)
        {
            if (raining == wet) return;

            raining = wet;
            puddleSections.RemoveAll(section => !section);
            foreach (var section in puddleSections) section.enabled = wet;
        }

        public Vector3 MountVehicle(Transform parent, string id)
        {
            var vehicle = vehicles[id];
            if (id == "auto" && !rickshawFinish)
            {
                rickshawFinish = new Material(surfaces) {name="Rudrapur auto enamel"};
                rickshawFinish.SetFloat("_AutoFinish",1);
            }
            var body = id == "auto" ? rickshawFinish : surfaces;
            RexShowcase.SetLods(parent.gameObject,fleet,vehicle.mesh,null,vehicle.far,null,body,null,.055f,.006f);
            var group = parent.GetComponent<LODGroup>();
            var lods = group.GetLODs();
            var close = new List<Renderer>(lods[0].renderers);
            var distant = new List<Renderer>(lods[1].renderers);
            var pivots = new Transform[vehicle.wheels.Length];
            for (int i=0;i<vehicle.wheels.Length;i++)
            {
                var wheel = vehicle.wheels[i];
                var pivot = new GameObject($"Wheel {i+1}").transform;
                pivot.SetParent(parent,false);
                pivot.localPosition = new Vector3(wheel.x,wheel.y,wheel.z);
                pivots[i] = pivot;
                close.Add(MeshPart(pivot,fleet,wheel.mesh,surfaces));
                distant.Add(MeshPart(pivot,fleet,wheel.far,surfaces));
            }
            lods[0].renderers = close.ToArray();
            lods[1].renderers = distant.ToArray();
            group.SetLODs(lods);
            group.RecalculateBounds();
            parent.gameObject.AddComponent<RexRollingWheels>().Initialize(pivots,vehicle.wheels);
            return new Vector3(vehicle.width,vehicle.height,vehicle.length);
        }

        static Renderer MeshPart(Transform parent, Dictionary<string, Mesh> meshes, string key, Material material)
        {
            var part = new GameObject(key);
            part.transform.SetParent(parent,false);
            part.AddComponent<MeshFilter>().sharedMesh = meshes[key];
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        public void Dispose()
        {
            RexShowcase.Release(streets);
            RexShowcase.Release(fleet);
            ReleaseMaterial(wetRoad);
            ReleaseMaterial(rickshawFinish);
        }

        static void ReleaseMaterial(Material material)
        {
            if (!material) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(material);
            else UnityEngine.Object.DestroyImmediate(material);
        }
    }
}
