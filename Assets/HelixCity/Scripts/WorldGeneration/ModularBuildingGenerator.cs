using System.Collections.Generic;
using UnityEngine;

namespace HelixCity
{
    public static class ModularBuildingGenerator
    {
        static readonly string[] TowerNames =
        {
            "Warren Court", "Drift Apartments", "Meridian Mansions",
            "Northlight Exchange", "Arden House", "Aeon Hotel",
            "Ledger Building", "Mercury Offices", "Coast Finance"
        };
        static readonly string[] ShopNames = { "Orris Coffee", "Switchback Records", "Quay Market" };

        public static GameObject Create(BuildingPlot plot, Material facade, Material trim, Material glass, Material accent)
        {
            string name = plot.landmark ? "HELIX TOWER" : plot.shop ? ShopNames[plot.variant] : TowerNames[plot.variant];
            var root = new GameObject(name);
            root.transform.position = plot.center;
            var details = new GameObject("Street and roof detail").transform;
            details.SetParent(root.transform, false);

            if (plot.shop)
                PlazaShopGenerator.Build(plot, root.transform, details, facade, trim, glass, accent, name);
            else if (plot.landmark)
                Landmark(root.transform, details, plot.size, trim, glass, accent);
            else
                Tower(root.transform, details, plot, facade, trim, glass, accent);

            var core = new List<Renderer>();
            var all = root.GetComponentsInChildren<Renderer>();
            foreach (var renderer in all)
                if (!renderer.transform.IsChildOf(details)) core.Add(renderer);

            var lod = root.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(.10f, all), new LOD(.008f, core.ToArray()) });
            lod.RecalculateBounds();
            return root;
        }

        internal static GameObject Box(string name, Transform parent, float x, float y, float z,
            float width, float height, float depth, Material material, bool collide = true)
        {
            return Geometry.Box(name, parent, new Vector3(x, y, z), new Vector3(width, height, depth), material, collide);
        }

        static void Volume(Transform root, string name, float x, float bottom, float z, float w, float h, float d, Material material)
        {
            var mass = Box(name, root, x, bottom + h / 2, z, w, h, d, material);
            var metadata = mass.AddComponent<SurfaceMetadata>();
            metadata.kind = SurfaceKind.Climbable;
            metadata.wallRunnable = metadata.grappleCompatible = true;
        }

        internal static void Roof(Transform root, float x, float top, float z, float w, float d, Material material)
        {
            var roof = Box("Roof slab", root, x, top + .12f, z, w + .28f, .24f, d + .28f, material);
            roof.AddComponent<SurfaceMetadata>().kind = SurfaceKind.Roof;
        }

        static void Tower(Transform root, Transform details, BuildingPlot plot, Material wall, Material trim, Material glass, Material accent)
        {
            float w = plot.size.x, d = plot.size.z, h = plot.size.y;
            int design = plot.variant % 3;
            float podium = plot.style == 0 ? 4 : 7;
            Volume(root, "Street podium", 0, 0, 0, w, podium, d, wall);
            Box("Reveal", root, 0, podium - .28f, 0, w + .35f, .56f, d + .35f, trim);

            // Each floor stack has a different setback: a shoulder, offset wing or centred crown.
            float lowerTop = Mathf.Round(h * (.49f + design * .11f) / 3.5f) * 3.5f;
            float bodyW = w - 1.35f, bodyD = d - 1.35f;
            float topW = bodyW * (.63f + design * .10f), topD = bodyD * (.92f - design * .09f);
            float topX = (design - 1) * (bodyW - topW) / 2;
            Volume(root, "Main facade", 0, podium, 0, bodyW, lowerTop - podium, bodyD, glass);
            Roof(root, 0, lowerTop, 0, bodyW, bodyD, trim);
            Volume(root, "Setback", topX, lowerTop, 0, topW, h - lowerTop, topD, glass);
            Roof(root, topX, h, 0, topW, topD, trim);

            if (plot.style == 0)
            {
                // Paired projecting bays and stepped balconies on the residential face.
                for (float y = podium + 3.5f; y < lowerTop; y += 3.5f)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * bodyW * .29f;
                        Box("Balcony deck", details, x, y, -bodyD / 2, 5.3f, .28f, 2.9f, wall);
                        Box("Balcony parapet", details, x, y + .55f, -bodyD / 2 - 1.35f, 5.3f, .9f, .16f, trim);
                    }
                Box("Brick lift core", root, topX - topW * .29f, (h + podium + 1.8f) / 2, -topD / 2,
                    3.8f, h - podium + 1.8f, 1.3f, wall);
            }
            else if (plot.style == 1)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Box("Sun blade", details, i * topW / 3 + topX, (h + lowerTop) / 2, -topD / 2,
                        .48f, h - lowerTop, 1.5f, trim);
                    Box("Lower sun blade", details, i * bodyW / 3, (podium + lowerTop) / 2, -bodyD / 2,
                        .6f, lowerTop - podium, 1.5f, trim);
                }
            }
            else
            {
                for (float y = podium + 7; y < lowerTop; y += 10.5f)
                    Box("Mechanical band", details, 0, y, 0, bodyW + .4f, 1, bodyD + .4f, trim);
                Box("Service spine", root, topX, (h + podium + 2) / 2, topD / 2 - .3f,
                    topW * .36f, h - podium + 2, 1.5f, wall);
            }

            // South-facing storefront bays frame a recessed lobby portal.
            for (int i = -1; i <= 1; i++)
                Box("Display glazing", details, i * w * .30f, 1.75f, -d / 2 - .07f, w * .23f, 3.2f, .11f, glass, false);
            Box("Entry canopy", details, 0, 3.6f, -d / 2 - .85f, w * .44f, .23f, 2.15f, accent);
            Box("Roof air handler", details, topX + topW * .22f, h + 1.1f, topD * .20f, 4.4f, 2, 3, trim);
            Box("Duct riser", details, topX + topW * .22f, h + .58f, 0, 1.4f, .7f, topD * .4f, wall);
        }

        static void Landmark(Transform root, Transform details, Vector3 size, Material trim, Material glass, Material accent)
        {
            float w = size.x, d = size.z, h = size.y;
            Volume(root, "Arcade", 0, 0, 0, w, 9, d, trim);
            Volume(root, "Tower base", 0, 9, 0, w - 2, h * .46f - 9, d - 2, glass);
            Roof(root, 0, h * .46f, 0, w - 2, d - 2, trim);
            Volume(root, "Central drum", 0, h * .46f, 0, w * .81f, h * .54f, d * .81f, glass);
            Roof(root, 0, h, 0, w * .81f, d * .81f, trim);
            Volume(root, "Lantern", 0, h, 0, w * .61f, 40, d * .61f, glass);
            Roof(root, 0, h + 40, 0, w * .72f, d * .72f, trim);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Copper crown fin", root, side * 6, h + 49, 0, 1.25f, 22, 4, accent);
                Box("Tower spine", root, side * w * .35f, (h + 9) / 2, -d * .40f, .95f, h - 9, 1.65f, accent);
            }
            for (int i = 0; i < 5; i++)
                Box("Arcade column", details, (i - 2) * 6.4f, 3.8f, -d / 2 - .7f, .8f, 7.6f, 1.5f, accent);
            Box("Arcade canopy", details, 0, 8, -d / 2, w, .8f, 4, trim);
            Sign("H E L I X", details, new Vector3(0, h - 14, -d * .405f - .25f), 1.45f);
            MechanicalBand(root, details, w - 2, d - 2, h * .46f - 9, trim);
            MechanicalBand(root, details, w * .81f, d * .81f, h - 11, trim);
            float deck = h + 40;
            float halfWidth = w * .36f - .23f, halfDepth = d * .36f - .23f;
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Observation parapet", root, 0, deck + .72f, side * halfDepth,
                    halfWidth * 2, 1, .25f, trim);
                Box("Observation parapet", root, side * halfWidth, deck + .72f, 0,
                    .25f, 1, halfDepth * 2, trim);
            }
            Box("Observation deck service enclosure", details, -5, deck + 1.5f, -5, 3.8f, 2.7f, 4.2f, trim);
            var lift = root.gameObject.AddComponent<ObservationLift>();
            lift.streetStop = new Vector3(0, .12f, -d / 2 - 4.15f);
            lift.roofStop = new Vector3(-1.5f, deck + .31f, -7.6f);
            Box("Lift call pedestal", root, 1.42f, .58f, -d / 2 - 3.2f, .24f, 1.16f, .25f, trim);
            Box("Lift call panel", root, 1.42f, 1.13f, -d / 2 - 3.33f, .34f, .28f, .09f, accent, false);
            Sign("OBSERVATION LIFT", details, new Vector3(1.42f, 1.11f, -d / 2 - 3.38f), .115f);
            Box("Roof lift return post", root, -2.6f, deck + .81f, -8.4f, .23f, 1.1f, .24f, trim);
        }

        static void MechanicalBand(Transform root, Transform details, float width, float depth, float height, Material trim)
        {
            Box("Mechanical level belt", root, 0, height, 0, width + .72f, 2.6f, depth + .72f, trim, false);
            for (int i = -4; i <= 4; i++)
                Box("Mechanical level grille", details, i * width / 10, height, -depth / 2 - .42f,
                    width / 17, 1.48f, .18f, trim, false);
        }

        internal static void Sign(string text, Transform parent, Vector3 position, float size)
        {
            var sign = new GameObject(text);
            sign.transform.SetParent(parent, false);
            sign.transform.localPosition = position;
            var label = sign.AddComponent<TextMesh>();
            label.text = text;
            label.anchor = TextAnchor.MiddleCenter;
            label.characterSize = size / 5;
            label.fontSize = 48;
            label.color = new Color(.97f, .88f, .69f);
            sign.AddComponent<DepthSign>();
        }
    }
}
