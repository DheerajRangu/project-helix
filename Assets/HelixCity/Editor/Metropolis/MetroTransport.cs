using System.Collections.Generic;
using HelixCity;
using UnityEditor;
using UnityEngine;

namespace HelixCity.EditorArt
{
    internal static class MetroTransport
    {
        static readonly Vector3 Up = Vector3.up;

        public static void Place(Transform world, Material asphalt, Material pavement, Material white, Material yellow,
            Material steel, Material stone)
        {
            var roads = new EnvironmentMesh(2);
            var paint = new EnvironmentMesh(2);
            var bridge = new EnvironmentMesh(2);
            var rails = new List<(Vector3 a, Vector3 b)>();
            var degree = new int[MetroPlan.Nodes.Length];
            var nodeWidths = new float[degree.Length];

            foreach (var edge in MetroPlan.Roads)
            {
                var a = MetroPlan.Nodes[edge.a];
                var b = MetroPlan.Nodes[edge.b];
                if (!InsideCore(a) && !InsideCore(b))
                {
                    degree[edge.a]++; degree[edge.b]++;
                    nodeWidths[edge.a] = Mathf.Max(nodeWidths[edge.a], edge.width);
                    nodeWidths[edge.b] = Mathf.Max(nodeWidths[edge.b], edge.width);
                }
                if (InsideCore(a)) a = DowntownBorder(a,b);
                if (InsideCore(b)) b = DowntownBorder(b,a);
                var along = b-a;
                var right = Vector3.Cross(Up, new Vector3(along.x,0,along.z)).normalized;
                float length = Vector2.Distance(MetroPlan.Flat(a), MetroPlan.Flat(b));
                float half = edge.width/2;
                Strip(roads, 0, a,b,right,-half,half);
                for (int side = -1; side <= 1; side += 2)
                {
                    float inner = side * half, outer = side * (half + 2.5f);
                    Strip(roads,1,a+Up*.14f,b+Up*.14f,right,inner,outer);
                    roads.Face(1, right*(-side),a+right*inner,b+right*inner,b+right*inner+Up*.14f,a+right*inner+Up*.14f);
                    if (edge.bridge)
                    {
                        var start = a + right * (outer - side*.18f);
                        var end = b + right * (outer - side*.18f);
                        rails.Add((start,end));
                        bridge.Branch(0,start+Up*1.13f,end+Up*1.13f,.063f,.063f,6);
                        bridge.Branch(0,start+Up*.53f,end+Up*.53f,.038f,.038f,6);
                        for (float distance = 0; distance < length-.1f; distance += 3.8f)
                        {
                            var basePoint = Vector3.Lerp(start,end,distance/length);
                            bridge.Branch(0,basePoint,basePoint+Up*1.15f,.055f,.055f,5);
                        }
                    }
                }

                float margin = edge.bridge ? 0 : 11;
                if (length <= margin * 2 + 2) continue;
                Vector3 At(float t) => Vector3.LerpUnclamped(a,b,t/length) + Up*.025f;
                float left = half-.6f;
                Strip(paint,0,At(margin),At(length-margin),right,-left,-left+.15f);
                Strip(paint,0,At(margin),At(length-margin),right,left-.15f,left);
                Strip(paint,1,At(margin),At(length-margin),right,-.24f,-.10f);
                Strip(paint,1,At(margin),At(length-margin),right,.10f,.24f);
                if (edge.width < 18) continue;
                for (float start = margin; start+3.3f < length-margin; start+=10.5f)
                    for (int side = -1; side <= 1; side += 2)
                        Strip(paint,0,At(start),At(start+3.3f),right,side*half*.48f-.06f,side*half*.48f+.06f);
            }

            for (int i = 0; i < degree.Length; i++)
            {
                if (degree[i] < 2 || i is 2 or 3 or 25 or 26) continue;
                var node = MetroPlan.Nodes[i] + Up*.018f;
                var perimeter = new Vector3[16];
                for (int corner = 0; corner < perimeter.Length; corner++)
                {
                    float a = corner * Mathf.PI * 2 / perimeter.Length;
                    perimeter[corner] = node + new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(nodeWidths[i]*.57f);
                }
                roads.Face(0,Up,perimeter);
            }

            var built = EnvironmentMesh.Instance(world, roads.Save("Metropolis carriageways",MetroLandscape.Folder), Vector3.zero, asphalt,pavement);
            built.gameObject.AddComponent<MeshCollider>().sharedMesh = built.GetComponent<MeshFilter>().sharedMesh;
            built.gameObject.AddComponent<SurfaceMetadata>().kind = SurfaceKind.Ground;
            EnvironmentMesh.Instance(world,paint.Save("Metropolis road striping",MetroLandscape.Folder),Vector3.zero,white,yellow);
            ConstructBridge(world,bridge,rails,steel,stone);
            BridgeTraffic(world);
        }

        static bool InsideCore(Vector3 p) => Mathf.Abs(p.x) < 190 && Mathf.Abs(p.z) < 190;
        static Vector3 DowntownBorder(Vector3 from, Vector3 to)
        {
            var delta = to-from;
            float t = (190 - Mathf.Abs(from.x))/Mathf.Max(.001f,Mathf.Abs(delta.x));
            float q = (190 - Mathf.Abs(from.z))/Mathf.Max(.001f,Mathf.Abs(delta.z));
            return Vector3.LerpUnclamped(from,to, Mathf.Min(t,q));
        }

        static void Strip(EnvironmentMesh mesh, int material, Vector3 a, Vector3 b, Vector3 right, float left, float outer) =>
            mesh.Face(material,Up,a+right*left,b+right*left,b+right*outer,a+right*outer);

        static void ConstructBridge(Transform world, EnvironmentMesh mesh, List<(Vector3 a,Vector3 b)> rails, Material steel, Material stone)
        {
            var root = new GameObject("Stormgate Bridge").transform;
            root.SetParent(world,false);
            float z = MetroPlan.BridgeZ;
            foreach (float x in new[]{ 487f,618f })
            {
                foreach (float side in new[]{-1f,1f})
                {
                    var foot = new Vector3(x,-8,z+side*11.5f);
                    var knee = new Vector3(x,11,z+side*11.1f);
                    var tall = new Vector3(x,56,z+side*8.7f);
                    mesh.Branch(1,foot,knee,2.7f,1.95f,8);
                    mesh.Branch(0,knee,tall,1.45f,.87f,8);
                    foreach (int direction in new[]{-1,1})
                        for (int cable = 1; cable <= 7; cable++)
                        {
                            float anchor = Mathf.Clamp(x+direction*(8+cable*8.0f),MetroPlan.BridgeWest+4,MetroPlan.BridgeEast-4);
                            var deck = new Vector3(anchor,MetroPlan.BridgeHeight(anchor)+.38f,z+side*10.7f);
                            mesh.Branch(0,tall-Up*(cable*1.9f),deck,.066f,.066f,5);
                        }
                }
                mesh.Branch(0,new Vector3(x,42,z-9.3f),new Vector3(x,42,z+9.3f),.94f,.94f,6);
            }
            for (int i=2; i<=4; i++)
            {
                var edge = MetroPlan.Roads[i];
                var a = MetroPlan.Nodes[edge.a]-Up*.35f;
                var b = MetroPlan.Nodes[edge.b]-Up*.35f;
                // A deep deck profile reads from the water and aerial approach.
                const float w = 12.5f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var rim = Vector3.forward*w*side;
                    mesh.Face(0,Vector3.forward*side,a+rim+Up*.49f,b+rim+Up*.49f,b+rim-Up*.8f,a+rim-Up*.8f);
                }
                Strip(mesh,0,a-Up*.8f,b-Up*.8f,Vector3.forward,-w,w);
            }
            EnvironmentMesh.Instance(root,mesh.Save("Stormgate cable-stayed bridge",MetroLandscape.Folder),Vector3.zero,steel,stone);
            foreach (var rail in rails)
            {
                var barrier = new GameObject("Bridge pedestrian guardrail");
                barrier.transform.SetParent(root,false);
                barrier.transform.position = (rail.a+rail.b)*.5f+Up*.70f;
                barrier.transform.rotation = Quaternion.LookRotation(rail.b-rail.a, Up);
                barrier.AddComponent<BoxCollider>().size = new Vector3(.18f,1.27f,Vector3.Distance(rail.a,rail.b));
            }
        }

        static void BridgeTraffic(Transform root)
        {
            float[] x = { 255,310,425,470,635,680,864 };
            var points = new List<Vector3>(14);
            float z = MetroPlan.BridgeZ;
            for (int side=0; side<2; side++)
                for (int i=0; i<x.Length; i++)
                {
                    float p = x[side==0 ? i : x.Length-1-i];
                    float height = p >= MetroPlan.BridgeWest && p <= MetroPlan.BridgeEast ? MetroPlan.BridgeHeight(p)
                        : p < MetroPlan.BridgeWest ? Mathf.Lerp(.045f,5.3f,Mathf.InverseLerp(310,425,p))
                        : Mathf.Lerp(5.3f,.045f,Mathf.InverseLerp(680,870,p));
                    points.Add(new Vector3(p,height+.07f,z+(side==0?-3:3)));
                }
            var route = points.ToArray();
            for (int car=0; car<2; car++)
            {
                string model = car==0 ? VehicleKit.Names[0] : VehicleKit.Names[3];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/HelixCity/Art/StreetModels/{model}.prefab");
                if (!prefab) throw new System.InvalidOperationException("Generate existing traffic assets before the bridge route.");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab,root);
                instance.name = "Stormgate traffic " + model;
                int start = car==0?3:11;
                instance.transform.SetPositionAndRotation(route[start],Quaternion.LookRotation(route[start+1]-route[start]));
                var agent = instance.AddComponent<RouteAgent>();
                agent.route = route; agent.next = start+1; agent.speed = 13; agent.usesDowntownSignals = false;
            }
        }
    }
}
