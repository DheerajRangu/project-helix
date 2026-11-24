using HelixCity;
using UnityEngine;

internal static class PlazaStreetDressing
{
    public static void Place(Transform root, Material paint, Material curb, Material patch, Material iron,
        Material wood, Material soil, Material leaf, Material leafLight, Material diffuser)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            float edge = -60 + side * 10;
            Box(root, "Granite curb", 0, .12f, edge, 98, .24f, .31f, curb);
            Box(root, "Parking lane stripe", 0, .04f, -60 + side * 7.2f, 71, .012f, .10f, paint);
            for (int i = -5; i <= 5; i++)
                Box(root, "Parking bay separator", i * 6.3f, .04f, -60 + side * 8.5f, .11f, .012f, 2.5f, paint);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 30 + side * 7;
                Box(root, "Curb storm drain", x, .042f, edge - side * .65f, 1, .023f, .56f, iron);
                for (int grate = -3; grate <= 3; grate++)
                    Box(root, "Grate rib", x + grate * .12f, .061f, edge - side * .65f,
                        .035f, .015f, .51f, curb);
            }
        }

        Box(root, "East stop bar", 48, .044f, -57.25f, .36f, .016f, 5.1f, paint);
        Box(root, "West stop bar", -48, .044f, -62.75f, .36f, .016f, 5.1f, paint);
        Box(root, "Utility cut", 14, .035f, -63.7f, 5.4f, .009f, 1.5f, patch);
        Box(root, "Utility cut", -22, .035f, -56.4f, 2.8f, .009f, 2.1f, patch);
        Cylinder(root, "Manhole", new Vector3(-12,.045f,-61.3f), new Vector3(.82f,.018f,.82f), iron);

        // Fixtures sit on the sidewalk furniture strip. Leave the shop entries and central walk open.
        foreach (float x in new[] { -44f, -20f, 19f, 46f })
            Tree(root, x, -48.6f, wood, soil, curb, leaf, leafLight);
        foreach (float x in new[] { -26f, 24f })
        {
            Box(root, "Bench seat", x,.68f,-48.65f,2.2f,.14f,.61f,wood,true);
            Box(root, "Bench back", x,1.03f,-48.36f,2.2f,.43f,.12f,wood);
            foreach (float side in new[] { -.77f, .77f })
                Box(root, "Bench foot",x+side,.4f,-48.65f,.16f,.43f,.55f,iron);
            Cylinder(root,"Litter bin",new Vector3(x+2,.65f,-48.65f),new Vector3(.52f,.9f,.52f),iron,true);
        }

        foreach (float x in new[] { -32f, 12f, 36f })
        {
            Cylinder(root, "Cast streetlight pedestal", new Vector3(x,.54f,-48.35f), new Vector3(.36f,.68f,.36f), iron);
            Cylinder(root, "Tapered streetlight pole", new Vector3(x,2.7f,-48.35f), new Vector3(.13f,4.8f,.13f), iron);
            Box(root,"Overhanging lamp arm",x,5.0f,-49.1f,.14f,.14f,1.65f,iron);
            Box(root,"Luminaire housing",x,4.97f,-49.95f,.45f,.22f,.79f,iron);
            Box(root,"Luminaire diffuser",x,4.83f,-49.95f,.34f,.07f,.64f,diffuser);

            var lightObject = new GameObject("Plaza streetlight pool");
            lightObject.transform.SetParent(root, false);
            lightObject.transform.localPosition = new Vector3(x,4.76f,-49.95f);
            lightObject.transform.localRotation = Quaternion.Euler(78,0,0);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.shadows = LightShadows.None;
            light.range = 17;
            light.spotAngle = 122;
            light.color = new Color(1,.73f,.46f);
            light.intensity = 0;
        }
    }

    static void Tree(Transform root, float x, float z, Material wood, Material soil, Material curb,
        Material leaf, Material leafLight)
    {
        Box(root,"Tree bed border",x,.27f,z,1.55f,.14f,1.35f,curb);
        Box(root,"Tree bed soil",x,.35f,z,1.35f,.05f,1.15f,soil);
        Cylinder(root,"Tree trunk",new Vector3(x,1.8f,z),new Vector3(.29f,3.1f,.29f),wood,true);
        for (int i = 0; i < 5; i++)
        {
            float angle = i * 2.4f + x;
            var offset = new Vector3(Mathf.Cos(angle)*.96f, (i%3)*.56f, Mathf.Sin(angle)*.84f);
            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Tree canopy cluster";
            crown.transform.SetParent(root, false);
            crown.transform.localPosition = new Vector3(x,3.4f,z) + offset;
            crown.transform.localScale = new Vector3(2.3f,2.2f,2);
            crown.GetComponent<Renderer>().sharedMaterial = i % 2 == 0 ? leaf : leafLight;
            Object.DestroyImmediate(crown.GetComponent<Collider>());
        }
    }

    static void Box(Transform root, string name, float x, float y, float z, float w, float h, float d,
        Material material, bool collide = false)
    {
        Geometry.Box(name, root, new Vector3(x,y,z), new Vector3(w,h,d), material, collide);
    }

    static void Cylinder(Transform root, string name, Vector3 position, Vector3 dimensions,
        Material material, bool collide = false)
    {
        var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.SetParent(root, false);
        cylinder.transform.localPosition = position;
        cylinder.transform.localScale = new Vector3(dimensions.x,dimensions.y*.5f,dimensions.z);
        cylinder.GetComponent<Renderer>().sharedMaterial = material;
        if (!collide) Object.DestroyImmediate(cylinder.GetComponent<Collider>());
    }
}
