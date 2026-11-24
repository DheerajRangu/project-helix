using HelixCity;
using UnityEditor;
using UnityEngine;

namespace HelixCity.EditorArt
{
    internal static class NeighborhoodArt
    {
        static readonly Vector3 Up=Vector3.up;
        static Vector3 At(Vector2 p,float y)=>new Vector3(p.x,y,p.y);

        public static void Place(Transform world,UrbanSubdivision urban,Material asphalt,Material paving,Material paint,Material[] civic,Transform player)
        {
            var root=new GameObject("Developed neighbourhoods").transform;
            root.SetParent(world,false);
            var streets=new EnvironmentMesh(2);
            var markings=new EnvironmentMesh(1);
            foreach(var edge in urban.Streets)
            {
                var a=edge.a;var b=edge.b;
                var tangent=(b-a).normalized;var right=new Vector2(-tangent.y,tangent.x);
                float length=Vector2.Distance(a,b), half=edge.width*.5f;
                Strip(streets,0,a,b,right,-half,half,.055f);
                Sidewalks(streets,urban,edge,tangent,right,length);
                for(float distance=10;distance<length-10;distance+=9.5f)
                    Strip(markings,0,a+tangent*distance,a+tangent*(distance+2.7f),right,-.06f,.06f,.070f);
                if(edge.width<12) continue;
                for (int side=-1;side<=1;side+=2)
                    for (float d=9;d<length-10;d+=5.5f)
                        Strip(markings,0,a+tangent*d,a+tangent*(d+3), right,side*2.8f-.065f,side*2.8f+.065f,.073f);
            }
            var roads=EnvironmentMesh.Instance(root,streets.Save("Neighbourhood road and sidewalk ribbons",MetroLandscape.Folder),
                Vector3.zero,asphalt,paving);
            roads.gameObject.AddComponent<MeshCollider>().sharedMesh=roads.GetComponent<MeshFilter>().sharedMesh;
            roads.gameObject.AddComponent<SurfaceMetadata>().kind=SurfaceKind.Ground;
            EnvironmentMesh.Instance(root,markings.Save("Neighbourhood lane paint",MetroLandscape.Folder),Vector3.zero,paint);

            var yards=new EnvironmentMesh(1);
            foreach(var block in urban.Blocks)
            {
                if(block.civic) Landmark(root,block,paving,civic);
                else AddCourtyard(yards,block);
            }
            var courtyard=EnvironmentMesh.Instance(root,yards.Save("Neighbourhood paved courts",MetroLandscape.Folder),Vector3.zero,paving);
            courtyard.gameObject.AddComponent<MeshCollider>().sharedMesh=courtyard.GetComponent<MeshFilter>().sharedMesh;
            courtyard.gameObject.AddComponent<SurfaceMetadata>().kind=SurfaceKind.Ground;
            Harbor(root,paving,civic);
            Population(root,urban,player);
        }

        static void Sidewalks(EnvironmentMesh mesh,UrbanSubdivision urban,UrbanSubdivision.Street edge,
            Vector2 tangent,Vector2 right,float length)
        {
            var breaks=new System.Collections.Generic.List<(float from,float to)>();
            var a=edge.a;
            foreach(var branch in urban.Streets)
            {
                if(branch.a==edge.a && branch.b==edge.b) continue;
                Add(branch.a); Add(branch.b);
                void Add(Vector2 endpoint)
                {
                    float t=Vector2.Dot(endpoint-a,tangent);
                    if(t<.3f || t>length-.3f || Mathf.Abs(Vector2.Dot(endpoint-a,right))>.21f) return;
                    float width=branch.width*.5f+2.2f;
                    breaks.Add((t-width,t+width));
                }
            }
            breaks.Sort((x,y)=>x.from.CompareTo(y.from));
            float start=Mathf.Min(length*.2f,edge.width*.5f+2);
            float end=length-start;
            // Endpoints also lie on this road, so get the wider adjoining carriageway at each end.
            foreach(var road in urban.Arterials)
            {
                if(UrbanSubdivision.Distance(edge.a,road)<.21f) start=Mathf.Max(start,road.width*.5f+2);
                if(UrbanSubdivision.Distance(edge.b,road)<.21f) end=Mathf.Min(end,length-road.width*.5f-2);
            }
            foreach(var gap in breaks)
            {
                AddPair(start,Mathf.Min(end,gap.from));
                start=Mathf.Max(start,gap.to);
            }
            AddPair(start,end);

            void AddPair(float from,float to)
            {
                if(to-from<.2f) return;
                foreach(int side in new[]{-1,1})
                    Strip(mesh,1,a+tangent*from,a+tangent*to,right,side*edge.width*.5f,side*(edge.width*.5f+1.9f),.14f);
            }
        }

        static void Strip(EnvironmentMesh mesh,int slot,Vector2 a,Vector2 b,Vector2 right,float l,float r,float y)
        {
            mesh.Face(slot,Up,At(a+right*l,y),At(b+right*l,y),At(b+right*r,y),At(a+right*r,y));
        }

        static void AddCourtyard(EnvironmentMesh mesh,UrbanSubdivision.Block block)
        {
            var center=block.Center;
            int longest=0;float best=0;
            for(int i=0;i<block.ring.Count;i++)
            {
                float length=(block.ring[i]-block.ring[(i+1)%block.ring.Count]).sqrMagnitude;
                if(length>best){best=length;longest=i;}
            }
            var entrance=(block.ring[longest]+block.ring[(longest+1)%block.ring.Count])*.5f;
            var direction=(center-entrance).normalized;
            float distance=(center-entrance).magnitude;
            if(distance<30 || !UrbanSubdivision.Contains(block.ring,center)) return;
            var right=new Vector2(-direction.y,direction.x);
            // A small rear service court is reached through the reserved mid-frontage gap.
            float width=Mathf.Min(12,distance*.29f);
            var a=center-direction*width;var b=center+direction*width;
            if(!UrbanSubdivision.Contains(block.ring,a+right*width) ||
                !UrbanSubdivision.Contains(block.ring,b-right*width)) return;
            Strip(mesh,0,a,b,right,-width,width,.018f);
            Strip(mesh,0,entrance+direction*9,center,right,-1.75f,1.75f,.024f);
        }

        static void Population(Transform parent,UrbanSubdivision urban,Transform player)
        {
            for(int district=0;district<6;district++)
            {
                UrbanSubdivision.Block selected=null;
                float best=float.PositiveInfinity;
                foreach(var block in urban.Blocks)
                {
                    if(block.district!=district || block.civic || block.ring.Count<4 || block.area<4300) continue;
                    bool local=true;
                    for(int i=0;i<block.ring.Count;i++)
                    {
                        var midpoint=(block.ring[i]+block.ring[(i+1)%block.ring.Count])*.5f;
                        if(!urban.Streets.Exists(r=>UrbanSubdivision.Distance(midpoint,r)<.3f)) { local=false; break; }
                    }
                    if(!local) continue;
                    float score=(block.Center-MetroPlan.Districts[district].hub).sqrMagnitude;
                    if(score<best){best=score; selected=block;}
                }
                if(selected==null) continue;
                var root=new GameObject(MetroPlan.Districts[district].name+" local population").transform;
                root.SetParent(parent,false);
                var car=AssetDatabase.LoadAssetAtPath<GameObject>(
                    $"Assets/HelixCity/Art/StreetModels/{VehicleKit.Names[district is 2 or 5 ? 3 : district%3]}.prefab");
                if(car)
                {
                    var vehicle=(GameObject)PrefabUtility.InstantiatePrefab(car,root);
                    Attach(vehicle,selected,urban,player,false);
                }
                string outfit=district is 2 or 5?"Mechanic":district==4?"Archivist":district==0?"Commuter":"Visitor";
                var person=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/HelixCity/Art/StreetModels/{outfit}.prefab");
                if(person)
                {
                    var walker=(GameObject)PrefabUtility.InstantiatePrefab(person,root);
                    Attach(walker,selected,urban,player,true);
                }
            }
        }

        static void Attach(GameObject obj,UrbanSubdivision.Block block,UrbanSubdivision urban,Transform player,bool pedestrian)
        {
            var route=new System.Collections.Generic.List<Vector3>();
            for(int i=0;i<block.ring.Count;i++)
            {
                var a=block.ring[i]; var b=block.ring[(i+1)%block.ring.Count];
                var d=(b-a).normalized; var inward=new Vector2(-d.y,d.x);
                float offset=pedestrian?urban.RoadHalfWidth(a,b)+.85f:1.85f;
                route.Add(At(a+d*4+inward*offset,pedestrian?.15f:.07f));
                route.Add(At(b-d*4+inward*offset,pedestrian?.15f:.07f));
            }
            obj.transform.SetPositionAndRotation(route[0],Quaternion.LookRotation(route[1]-route[0]));
            var agent=obj.AddComponent<RouteAgent>();
            agent.route=route.ToArray(); agent.next=1; agent.pedestrian=pedestrian;
            agent.speed=pedestrian?1.35f:6.2f;
            agent.usesDowntownSignals=false; agent.simulationFocus=player;
        }

        static void Harbor(Transform world,Material concrete,Material[] palette)
        {
            var root=new GameObject("Stormgate cargo quay").transform;
            root.SetParent(world,false);
            var node=MetroPlan.Nodes[39];
            float shore=node.x;
            while(shore<1420 && MetroPlan.CoastDistance(new Vector2(shore,node.z))>0) shore+=3;
            float end=Mathf.Min(1475,shore+48), length=end-node.x;
            root.localPosition=new Vector3(node.x,0,node.z);
            var deck=Geometry.Box("Cargo wharf deck",root,new Vector3(length/2,-.32f,0),
                new Vector3(length,.78f,40),concrete);
            deck.AddComponent<SurfaceMetadata>().kind=SurfaceKind.Ground;
            var kit=new EnvironmentMesh(3);
            for(float x=25;x<length-8;x+=15)
            {
                foreach(int side in new[]{-1,1})
                {
                    var foot=new Vector3(x,-7,side*17);
                    kit.Branch(0,foot,foot+Up*7,.54f,.54f,7);
                }
                if(x>length-35) continue;
                for(int tier=0;tier<2;tier++)
                {
                    float y=1.35f+2.6f*tier;
                    kit.FrameBar((int)x%2==0?0:1,x,y,11.8f,2.59f,-15,-12.5f);
                    for(int rib=-5;rib<=5;rib++)
                        kit.FrameBar(2,x+rib,y,.067f,2.51f,-15.046f,-14.96f);
                }
            }
            foreach(float x in new[]{length-19,length-42})
            {
                foreach(int side in new[]{-1,1})
                {
                    var foot=new Vector3(x+side*3.8f,0,13);
                    var upper=foot+new Vector3(-side*.9f,23,0);
                    kit.Branch(1,foot,upper,.57f,.46f,6);
                    kit.Branch(1,upper,upper+new Vector3(0,0,16),.52f,.37f,6);
                }
                kit.Branch(2,new Vector3(x-3,23,13),new Vector3(x+3,23,13),.46f,.46f,6);
                kit.Branch(2,new Vector3(x,23,28),new Vector3(x,11,28),.062f,.062f,5);
            }
            var renderer=EnvironmentMesh.Instance(root,kit.Save("Stormgate containers and gantries",MetroLandscape.Folder),
                Vector3.zero,palette[1],palette[3],palette[2]);
            renderer.gameObject.AddComponent<MeshCollider>().sharedMesh=renderer.GetComponent<MeshFilter>().sharedMesh;
        }

        static void Landmark(Transform root,UrbanSubdivision.Block block,Material paving,Material[] materials)
        {
            string[] names={"","Liberty Square","Titan Power Station","Spine Nest","Blackwall Citadel"};
            string name=names[block.district];
            var center=block.Center;
            float edgeClearance=float.PositiveInfinity;
            for(int i=0;i<block.ring.Count;i++)
                edgeClearance=Mathf.Min(edgeClearance, UrbanSubdivision.Distance(center,
                    new UrbanSubdivision.Street(block.ring[i],block.ring[(i+1)%block.ring.Count],0)));
            float scale=Mathf.Clamp(edgeClearance/36,.55f,1.12f);
            var site=new GameObject(name).transform;
            site.SetParent(root,false);
            site.localPosition=At(center,.25f);
            site.localScale=Vector3.one*scale;
            Geometry.Box("Civic forecourt",site,new Vector3(0,-.31f,0),new Vector3(49,.45f,49),paving);
            var building=new EnvironmentMesh(5);
            switch(block.district)
            {
                case 1:
                    building.FrameBar(0,0,5.5f,35,11,10,19);
                    building.FrameBar(2,0,12,17,2.4f,7.4f,20.5f);
                    building.Extrude(0,new[]{new Vector2(-10,13.2f),new Vector2(10,13.2f),new Vector2(0,18)},8.8f,19);
                    for(int i=-3;i<=3;i++)
                        building.Branch(2,new Vector3(i*2.75f,.1f,7.4f),new Vector3(i*2.75f,11.2f,7.4f),.53f,.38f,10);
                    building.Branch(2,new Vector3(0,0,-6),new Vector3(0,.68f,-6),5.4f,4.8f,16);
                    building.Branch(3,new Vector3(0,.68f,-6),new Vector3(0,6.4f,-6),.65f,.39f,9);
                    break;
                case 2:
                    building.FrameBar(1,0,4.9f,35,9.8f,9,20);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var a=new Vector3(side*10,0,-6);var b=a+Up*13;var c=b+Up*16;
                        building.Branch(2,a,b,7.1f,3.7f,20);
                        building.Branch(2,b,c,3.7f,5.5f,20);
                        building.Branch(1,a+new Vector3(0,2,4),new Vector3(side*10,2,13),.85f,.85f,10);
                        building.Branch(0,new Vector3(side*14,8,16),new Vector3(side*14,38,16),1.6f,1.15f,12);
                    }
                    break;
                case 3:
                    building.FrameBar(0,0,5,32,10,-13,15);
                    building.FrameBar(0,-5,18,19,27,-8,12);
                    building.FrameBar(1,-6,38,14,15,-4,8);
                    for(int i=0;i<12;i++)
                    {
                        float angle=i*2.4f;
                        var a=new Vector3(Mathf.Cos(angle)*18,.25f,Mathf.Sin(angle)*16);
                        var b=new Vector3(Mathf.Cos(angle)*9,11+i*1.1f,Mathf.Sin(angle)*9);
                        var c=new Vector3(-4+Mathf.Cos(angle)*5,24+i,Mathf.Sin(angle)*5);
                        building.Branch(1,a,b,1.35f,.77f,7);
                        building.Branch(i%4==0?3:1,b,c,.77f,.14f,7);
                    }
                    break;
                case 4:
                    building.FrameBar(1,0,4,38,8,-12,16);
                    building.FrameBar(4,-9,21,11.4f,34,-8,10);
                    building.FrameBar(4,9,29,11.4f,50,-6,11);
                    building.FrameBar(2,0,20,25,5,-5,8);
                    building.FrameBar(1,9,55,9,4,-4,9);
                    for(int i=-6;i<=6;i++)
                        building.FrameBar(2,i*2.65f,6.2f,.31f,11,-12.2f,-11.8f);
                    break;
            }
            // A small district identification plate also keeps the material slots consistent.
            building.FrameBar(4,0,1.05f,3.5f,.66f,-18.25f,-18.05f);
            var mesh=building.Save(name,MetroLandscape.Folder);
            var renderer=EnvironmentMesh.Instance(site,mesh,Vector3.zero,materials);
            renderer.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            var marker=new GameObject(name.ToUpperInvariant());
            marker.transform.SetParent(site,false);
            marker.transform.localPosition=new Vector3(0,1.05f,-18.27f);
            var text=marker.AddComponent<TextMesh>();
            text.text=name;text.characterSize=.09f;text.fontSize=42;text.anchor=TextAnchor.MiddleCenter;
            text.color=new Color(.95f,.89f,.73f);
            marker.AddComponent<DepthSign>();
        }
    }
}
