using UnityEngine;
using static HelixCity.ModularBuildingGenerator;

namespace HelixCity
{
    internal static class PlazaShopGenerator
    {
        public static void Build(BuildingPlot plot, Transform shell, Transform details, Material wall,
            Material trim, Material glass, Material accent, string name)
        {
            float w = plot.size.x, h = plot.size.y, d = plot.size.z;
            const float opening = 4f;
            const float openingHeight = 3.4f;
            Box("Terrazzo floor", shell, 0, .045f, 0, w, .09f, d, trim);
            Box("Back wall", shell, 0, h / 2, d / 2 - .18f, w, h, .36f, wall);
            float wing = (w - opening) / 2;
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Side wall", shell, side * (w / 2 - .18f), h / 2, 0, .36f, h, d, wall);
                float x = side * (opening / 2 + wing / 2);
                Box("Shopfront sill", shell, x, .37f, -d / 2, wing, .74f, .32f, trim);
                Box("Display window", shell, x, 2.07f, -d / 2, wing, 2.66f, .18f, glass);
                Box("Window mullion", details, x, 2.07f, -d / 2 - .10f, .12f, 2.66f, .12f, trim, false);
                Box("Door jamb", details, side * (opening / 2 + .12f), openingHeight / 2,
                    -d / 2 - .08f, .24f, openingHeight, .3f, accent);
            }
            Box("Shopfront fascia", shell, 0, (h + openingHeight) / 2, -d / 2,
                w, h - openingHeight, .36f, wall);
            Box("Sign board", details, 0, 4.8f, -d / 2 - .26f, w - 2, 1.7f, .21f, trim, false);
            Sign(name.ToUpperInvariant(), details, new Vector3(0, 4.8f, -d / 2 - .38f), 1f);
            Box("Metal canopy", details, 0, 3.6f, -d / 2 - .88f, w - 1, .2f, 2, accent);
            DressFrontage(plot.variant, details, w, h, d, wall, trim, accent);
            Roof(shell, 0, h, 0, w, d, trim);
            Box("Rear parapet", shell, -1.7f, h + .65f, d / 2, w - 3.4f, .85f, .22f, wall);
            Box("Fan housing", details, -w * .31f, h + 1.03f, d * .22f, 3.4f, 1.6f, 2.4f, trim);
            Box("Vent cowl", details, -w * .31f, h + 1.92f, d * .22f, 3.6f, .23f, 2.6f, wall);

            Box("Checkout counter", details, -w * .23f, .64f, d * .24f, 4.4f, 1.1f, 1.35f, accent);
            Box("Countertop", details, -w * .23f, 1.24f, d * .24f, 4.65f, .12f, 1.55f, trim);
            for (int i = 0; i < 3; i++)
            {
                if (plot.variant == 0)
                {
                    // A line of two-person tables against the window leaves the centre aisle clear.
                    float z = -d * .28f + i * 3.7f;
                    Box("Table pedestal", details, w * .31f, .52f, z, .32f, .86f, .32f, trim);
                    Box("Tabletop", details, w * .31f, 1f, z, 1.65f, .13f, 1.45f, wall);
                    Box("Banquette", details, w * .4f, .37f, z, .8f, .56f, 1.55f, accent);
                }
                else
                {
                    float x = (i - 1) * 5;
                    Box("Wall display", details, x, 1.25f, d / 2 - .85f, 3.3f, 2.32f, .8f, trim);
                    for (int tier = 0; tier < 3; tier++)
                        Box(plot.variant == 1 ? "Record bin" : "Market shelf", details, x, .64f + tier * .63f,
                            d / 2 - 1.4f, 3.45f, .18f, .7f, accent);
                }
            }
            Stairs(shell, details, w, h + .24f, d, trim, accent);
        }

        static void DressFrontage(int shop, Transform details, float w, float h, float d,
            Material masonry, Material metal, Material enamel)
        {
            float front = -d / 2;
            // Keep the 4 m opening and stair approach clear. These pieces sit on the storefront wings.
            for (int side = -1; side <= 1; side += 2)
            {
                float midpoint = side * (w / 4 + 1);
                Box("Recessed display frame", details, midpoint, .84f, front - .17f,
                    (w - 4) / 2 - .45f, .17f, .31f, metal, false);
                Box("Display head trim", details, midpoint, 3.37f, front - .18f,
                    (w - 4) / 2 - .45f, .18f, .27f, metal, false);
                Box("Brick pilaster", details, side * (w / 2 - .44f), 3.4f, front - .21f,
                    .73f, 6.72f, .52f, masonry, false);

                for (int pane = 0; pane < 3; pane++)
                {
                    float px = side * (3.45f + pane * 2.75f);
                    Box("Glazing mullion", details, px, 2.08f, front - .15f, .095f, 2.62f, .12f, metal, false);
                }
                Box("Wall-mounted canopy bracket", details, side * 6.8f, 3.43f, front - .86f,
                    .16f, .28f, 1.44f, metal, false);

                if (shop == 1)
                {
                    float poster = side * 5.3f;
                    Box("Record display poster", details, poster, 1.89f, front - .123f,
                        1.21f, 1.39f, .055f, enamel, false);
                    Sign(side < 0 ? "NEW / USED" : "VINYL", details, new Vector3(poster, 1.89f, front - .159f), .34f);
                }
            }

            Box("Masonry cornice", details, 0, h - .38f, front - .21f, w, .27f, .54f, masonry, false);
            if (shop == 0)
            {
                Sign("ESPRESSO  /  BAKERY", details, new Vector3(0, 4.02f, front - .39f), .43f);
                for (int stripe = -9; stripe <= 9; stripe += 2)
                    Box("Awning stripe", details, stripe, 3.53f, front - 1.82f, 1.0f, .27f, .11f, metal, false);
            }
            else if (shop == 2)
            {
                Sign("FRESH PRODUCE  /  GROCERIES", details, new Vector3(0, 4.02f, front - .39f), .43f);
                Box("Market loading louver", details, -w / 2 + 2.4f, 5.98f, d / 2 + .04f,
                    2.65f, .83f, .14f, metal, false);
            }

            Box("Roof service room", details, w * .27f, h + 1.37f, d * .23f,
                3.2f, 2.3f, 2.55f, masonry);
            Box("Service room roof", details, w * .27f, h + 2.6f, d * .23f,
                3.55f, .22f, 2.9f, metal);
            for (int louver = 0; louver < 5; louver++)
                Box("Mechanical grille blade", details, -w * .31f, h + .59f + .24f * louver, d * .22f - 1.22f,
                    2.9f, .08f, .1f, metal, false);
        }

        static void Stairs(Transform shell, Transform details, float w, float rise, float d, Material steel, Material rail)
        {
            const float width = 2.4f;
            float x = w / 2 + width / 2 - .05f;
            float start = -d / 2;
            float run = d - 1.3f;
            int count = Mathf.CeilToInt(rise / .19f);
            float tread = run / count, riser = rise / count;
            for (int i = 0; i < count; i++)
                Box("Stair tread", details, x, (i + .5f) * riser, start + (i + .5f) * tread,
                    width, riser, tread, steel, false);

            // A continuous collider under the treads makes ascent work with all camera headings.
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float length = Mathf.Sqrt(run * run + rise * rise);
            var slope = new GameObject("Stair walking surface");
            slope.transform.SetParent(shell, false);
            slope.transform.localPosition = new Vector3(x, rise / 2 - .055f, start + run / 2);
            slope.transform.localRotation = Quaternion.Euler(-angle, 0, 0);
            slope.AddComponent<BoxCollider>().size = new Vector3(width, .12f, length);
            slope.AddComponent<SurfaceMetadata>().kind = SurfaceKind.Ground;
            // The landing overlaps the roof edge so the controller can walk straight onto it.
            Box("Roof landing", shell, x - .10f, rise - .12f, start + run + .65f,
                width + .2f, .24f, 1.3f, steel);

            float outside = x + width / 2 - .08f;
            var handrail = Box("Handrail", details, outside, rise / 2 + 1f, start + run / 2,
                .09f, .1f, length, rail);
            handrail.transform.localRotation = Quaternion.Euler(-angle, 0, 0);
            for (int i = 0; i <= 6; i++)
            {
                float t = i / 6f;
                Box("Baluster", details, outside, rise * t + .5f, start + run * t,
                    .08f, 1f, .08f, steel, false);
            }
        }
    }
}
