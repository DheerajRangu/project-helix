using System;
using System.Collections.Generic;
using UnityEngine;
namespace HelixCity
{
    [Serializable] public struct BuildingPlot
    {
        public Vector3 center;
        public Vector3 size;
        public int style;
        public int variant;
        public bool shop;
        public bool landmark;
        public Bounds Bounds => new Bounds(center + Vector3.up * size.y / 2, size);
    }
    public static class CityLayout
    {
        // Reserve the centre block for the landmark/plaza and southwest for the park.
        public static List<BuildingPlot> Create(int seed)
        {
            var rng = new System.Random(seed);
            var plots = new List<BuildingPlot>();
            int firstVariant = rng.Next(9);
            for (int x = 0; x < 3; x++) for (int z = 0; z < 3; z++)
            {
                if (x == 1 && z == 1 || x == 0 && z == 0) continue;
                for (int dx = -1; dx <= 1; dx += 2) for (int dz = -1; dz <= 1; dz += 2)
                {
                    // A permutation distributes all nine templates before repeating one.
                    int variant = (firstVariant + plots.Count * 5) % 9;
                    int style = variant / 3;
                    float h = style == 0 ? rng.Next(5, 10) * 3.5f : rng.Next(10, 32) * 3.5f;
                    plots.Add(new BuildingPlot {
                        center = new Vector3(-120 + x * 120 + dx * 24, .2f, -120 + z * 120 + dz * 24),
                        size = new Vector3(rng.Next(26, 37), h, rng.Next(26, 37)), style = style, variant = variant });
                }
            }
            plots.Add(new BuildingPlot { center = new Vector3(0, .2f, 12), size = new Vector3(38, 240, 38), style = 3, landmark = true });
            // Three low-rise shops along the public plaza edge.
            for (int i = 0; i < 3; i++) plots.Add(new BuildingPlot { center = new Vector3(-32 + i * 32, .2f, -34), size = new Vector3(24, 7, 16), style = 0, shop = true, variant = i });
            return plots;
        }
        public static List<string> Validate(List<BuildingPlot> plots)
        {
            var errors = new List<string>();
            for (int i = 0; i < plots.Count; i++)
            {
                var b = plots[i].Bounds;
                if (Mathf.Abs(b.min.x) > 200 || Mathf.Abs(b.max.x) > 200 || Mathf.Abs(b.min.z) > 200 || Mathf.Abs(b.max.z) > 200)
                    errors.Add($"Plot {i} outside slice");
                foreach (float road in WorldConfiguration.Roads)
                    if (b.min.x < road + 13 && b.max.x > road - 13 || b.min.z < road + 13 && b.max.z > road - 13)
                        errors.Add($"Plot {i} overlaps road/sidewalk {road}");
                for (int j = 0; j < i; j++) if (b.Intersects(plots[j].Bounds)) errors.Add($"Plots {i}/{j} overlap");
            }
            return errors;
        }
    }
}
