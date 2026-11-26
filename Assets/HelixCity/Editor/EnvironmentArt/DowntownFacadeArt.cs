using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HelixCity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HelixCity.EditorArt
{
    internal sealed class DowntownFacadeArt
    {
        const string Source = "Assets/HelixCity/Art/ThirdParty/PolyHaven/Facades/";
        internal const string Output = "Assets/HelixCity/Art/Production/DowntownFacades/";
        const float BayWidth = 3;
        const float Course = 3;
        const float RevealDepth = .27f;
        enum Kit { Apartment, Factory }
        enum Elevation { South, West, North, East }
        readonly Dictionary<string, MeshFilter> bays = new();
        readonly Dictionary<string, Material> materials = new();
        // Coordinates refer to the existing surveyed plots inside x=-150..150, z=-150..150.
        static readonly Dictionary<Vector2Int, (Kit Kit, Elevation Front, int UpperCourses, bool ReturnClockwise)> Sites = new()
        {
            [new(-24, -96)] = (Kit.Apartment, Elevation.North, 3, false),
            [new(24, -96)] = (Kit.Factory, Elevation.North, 2, true),
            [new(96, -96)] = (Kit.Factory, Elevation.North, 2, false),
            [new(96, -24)] = (Kit.Factory, Elevation.South, 3, true),
            [new(96, 24)] = (Kit.Apartment, Elevation.West, 3, false),
            [new(144, -24)] = (Kit.Apartment, Elevation.South, 2, false),
            [new(-96, -24)] = (Kit.Apartment, Elevation.East, 2, false),
            [new(-96, 24)] = (Kit.Factory, Elevation.South, 2, false),
            [new(-24, 96)] = (Kit.Apartment, Elevation.South, 3, false),
            [new(24, 96)] = (Kit.Factory, Elevation.South, 2, true),
            [new(96, 96)] = (Kit.Factory, Elevation.West, 2, true),
            [new(96, 144)] = (Kit.Apartment, Elevation.South, 2, false)
        };

        public DowntownFacadeArt()
        {
            Directory.CreateDirectory(Output);
            foreach (string name in new[] { "ApartmentDouble", "ApartmentSingle", "ApartmentEntry", "ApartmentCornice",
                         "FactoryTall", "FactoryWide", "FactoryEntry", "FactoryCornice" })
            {
                string path = Source + name + ".fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (!importer) throw new FileNotFoundException("Missing authored facade bay", path);
                if (!importer.isReadable || importer.importCameras || importer.importLights)
                {
                    importer.isReadable = true;
                    importer.importCameras = false;
                    importer.importLights = false;
                    importer.SaveAndReimport();
                }
                var filter = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<MeshFilter>();
                bays.Add(name, filter);
                foreach (var slot in filter.GetComponent<MeshRenderer>().sharedMaterials)
                    GetMaterial(slot.name);
            }
        }

        public void Apply(GameObject building, BuildingPlot plot, int index)
        {
            var key = new Vector2Int(Mathf.RoundToInt(plot.center.x), Mathf.RoundToInt(plot.center.z));
            if (!Sites.TryGetValue(key, out var site)) return;
            var podium = building.transform.Find("Street podium");
            var shaft = building.transform.Find("Main facade");
            // The surveyed standard tower volumes are unit boxes with dimensions in local scale.
            var batches = new Dictionary<Material, List<CombineInstance>>();
            var facing = site.Front;
            var side = (Elevation)(((int)facing + (site.ReturnClockwise ? 1 : 3)) % 4);
            AddElevation(batches, podium, site.Kit, facing,
                Mathf.FloorToInt(podium.localScale.y / Course), true);
            AddElevation(batches, podium, site.Kit, side,
                Mathf.FloorToInt(podium.localScale.y / Course), false);
            int upperCourses = Mathf.Min(site.UpperCourses, Mathf.FloorToInt(shaft.localScale.y / Course));
            AddElevation(batches, shaft, site.Kit, facing, upperCourses, false, true);
            AddElevation(batches, shaft, site.Kit, side, upperCourses, false, true);

            var renderers = Bake(building.transform, index, batches);
            BuildingVisualReplacement.SetVisuals(building.GetComponent<LODGroup>(), renderers, renderers,
                retainShell: true, hideSouthDisplay: facing == Elevation.South || side == Elevation.South);
            Debug.Log($"Phase 7 visual overlay {index:00} {building.name} {key}: {renderers.Length} materials, " +
                $"{renderers.Sum(r => r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)) / 3} triangles.");
        }

        void AddElevation(Dictionary<Material, List<CombineInstance>> batches, Transform volume,
            Kit kit, Elevation side, int floors, bool doors, bool cornice = false)
        {
            if (floors <= 0) return;
            var size = volume.localScale;
            bool eastWest = side == Elevation.East || side == Elevation.West;
            float width = eastWest ? size.z : size.x;
            float depth = eastWest ? size.x : size.z;
            // Preserve authored bay dimensions. Expose the original shell at both corners.
            int count = Mathf.FloorToInt((width - .42f) / BayWidth);
            var rotation = Quaternion.Euler(0, 90 * (int)side, 0);
            float baseHeight = volume.localPosition.y - size.y / 2;
            for (int column = 0; column < count; column++)
            {
                float x = (column - (count - 1) * .5f) * BayWidth;
                for (int floor = 0; floor < floors; floor++)
                {
                    bool entry = doors && floor == 0 && column == count / 2;
                    string module = entry ? "Entry" : kit == Kit.Factory
                        ? (column % 3 == 1 ? "Wide" : "Tall")
                        : (column % 3 == 1 ? "Single" : "Double");
                    AddBay(batches, kit + module, volume.localPosition, rotation,
                        x, baseHeight + .015f + floor * Course, depth);
                }
                if (cornice)
                    AddBay(batches, kit + "Cornice", volume.localPosition, rotation,
                        x, baseHeight + floors * Course, depth);
            }
        }

        void AddBay(Dictionary<Material, List<CombineInstance>> batches, string name, Vector3 centre,
            Quaternion rotation, float x, float y, float depth)
        {
            var filter = bays[name];
            var orientation = BayOrientation(filter);
            var position = new Vector3(centre.x, y, centre.z) +
                rotation * new Vector3(x, 0, -depth * .5f - RevealDepth);
            var matrix = Matrix4x4.TRS(position, rotation * orientation, Vector3.one) * filter.transform.localToWorldMatrix;
            var slots = filter.GetComponent<MeshRenderer>().sharedMaterials;
            for (int submesh = 0; submesh < filter.sharedMesh.subMeshCount; submesh++)
            {
                var material = GetMaterial(slots[submesh].name);
                if (!batches.TryGetValue(material, out var instances))
                    batches.Add(material, instances = new List<CombineInstance>());
                instances.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = submesh, transform = matrix });
            }
        }

        readonly Dictionary<MeshFilter, Quaternion> orientations = new();

        Quaternion BayOrientation(MeshFilter filter)
        {
            if (orientations.TryGetValue(filter, out var orientation)) return orientation;
            var mesh = filter.sharedMesh;
            if (filter.name.EndsWith("Cornice", StringComparison.Ordinal))
                orientation = BayOrientation(bays[filter.name.StartsWith("Apartment", StringComparison.Ordinal)
                    ? "ApartmentDouble" : "FactoryTall"]);
            else
            {
                var vertices = mesh.vertices;
                var normals = mesh.normals;
                var slots = filter.GetComponent<MeshRenderer>().sharedMaterials;
                int wallSlot = Array.FindIndex(slots, slot => slot.name.EndsWith("_plaster", StringComparison.Ordinal)
                    || slot.name.EndsWith("_brick", StringComparison.Ordinal));
                if (wallSlot < 0) throw new InvalidOperationException($"{filter.name} has no exterior wall material.");

                var triangles = mesh.GetTriangles(wallSlot);
                float outward = 0;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = filter.transform.TransformPoint(vertices[triangles[i]]);
                    var b = filter.transform.TransformPoint(vertices[triangles[i + 1]]);
                    var c = filter.transform.TransformPoint(vertices[triangles[i + 2]]);
                    if (Mathf.Abs(a.z) > .005f || Mathf.Abs(b.z) > .005f || Mathf.Abs(c.z) > .005f) continue;
                    float area = Vector3.Cross(b - a, c - a).magnitude;
                    outward += area * filter.transform.TransformDirection(normals[triangles[i]]).z;
                }
                if (Mathf.Abs(outward) < .05f)
                    throw new InvalidOperationException($"Could not identify the exterior normal of {filter.name}.");
                orientation = outward > 0 ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
            }
            orientations[filter] = orientation;
            return orientation;
        }

        Material GetMaterial(string name)
        {
            if (materials.TryGetValue(name, out var material)) return material;
            string path = Output + name + ".mat";
            material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            bool glazing = name.EndsWith("_glass", StringComparison.Ordinal);
            if (glazing)
            {
                material.SetColor("_BaseColor", new Color(.24f, .30f, .32f));
                material.SetFloat("_Metallic", .60f);
                material.SetFloat("_Smoothness", .72f);
            }
            else
            {
                string atlas = name.EndsWith("_brick_doors", StringComparison.Ordinal)
                    ? name.Replace("_brick_doors", "_doors") : name;
                material.SetTexture("_BaseMap", Texture(atlas + "_diff_1k.jpg", TextureImporterType.Default, true));
                material.SetTexture("_BumpMap", Texture(atlas + "_nor_gl_1k.jpg", TextureImporterType.NormalMap, false));
                material.SetTexture("_MetallicGlossMap", Texture(atlas + "_metal_smooth.png", TextureImporterType.Default, false));
                material.SetTexture("_OcclusionMap", Texture(atlas + "_occlusion.png", TextureImporterType.Default, false));
                material.SetFloat("_OcclusionStrength", .78f);
                material.SetFloat("_Smoothness", .80f);
                material.EnableKeyword("_NORMALMAP");
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.EnableKeyword("_OCCLUSIONMAP");
            }
            EditorUtility.SetDirty(material);
            materials[name] = material;
            return material;
        }

        internal static Texture2D Texture(string name, TextureImporterType type, bool srgb)
        {
            string path = Source + name;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new FileNotFoundException("Missing facade atlas: " + path, path);
            if (importer.textureType != type || importer.sRGBTexture != srgb || importer.anisoLevel != 2)
            {
                importer.textureType = type;
                importer.sRGBTexture = srgb;
                importer.anisoLevel = 2;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Renderer[] Bake(Transform building, int index, Dictionary<Material, List<CombineInstance>> batches)
        {
            var root = new GameObject("Poly Haven authored facades").transform;
            root.SetParent(building, false);
            var renderers = new List<Renderer>();
            foreach (var entry in batches)
            {
                var mesh = new Mesh { name = $"Building {index:00} {entry.Key.name}" };
                long allocatedVertices = entry.Value.Sum(part => (long)part.mesh.vertexCount);
                if (allocatedVertices > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
                mesh.CombineMeshes(entry.Value.ToArray());
                string path = $"{Output}{index:00} {entry.Key.name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing)
                {
                    EditorUtility.CopySerialized(mesh, existing);
                    UnityEngine.Object.DestroyImmediate(mesh);
                    mesh = existing;
                }
                else AssetDatabase.CreateAsset(mesh, path);

                var surface = new GameObject(entry.Key.name);
                surface.transform.SetParent(root, false);
                surface.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = surface.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = entry.Key;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderers.Add(renderer);
            }
            return renderers.ToArray();
        }
    }
}
