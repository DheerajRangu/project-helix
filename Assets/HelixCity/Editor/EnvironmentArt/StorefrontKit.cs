using System.Collections.Generic;
using HelixCity;
using UnityEngine;

namespace HelixCity.EditorArt
{
    internal sealed class StorefrontKit
    {
        readonly Material metal, glass, stone;
        readonly Mesh[] fronts = new Mesh[2];

        public StorefrontKit(Material metal, Material glass, Material stone)
        {
            this.metal = metal;
            this.glass = glass;
            this.stone = stone;
        }

        public void Apply(GameObject building, BuildingPlot plot, Material brick, Material paint)
        {
            bool records = plot.variant == 1;
            int index = records ? 0 : 1;
            var lod = building.GetComponent<LODGroup>();
            var levels = lod.GetLODs();
            var replace = new HashSet<string> {
                "Display window", "Window mullion", "Glazing mullion", "Recessed display frame", "Display head trim",
                "Record display poster", "NEW / USED", "VINYL", "Door jamb", "Brick pilaster",
                "Masonry cornice", "Metal canopy", "Wall-mounted canopy bracket", "Sign board",
                "Market loading louver", "FRESH PRODUCE  /  GROCERIES"
            };
            foreach (var renderer in levels[0].renderers)
                if (replace.Contains(renderer.name)) renderer.enabled = false;

            var oldCanopy = building.transform.Find("Street and roof detail/Metal canopy");
            if (oldCanopy && oldCanopy.TryGetComponent(out Collider canopyCollision))
                canopyCollision.enabled = false;

            if (!fronts[index]) fronts[index] = Generate(records);
            float face = -plot.size.z * .5f;
            var frontage = EnvironmentMesh.Instance(building.transform, fronts[index],
                new Vector3(0,0,face), brick, metal, glass, paint, stone);
            var canopy = frontage.gameObject.AddComponent<BoxCollider>();
            canopy.center = new Vector3(0, records ? 3.54f : 3.72f, -.90f);
            canopy.size = new Vector3(records ? 8.7f : 21.6f, .16f, 1.48f);
            var title = building.transform.Find("Street and roof detail/" + building.name.ToUpperInvariant());
            if (title)
                title.localPosition = new Vector3(0, records ? 4.46f : 4.88f, face - .60f);

            // The far representation keeps the original structural shell and collision. Use the
            // combined frontage in both LODs so the new silhouette and fascia persist down the street.
            for (int level = 0; level < levels.Length; level++)
            {
                var renderers = new List<Renderer>();
                foreach (var renderer in levels[level].renderers)
                    if (renderer.enabled) renderers.Add(renderer);
                if (level == 0)
                {
                    foreach (var renderer in building.GetComponentsInChildren<MeshRenderer>())
                        if (renderer.enabled && !renderers.Contains(renderer)) renderers.Add(renderer);
                }
                else renderers.Add(frontage);
                levels[level].renderers = renderers.ToArray();
            }
            lod.SetLODs(levels);
            lod.RecalculateBounds();
        }

        static Mesh Generate(bool records)
        {
            var mesh = new EnvironmentMesh(5);
            const int brick = 0, metal = 1, glass = 2, painted = 3, stone = 4;
            foreach (int side in new[] { -1, 1 })
            {
                mesh.FrameBar(stone, side * 11.55f, .39f, .76f, .78f, -.49f, -.1f);
                mesh.FrameBar(brick, side * 11.55f, 3.38f, .77f, 5.18f, -.48f, -.08f);
                mesh.FrameBar(stone, side * 2.16f, 1.64f, .28f, 3.28f, -.52f, -.12f);
                mesh.FrameBar(brick, side * 7.1f, 2.02f, 9.7f, 2.74f, -.13f, -.09f);
                for (int bay = 0; bay < 3; bay++)
                {
                    float x = side * (3.72f + bay * 3.02f);
                    float bottom = .80f, spring = records ? 2.70f : 3.19f;
                    mesh.FrameBar(stone, x, .69f, 2.88f, .16f, -.49f, -.09f);
                    mesh.FrameBar(painted, x, .42f, 2.69f, .40f, -.30f, -.14f);
                    mesh.FrameBar(metal, x, bottom, 2.71f, .11f, -.42f, -.16f);
                    foreach (int edge in new[] { -1, 1 })
                        mesh.FrameBar(metal, x + edge * 1.30f, (spring+bottom)/2,
                            .105f, spring-bottom, -.42f, -.15f);
                    if (records)
                    {
                        var window = new List<Vector2> { new Vector2(x-1.24f,bottom), new Vector2(x+1.24f,bottom) };
                        for (int s = 0; s <= 8; s++)
                        {
                            float a = Mathf.PI * s / 8;
                            window.Add(new Vector2(x+1.24f*Mathf.Cos(a),spring+.52f*Mathf.Sin(a)));
                            if (s < 8) ArchSegment(mesh, brick, x, spring, a, Mathf.PI * (s+1)/8);
                        }
                        mesh.Extrude(glass, window.ToArray(), -.21f, -.15f);
                    }
                    else
                    {
                        mesh.FrameBar(glass, x, (spring+bottom)/2, 2.53f, spring-bottom, -.22f, -.16f);
                        mesh.FrameBar(metal, x, 2.73f, 2.58f, .085f, -.39f, -.20f);
                        mesh.FrameBar(metal, x, spring, 2.73f, .15f, -.39f, -.15f);
                    }
                    mesh.FrameBar(metal, x, 1.69f, .065f, 1.75f, -.37f, -.19f);

                    // Boxed display platforms have a recessed front glass plane and a readable shape.
                    mesh.FrameBar(stone, x+.55f, .96f, 1.06f, .14f, -.28f, -.16f);
                    mesh.FrameBar(painted, x+.55f, 1.30f, records?.74f:.97f, .54f, -.265f, -.215f);
                }
                var start = new Vector3(side * 11.75f, 6.42f, -.46f);
                var end = new Vector3(side * 11.75f, .25f, -.46f);
                mesh.Branch(metal, start, end, .063f, .063f, 8);
                mesh.Branch(metal, end, end + new Vector3(-side * .22f,-.16f,-.17f), .063f, .056f, 8);
            }

            mesh.FrameBar(metal, 0, 3.28f, 4.53f, .15f, -.49f, -.13f);
            mesh.FrameBar(painted, 0, records ? 4.46f : 4.88f, records ? 12.8f : 15.1f, .92f, -.58f, -.22f);
            mesh.FrameBar(stone, 0, records ? 4.99f : 5.42f, records ? 13f : 15.3f, .105f, -.60f, -.18f);
            mesh.FrameBar(stone, 0, 6.47f, 23.6f, .20f, -.50f, -.12f);
            if (records)
            {
                mesh.FrameBar(metal, 0, 3.53f, 8.7f, .16f, -1.61f, -.19f);
                mesh.FrameBar(stone, 0, 3.58f, 8.8f, .11f, -1.64f, -1.46f);
            }
            else
            {
                // A sloped awning with standing seams and a separate face return.
                var leftFront = new Vector3(-10.8f,3.42f,-1.53f);
                var rightFront = new Vector3(10.8f,3.42f,-1.53f);
                var leftBack = new Vector3(-10.8f,4.03f,-.33f);
                var rightBack = new Vector3(10.8f,4.03f,-.33f);
                mesh.Face(painted, Vector3.up, leftFront, leftBack, rightBack, rightFront);
                mesh.Face(painted, Vector3.down, leftFront, leftBack, rightBack, rightFront);
                for (int rib = -10; rib <= 10; rib++)
                    mesh.Branch(metal, new Vector3(rib,3.43f,-1.53f), new Vector3(rib,4.04f,-.33f), .018f,.018f,4);
                mesh.FrameBar(painted, 0, 3.40f, 21.6f, .15f, -1.55f, -1.47f);
            }

            return mesh.Save(records ? "Switchback masonry and joinery" : "Quay Market canopy and joinery");
        }

        static void ArchSegment(EnvironmentMesh mesh, int material, float x, float y, float start, float end)
        {
            Vector2 Point(float angle, float radius, float rise) =>
                new Vector2(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * rise);
            mesh.Extrude(material, new[] { Point(start,1.41f,.68f), Point(end,1.41f,.68f),
                Point(end,1.24f,.52f), Point(start,1.24f,.52f) }, -.475f, -.105f);
        }
    }
}
