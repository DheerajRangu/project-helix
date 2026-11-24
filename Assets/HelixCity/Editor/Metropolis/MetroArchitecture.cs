using System;
using System.Collections.Generic;
using System.IO;
using HelixCity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HelixCity.EditorArt
{
    internal sealed class MetroArchitecture
    {
        static readonly string[] Names =
        {
            "Chamfered financial tower", "Concrete office terraces", "Twin-wing luxury apartments",
            "Traditional perimeter apartments", "Historic gabled commercial row", "Mall with barrel vault",
            "Hotel slab and podium", "Hospital with clinical wings", "School with courtyard",
            "Police station and service wing", "Open-deck parking garage", "Retail arcade",
            "Sawtooth warehouse", "Factory with cooling stacks", "Construction core and exposed frame"
        };

        static readonly int[][] DistrictStyles =
        {
            new[]{0,1,2,5,6,10,14}, new[]{3,4,7,8,9,11}, new[]{12,13,14,10},
            new[]{3,4,9,14}, new[]{1,5,7,9}, new[]{12,13,11,10},
        };

        static readonly float[] MinimumHeight = {70,45,48,20,12,12,36,17,10,12,14,10,12,19,30};
        static readonly float[] MaximumHeight = {187,127,136,50,29,20,83,31,18,23,30,18,20,39,68};

        readonly Mesh[] detail = new Mesh[Names.Length];
        readonly Mesh[] far = new Mesh[Names.Length];
        readonly Material[][] palette;
        readonly Material[] skyline;
        public int Count { get; private set; }
        public int[] Counts { get; } = new int[6];
        public const int TemplateCount = 15;

        public MetroArchitecture(Material[] walls, Material[] glass, Material trim, Material[] skyline)
        {
            this.skyline = skyline;
            palette = new Material[walls.Length][];
            for (int i=0; i<palette.Length; i++)
                palette[i] = new[]{walls[i], glass[i], trim};
            for (int i=0; i<Names.Length; i++)
            {
                detail[i] = Shape(i,false).Save(Names[i],MetroLandscape.Folder);
                far[i] = Shape(i,true).Save(Names[i]+" distant mesh",MetroLandscape.Folder);
            }
        }

        readonly struct Building
        {
            public readonly int style, district;
            public readonly Vector3 position, scale;
            public readonly float yaw;
            public Building(int style,int district,Vector3 position,Vector3 scale,float yaw)
            { this.style=style; this.district=district; this.position=position; this.scale=scale; this.yaw=yaw; }

            public Matrix4x4 Matrix => Matrix4x4.TRS(position,Quaternion.Euler(0,yaw,0),scale);
        }

        public void Place(Transform world, int seed, List<SectorReference> sectors, List<EditorBuildSettingsScene> buildScenes, UrbanSubdivision urban)
        {
            var plots = CreatePlots(seed,urban);
            Count = plots.Count;
            foreach (var plot in plots) Counts[plot.district]++;
            var groups = new SortedDictionary<string,List<Building>>();
            foreach (var p in plots)
            {
                int x=Mathf.FloorToInt((p.position.x+1500)/275);
                int z=Mathf.FloorToInt((p.position.z+1500)/275);
                string name=$"Metro_{x:00}_{z:00}";
                if (!groups.TryGetValue(name,out var group)) groups.Add(name,group=new List<Building>());
                group.Add(p);
            }
            Directory.CreateDirectory("Assets/HelixCity/Scenes/Metropolis");
            foreach (string previous in Directory.GetFiles("Assets/HelixCity/Scenes/Metropolis","Metro_*.unity"))
                if (!groups.ContainsKey(Path.GetFileNameWithoutExtension(previous))) AssetDatabase.DeleteAsset(previous);
            foreach (var pair in groups)
            {
                var center=Vector3.zero;
                foreach (var building in pair.Value) center+=building.position/pair.Value.Count;
                center.y=0;
                var skylineProxy = new GameObject(pair.Key+" skyline");
                skylineProxy.transform.SetParent(world,false);
                skylineProxy.transform.localPosition=center;
                for (int type=0; type<skyline.Length; type++)
                {
                    var inputs=new List<CombineInstance>();
                    foreach (var p in pair.Value)
                        if (p.district==type)
                            inputs.Add(new CombineInstance { mesh=far[p.style],
                                transform=Matrix4x4.Translate(-center)*p.Matrix });
                    if (inputs.Count==0) continue;
                    var mesh=new Mesh { name=pair.Key+" blocks "+type };
                    mesh.CombineMeshes(inputs.ToArray());
                    mesh=StoreProxy(mesh);
                    EnvironmentMesh.Instance(skylineProxy.transform,mesh,Vector3.zero,skyline[type]);
                }

                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                var root=new GameObject(pair.Key);
                SceneManager.MoveGameObjectToScene(root, scene);
                foreach (var p in pair.Value)
                {
                    var renderer = EnvironmentMesh.Instance(root.transform,detail[p.style],p.position,palette[p.district]);
                    renderer.name = MetroPlan.Districts[p.district].name + " / " + Names[p.style];
                    renderer.transform.localScale=p.scale;
                    renderer.transform.localRotation=Quaternion.Euler(0,p.yaw,0);
                    renderer.gameObject.AddComponent<MeshCollider>().sharedMesh=detail[p.style];
                    renderer.gameObject.AddComponent<SurfaceMetadata>().kind=SurfaceKind.Climbable;
                    var proxy = EnvironmentMesh.Instance(renderer.transform,far[p.style],Vector3.zero,skyline[p.district]);
                    proxy.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    var lod=renderer.gameObject.AddComponent<LODGroup>();
                    lod.SetLODs(new[]{new LOD(.065f,new Renderer[]{renderer}),new LOD(.002f,new Renderer[]{proxy})});
                    lod.RecalculateBounds();
                }
                string path=$"Assets/HelixCity/Scenes/Metropolis/{pair.Key}.unity";
                EditorSceneManager.SaveScene(scene,path);
                EditorSceneManager.CloseScene(scene,true);
                buildScenes.Add(new EditorBuildSettingsScene(path,true));
                sectors.Add(new SectorReference{scene=pair.Key,center=center,proxy=skylineProxy});
            }
        }

        static Mesh StoreProxy(Mesh mesh)
        {
            string path=$"{MetroLandscape.Folder}/{mesh.name}.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!existing) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
            EditorUtility.CopySerialized(mesh,existing);
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            return existing;
        }

        static List<Building> CreatePlots(int seed, UrbanSubdivision urban)
        {
            var random=new System.Random(seed ^ 0x76721);
            var plots=new List<Building>();
            var occupied=new List<(Vector2 center,float radius)>();
            var counts=new int[DistrictStyles.Length];
            // Establish frontages across each district before using the remaining
            // capacity to fill more bays on individual streets.
            for(int pass=0;pass<3;pass++)
            foreach (var block in urban.Blocks)
            {
                if (block.civic) continue;
                int placed=0, budget=pass==0?2:pass==1?3:int.MaxValue;
                for(int i=0;i<block.ring.Count && placed<budget;i++)
                {
                    Vector2 a=block.ring[i], b=block.ring[(i+1)%block.ring.Count];
                    float length=(b-a).magnitude;
                    if (length<34) continue;
                    Vector2 tangent=(b-a)/length, inward=new Vector2(-tangent.y,tangent.x);
                    bool industrial=block.district is 2 or 5;
                    float planWidth=industrial?30:19, planDepth=industrial?24:16;
                    float setbacks=urban.RoadHalfWidth(a,b)+5.2f;
                    int bays=Mathf.FloorToInt((length-14)/(planWidth+4));
                    if (bays==0) continue;
                    for(int bay=0;bay<bays && placed<budget;bay++)
                    {
                        // The longest street edge leaves an opening for rear court access.
                        bool longest=true;
                        for(int edge=0;edge<block.ring.Count;edge++)
                            if((block.ring[edge]-block.ring[(edge+1)%block.ring.Count]).sqrMagnitude>length*length+.1f)
                            { longest=false;break; }
                        if(longest && bays>=3 && bay==bays/2) continue;
                        var frontage=a+tangent*((bay+.5f)*length/bays);
                        var site=frontage+inward*(setbacks+planDepth/2);
                        var corners=new Vector2[4];
                        bool fits=true;
                        for(int corner=0;corner<4;corner++)
                        {
                            corners[corner]=site+tangent*((corner%2==0?-1:1)*(planWidth/2+1))
                                +inward*((corner<2?-1:1)*(planDepth/2+1));
                            if(corners[corner].x>1170 && Mathf.Abs(corners[corner].y+646)<26 ||
                                !UrbanSubdivision.Contains(block.ring,corners[corner]) ||
                                MetroPlan.CoastDistance(corners[corner])<25) { fits=false; break; }
                        }
                        if(!fits || UrbanSubdivision.InsideCore(site,220)) continue;
                        // Clearance from every street includes the width of its sidewalk.
                        foreach(var point in corners)
                        {
                            if(urban.Streets.Exists(r=>UrbanSubdivision.Distance(point,r)<r.width*.5f+2.1f) ||
                                urban.Arterials.Exists(r=>UrbanSubdivision.Distance(point,r)<r.width*.5f+2.6f))
                            { fits=false; break; }
                        }
                        if(!fits) continue;
                        float radius=Mathf.Sqrt(planWidth*planWidth+planDepth*planDepth)/2;
                        if(occupied.Exists(p=>(p.center-site).sqrMagnitude < (p.radius+radius+1)*(p.radius+radius+1))) continue;
                        int district=block.district;
                        int limit=MetroPlan.Districts[district].target-(district==0?32:0);
                        if(counts[district]>=limit) continue;
                        var styles=DistrictStyles[district];
                        int style=styles[counts[district]++%styles.Length];
                        float height=Range(random,MinimumHeight[style],MaximumHeight[style]);
                        if(district==1) height=Mathf.Clamp(height*.76f,9,43);
                        if(district==3) height=Mathf.Clamp(height,13,52);
                        if(district==4) height=Mathf.Clamp(height,14,72);
                        if(district is 2 or 5) height=Mathf.Clamp(height*.82f,9,34);
                        float ground=urban.Height(site);
                        foreach(var point in corners) ground=Mathf.Min(ground,urban.Height(point));
                        if(urban.Height(site)-ground>3.5f) { counts[district]--; continue; }
                        float yaw=Mathf.Atan2(inward.x,inward.y)*Mathf.Rad2Deg;
                        plots.Add(new Building(style,district,new Vector3(site.x,ground-.65f,site.y),
                            new Vector3(planWidth,height,planDepth),yaw));
                        occupied.Add((site,radius));
                        placed++;
                    }
                }
            }
            foreach (var road in MetroPlan.Roads)
            {
                if (road.bridge) continue;
                var a=MetroPlan.Flat(MetroPlan.Nodes[road.a]); var b=MetroPlan.Flat(MetroPlan.Nodes[road.b]);
                float length=Vector2.Distance(a,b);
                var direction=(b-a)/length;
                var right=new Vector2(direction.y,-direction.x);
                for (int side=-1; side<=1; side+=2)
                    for (float distance=29; distance<length-25; distance += 53)
                    {
                        float width=Range(random,25,43), depth=Range(random,21,35);
                        var midpoint=a+direction*distance+right*(side*(road.width*.5f+10+depth*.5f));
                        float radius=Mathf.Sqrt(width*width+depth*depth)*.5f;
                        if (midpoint.x>1150 && Mathf.Abs(midpoint.y+646)<radius+25 || urban.UrbanGround(midpoint,out _) || urban.Streets.Exists(r=>
                            UrbanSubdivision.Distance(midpoint,r)<radius+r.width*.5f+4) ||
                            Mathf.Max(Mathf.Abs(midpoint.x),Mathf.Abs(midpoint.y)) < 205+radius ||
                            MetroPlan.CoastDistance(midpoint) < radius+15) continue;
                        bool obstructed=false;
                        foreach (var other in MetroPlan.Roads)
                        {
                            if (other.a==road.a && other.b==road.b) continue;
                            if (MetroPlan.DistanceToRoad(midpoint,other,out _) < radius+other.width*.5f+3)
                            { obstructed=true; break; }
                        }
                        foreach (var previous in occupied)
                            if (Vector2.Distance(previous.center,midpoint) < previous.radius+radius+4)
                            { obstructed=true; break; }
                        if (obstructed) continue;
                        int district = UrbanSubdivision.DistrictAt(midpoint);
                        var styles=DistrictStyles[district];
                        int limit=MetroPlan.Districts[district].target-(district==0?32:0);
                        if(counts[district]>=limit) continue;
                        int style=styles[counts[district]++%styles.Length];
                        float height=Range(random,MinimumHeight[style],MaximumHeight[style]);
                        if (district!=0 && style!=1) height*=.95f;
                        float elevation=urban.Height(midpoint)-1.6f;
                        float yaw=Mathf.Atan2(direction.x,direction.y)*Mathf.Rad2Deg-90;
                        plots.Add(new Building(style,district,new Vector3(midpoint.x,elevation,midpoint.y),
                            new Vector3(width,height,depth),yaw));
                        occupied.Add((midpoint,radius));
                    }
            }
            return plots;
        }

        static float Range(System.Random random,float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());

        static EnvironmentMesh Shape(int kind,bool proxy)
        {
            var mesh=new EnvironmentMesh(proxy?1:3);
            int glass=proxy?0:1, trim=proxy?0:2;
            void Mass(float x,float z,float low,float high,float w,float d,int material,float chamfer=.055f,float taper=1)
                => Loft(mesh,material,x,z,low,high,w,d,chamfer,taper);

            switch (kind)
            {
                case 0:
                    Mass(0,0,0,.13f,1,1,0);
                    Mass(-.045f,0,.12f,.79f,.83f,.85f,glass,.18f,.87f);
                    Mass(.03f,0,.78f,1,.62f,.66f,glass,.19f,.69f);
                    break;
                case 1:
                    Mass(0,0,0,.12f,1,.94f,0);
                    Mass(-.10f,0,.12f,.63f,.79f,.84f,glass);
                    Mass(-.18f,0,.63f,.86f,.61f,.68f,glass);
                    Mass(-.23f,0,.86f,1,.46f,.54f,glass);
                    if (!proxy)
                        for(int fin=0;fin<6;fin++) Mass(-.44f+fin*.123f,-.429f,.12f,.633f,.034f,.064f,0);
                    break;
                case 2:
                    Mass(0,0,0,.09f,1,.86f,0);
                    Mass(-.245f,0,.09f,1,.41f,.71f,glass,.19f,.89f);
                    Mass(.245f,.04f,.09f,.77f,.41f,.72f,glass,.19f,.89f);
                    Mass(0,.08f,.36f,.45f,.2f,.34f,trim);
                    break;
                case 3:
                    Mass(-.34f,0,0,.90f,.30f,.94f,glass);
                    Mass(.34f,0,0,.83f,.30f,.94f,glass);
                    Mass(0,.315f,0,1,.48f,.30f,glass);
                    if (!proxy) for (int floor=1; floor<7; floor++) Mass(-.34f,-.48f,floor*.115f,floor*.115f+.025f,.31f,.12f,trim);
                    break;
                case 4:
                    for (int bay=-1; bay<=1; bay++)
                    {
                        float h=.73f+Mathf.Abs(bay)*.045f;
                        Mass(bay*.31f,0,0,h,.30f,.85f,glass);
                        Gable(mesh,trim,bay*.31f,0,h,.99f,.31f,.88f);
                    }
                    break;
                case 5:
                    Mass(0,0,0,.57f,1,.94f,0);
                    Barrel(mesh,glass,0,0,.57f,1,.61f,.82f);
                    Mass(-.40f,0,.56f,.79f,.20f,.91f,trim);
                    Mass(.40f,0,.56f,.79f,.20f,.91f,trim);
                    break;
                case 6:
                    Mass(0,0,0,.15f,1,1,0);
                    Mass(.08f,0,.15f,.94f,.73f,.51f,glass,.22f);
                    Mass(.08f,0,.94f,1,.69f,.49f,trim,.22f);
                    if(!proxy) for (int floor=1;floor<9;floor++) Mass(.08f,0,.17f+floor*.08f,.182f+floor*.08f,.78f,.55f,trim,.20f);
                    break;
                case 7:
                    Mass(0,.105f,0,1,.69f,.38f,glass);
                    foreach(float x in new[]{-.33f,.33f}) Mass(x,-.12f,0,.63f,.30f,.66f,glass);
                    Mass(.34f,.31f,.63f,.67f,.26f,.23f,trim);
                    break;
                case 8:
                    Mass(0,.31f,0,.70f,.92f,.31f,glass);
                    Mass(-.34f,-.06f,0,.67f,.24f,.67f,glass);
                    Mass(.29f,-.05f,0,.66f,.29f,.69f,glass);
                    Gable(mesh,trim,.29f,-.05f,.66f,1,.32f,.72f);
                    break;
                case 9:
                    Mass(-.17f,.11f,0,1,.64f,.60f,glass,.21f);
                    Mass(.29f,-.13f,0,.53f,.39f,.63f,0);
                    Mass(-.17f,-.285f,0,.35f,.41f,.22f,trim);
                    break;
                case 10:
                    for(int floor=0;floor<5;floor++)
                        Mass(0,0,floor*.20f,floor*.20f+.047f,.94f,.84f,trim);
                    foreach(float x in new[]{-.43f,-.18f,.18f,.43f})
                        foreach(float z in new[]{-.36f,.36f}) Mass(x,z,0,.89f,.055f,.075f,0);
                    Mass(.34f,.23f,0,1,.24f,.29f,0);
                    break;
                case 11:
                    Mass(0,.07f,0,.72f,1,.66f,glass);
                    Mass(0,-.22f,.26f,.30f,.94f,.5f,trim);
                    Mass(-.31f,.06f,.72f,.98f,.31f,.54f,0);
                    Mass(.31f,.06f,.72f,.88f,.31f,.54f,0);
                    break;
                case 12:
                    Mass(0,0,0,.62f,1,.94f,0);
                    for(int a=-1;a<=1;a++) Gable(mesh,trim,a*.31f,0,.62f,.97f,.315f,.94f);
                    Mass(.30f,-.39f,.11f,.37f,.20f,.19f,glass);
                    break;
                case 13:
                    Mass(-.20f,0,0,.50f,.58f,.86f,0);
                    Barrel(mesh,trim,-.20f,0,.50f,.74f,.56f,.84f);
                    Stack(mesh,trim,.25f,.24f,.25f,.10f,.78f);
                    Stack(mesh,trim,.25f,-.24f,.24f,.09f,.69f);
                    Loft(mesh,0,-.33f,.24f,.66f,1,.11f,.11f,.5f,.80f);
                    break;
                default:
                    Mass(-.25f,.18f,0,1,.28f,.34f,0);
                    for (int floor=0;floor<7;floor++) Mass(0,0,.078f+floor*.125f,.104f+floor*.125f,.85f,.78f,0);
                    foreach(float x in new[]{-.39f,-.05f,.39f})
                        foreach(float z in new[]{-.34f,.34f}) Mass(x,z,0,.86f,.041f,.049f,trim);
                    Mass(.29f,.27f,0,.97f,.031f,.031f,trim);
                    Mass(.10f,.27f,.928f,.951f,.58f,.035f,trim);
                    break;
            }
            if (!proxy)
            {
                // Shared minimum ground-floor datum and a readable service/entrance band.
                Mass(0,0,0,.045f,.99f,.93f,0);
                Mass(-.12f,-.448f,.035f,.105f,.21f,.058f,glass);
                Mass(-.12f,-.488f,.104f,.123f,.25f,.10f,trim);
                // Change the ground-floor rhythm from the upper glass. The entrance
                // plane is offset from the wall and flanked by repeated structural piers.
                for(int bay=-2;bay<=2;bay++)
                {
                    float x=bay*.176f;
                    Mass(x,-.477f,.034f,.112f,.021f,.054f,trim);
                    if(bay<2) Mass(x+.088f,-.482f,.043f,.093f,.129f,.014f,glass);
                }
                if(kind is 0 or 1 or 2 or 6)
                {
                    Mass(0,0,.12f,.137f,.96f,.89f,trim);
                    for(int fin=-2;fin<=2;fin++)
                        Mass(fin*.147f,-.421f,.15f,.48f,.022f,.032f,trim);
                }
                else if(kind is 3 or 4 or 11)
                {
                    Mass(0,-.32f,.19f,.23f,.91f,.115f,trim);
                    for(int window=-2;window<=2;window++)
                        Mass(window*.165f,-.383f,.24f,.34f,.098f,.025f,glass);
                }
                else
                {
                    Mass(-.29f,-.44f,.035f,.093f,.23f,.040f,trim);
                    Mass(.30f,-.45f,.092f,.13f,.26f,.07f,trim);
                }
            }
            return mesh;
        }

        static void Loft(EnvironmentMesh mesh,int slot,float x,float z,float low,float high,float w,float d,float cut,float taper)
        {
            var a=Ring(low,1); var b=Ring(high,taper);
            mesh.Face(slot,Vector3.up,b);
            for(int i=0;i<a.Length;i++)
            {
                int next=(i+1)%a.Length;
                var normal=(a[i]+a[next])*.5f-new Vector3(x,low,z);
                mesh.Face(slot,normal,a[i],a[next],b[next],b[i]);
            }
            Vector3[] Ring(float y,float scale)
            {
                float l=w*scale*.5f, r=d*scale*.5f, c=Mathf.Min(l,r)*cut;
                return new[]{new Vector3(x-l+c,y,z-r),new Vector3(x+l-c,y,z-r),
                    new Vector3(x+l,y,z-r+c),new Vector3(x+l,y,z+r-c),
                    new Vector3(x+l-c,y,z+r),new Vector3(x-l+c,y,z+r),
                    new Vector3(x-l,y,z+r-c),new Vector3(x-l,y,z-r+c)};
            }
        }

        static void Gable(EnvironmentMesh m,int slot,float x,float z,float y,float top,float w,float d) =>
            m.Extrude(slot,new[]{new Vector2(x-w*.5f,y),new Vector2(x+w*.5f,y),new Vector2(x,top)},z-d*.5f,z+d*.5f);

        static void Barrel(EnvironmentMesh m,int slot,float x,float z,float bottom,float top,float width,float depth)
        {
            var section=new Vector2[11];
            for(int i=0;i<section.Length;i++)
            {
                float angle=i*Mathf.PI/(section.Length-1);
                section[i]=new Vector2(x+Mathf.Cos(angle)*width*.5f,bottom+Mathf.Sin(angle)*(top-bottom));
            }
            m.Extrude(slot,section,z-depth*.5f,z+depth*.5f);
        }

        static void Stack(EnvironmentMesh mesh,int slot,float x,float z,float width,float waist,float top)
        {
            Loft(mesh,slot,x,z,0,top*.62f,width,width,.73f,waist/width);
            Loft(mesh,slot,x,z,top*.62f,top,waist,waist,.73f,1.58f);
        }
    }
}
