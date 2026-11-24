using System;
using System.Collections.Generic;
using UnityEngine;

namespace HelixCity
{
    public sealed class UrbanSubdivision
    {
        public readonly struct Street
        {
            public readonly Vector2 a, b;
            public readonly float width;
            public Street(Vector2 a, Vector2 b, float width) { this.a=a; this.b=b; this.width=width; }
        }

        public sealed class Block
        {
            public readonly List<Vector2> ring;
            public readonly Rect bounds;
            public readonly int district;
            public readonly float area;
            public readonly bool civic;
            public Vector2 Center => Centroid(ring);
            public Block(List<Vector2> ring, int district, bool civic)
            {
                this.ring=ring; this.district=district; this.civic=civic;
                bounds=Bounds(ring); area=Area(ring);
            }
        }

        public readonly List<Street> Streets = new();
        public readonly List<Block> Blocks = new();
        public readonly List<Street> Arterials = new();
        readonly List<Block> districts = new();

        public static UrbanSubdivision Build(int seed)
        {
            var plan = new UrbanSubdivision();
            foreach (var road in MetroPlan.Roads)
                if (!road.bridge)
                    plan.Arterials.Add(new Street(MetroPlan.Flat(MetroPlan.Nodes[road.a]),
                        MetroPlan.Flat(MetroPlan.Nodes[road.b]),road.width));
            // The four outer edges of the preserved grid close the surrounding arterial faces.
            Vector2[] core = {new(-180,-180),new(180,-180),new(180,180),new(-180,180)};
            for (int i=0;i<4;i++) plan.Arterials.Add(new Street(core[i],core[(i+1)%4],20));
            var random=new System.Random(seed ^ 0x32592);
            foreach (var region in Faces(plan.Arterials))
            {
                float area=Area(region);
                var center=Centroid(region);
                if (area < 3000 || InsideCore(center,181) ||
                    MetroPlan.CoastDistance(center)<40 || MetroPlan.GroundHeight(center)>37) continue;
                int district=DistrictAt(center);
                plan.districts.Add(new Block(region,district,false));
                plan.Split(region,district,random,0);
            }
            // Keep space for one civic site in each of the four districts with a new landmark.
            foreach (int district in new[]{1,2,3,4})
            {
                int best=-1;
                float score=float.PositiveInfinity;
                for(int i=0;i<plan.Blocks.Count;i++)
                {
                    var block=plan.Blocks[i];
                    if(block.district!=district || block.area<4200 || block.bounds.width<55 || block.bounds.height<55) continue;
                    float distance=(block.Center-MetroPlan.Districts[district].hub).sqrMagnitude;
                    if(distance>=score) continue;
                    score=distance; best=i;
                }
                if (best>=0)
                {
                    var site=plan.Blocks[best];
                    plan.Blocks[best]=new Block(site.ring,site.district,true);
                }
            }
            return plan;
        }

        void Split(List<Vector2> polygon,int district,System.Random random,int depth)
        {
            Rect bounds=Bounds(polygon);
            float area=Area(polygon);
            float target=district is 2 or 5 ? 132 : district==4 ? 108 : 87;
            if (depth<7 && area>target*target*.80f && Mathf.Max(bounds.width,bounds.height)>target*1.13f)
            {
                bool preferX=bounds.width>=bounds.height;
                for (int attempt=0;attempt<6;attempt++)
                {
                    bool useX=attempt<3?preferX:!preferX;
                    float fraction=.45f+(float)random.NextDouble()*.10f;
                    float at=useX?Mathf.Lerp(bounds.xMin,bounds.xMax,fraction):Mathf.Lerp(bounds.yMin,bounds.yMax,fraction);
                    if (!Bisect(polygon,useX,at,out var left,out var right,out var street)) continue;
                    if (!Usable(left) || !Usable(right) || street.width<45) continue;
                    if (!DryStreet(street.a,street.b)) continue;
                    Streets.Add(new Street(street.a,street.b,depth==0 && street.width>170 ? 13 : district is 2 or 5 ? 10 : 8));
                    Split(left,district,random,depth+1);
                    Split(right,district,random,depth+1);
                    return;
                }
            }
            if (area>=1800 && MetroPlan.CoastDistance(Centroid(polygon))>25)
                Blocks.Add(new Block(polygon,district,false));
        }

        static bool Usable(List<Vector2> polygon)
        {
            var bounds=Bounds(polygon);
            float area=Area(polygon);
            return area>=2400 && area/Mathf.Max(bounds.width,bounds.height)>=23;
        }

        public static bool HarborApproach(Vector2 p,float halfWidth=21) =>
            p.x>=1176 && p.x<=1477 && Mathf.Abs(p.y+646)<=halfWidth;

        static bool DryStreet(Vector2 a,Vector2 b)
        {
            for (int i=0;i<=12;i++)
            {
                Vector2 p=Vector2.Lerp(a,b,i/12f);
                if (InsideCore(p,194) || MetroPlan.CoastDistance(p)<12 || MetroPlan.GroundHeight(p)>48) return false;
            }
            return true;
        }

        public static bool InsideCore(Vector2 p,float width) => Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.y))<width;

        public bool UrbanGround(Vector2 p,out int district)
        {
            district=-1;
            if(HarborApproach(p)){district=5; return true;}
            if (InsideCore(p,202) || MetroPlan.CoastDistance(p)<10) return false;
            foreach (var zone in districts)
                if (zone.bounds.Contains(p) && Contains(zone.ring,p)) { district=zone.district; return true; }
            return false;
        }

        public float Height(Vector2 p)
        {
            float source=MetroPlan.GroundHeight(p);
            if (InsideCore(p,202)) return source;
            if(p.x>=1176 && p.x<=1480)
            {
                float apron=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(21,37,Mathf.Abs(p.y+646)));
                float start=Mathf.InverseLerp(1176,1190,p.x);
                if(apron>0 && start>0) return Mathf.Lerp(source,-.78f,apron*start);
            }
            foreach (var road in Streets)
                if (Distance(p,road)<road.width*.5f+4) return -.22f;
            if (!UrbanGround(p,out _)) return source;
            // Fade back into slopes and shore outside the graded development envelope.
            float dry=Mathf.InverseLerp(10,42,MetroPlan.CoastDistance(p));
            return Mathf.Lerp(source,-.22f,dry*(1-Mathf.InverseLerp(28,51,source)));
        }

        public static int DistrictAt(Vector2 site)
        {
            int result=0;
            float best=float.PositiveInfinity;
            for(int i=0;i<MetroPlan.Districts.Length;i++)
            {
                var d=MetroPlan.Districts[i];
                var delta=site-d.hub;
                float score=delta.x*delta.x/(d.bounds.x*d.bounds.x)+delta.y*delta.y/(d.bounds.y*d.bounds.y);
                if(score<best) { best=score; result=i; }
            }
            return result;
        }

        public float RoadHalfWidth(Vector2 a,Vector2 b)
        {
            Vector2 middle=(a+b)*.5f;
            foreach (var road in Streets) if (Distance(middle,road)<.35f) return road.width*.5f;
            foreach (var road in Arterials) if (Distance(middle,road)<.35f) return road.width*.5f;
            return 5;
        }

        public static float Distance(Vector2 p,Street e)
        {
            var d=e.b-e.a;
            return Vector2.Distance(e.a+d*Mathf.Clamp01(Vector2.Dot(p-e.a,d)/d.sqrMagnitude),p);
        }

        public static float Area(List<Vector2> ring)
        {
            float sum=0;
            for(int i=0;i<ring.Count;i++) sum+=Cross(ring[i],ring[(i+1)%ring.Count]);
            return sum*.5f;
        }

        static Vector2 Centroid(List<Vector2> ring)
        {
            var sum=Vector2.zero;
            float count=0;
            for(int i=0;i<ring.Count;i++)
            {
                Vector2 a=ring[i], b=ring[(i+1)%ring.Count];
                float cross=Cross(a,b);
                sum+=(a+b)*cross;
                count+=cross;
            }
            return sum/(3*count);
        }

        public static bool Contains(List<Vector2> ring,Vector2 point)
        {
            bool inside=false;
            for(int i=0,j=ring.Count-1;i<ring.Count;j=i++)
            {
                Vector2 a=ring[i],b=ring[j];
                if((a.y>point.y)!=(b.y>point.y) && point.x<(b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x) inside=!inside;
            }
            return inside;
        }

        static Rect Bounds(List<Vector2> ring)
        {
            Vector2 low=ring[0],high=low;
            foreach(var p in ring) { low=Vector2.Min(low,p); high=Vector2.Max(high,p); }
            return Rect.MinMaxRect(low.x,low.y,high.x,high.y);
        }

        static bool Bisect(List<Vector2> ring,bool x,float at,out List<Vector2> left,out List<Vector2> right,out Street cut)
        {
            left=new List<Vector2>();right=new List<Vector2>();cut=default;
            var hits=new List<Vector2>(2);
            float Axis(Vector2 p)=>x?p.x:p.y;
            for(int i=0;i<ring.Count;i++)
            {
                var a=ring[i];var b=ring[(i+1)%ring.Count];
                float u=Axis(a)-at,v=Axis(b)-at;
                if(Mathf.Abs(u)<.01f) return false;
                (u<0?left:right).Add(a);
                if (u*v>=0) continue;
                var p=Vector2.LerpUnclamped(a,b,u/(u-v));
                left.Add(p);right.Add(p);hits.Add(p);
            }
            if(hits.Count!=2 || left.Count<3 || right.Count<3) return false;
            cut=new Street(hits[0],hits[1],Vector2.Distance(hits[0],hits[1]));
            return true;
        }

        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;

        static List<List<Vector2>> Faces(List<Street> edges)
        {
            var points=new List<Vector2>();
            var adjacent=new List<List<int>>();
            int Vertex(Vector2 p)
            {
                for(int i=0;i<points.Count;i++) if((points[i]-p).sqrMagnitude<.01f) return i;
                points.Add(p); adjacent.Add(new List<int>()); return points.Count-1;
            }

            foreach (var a in edges)
            {
                var offsets=new List<float>{0,1};
                var delta=a.b-a.a;
                foreach (var b in edges)
                {
                    var direction=b.b-b.a;
                    float cross=Cross(delta,direction);
                    if(Mathf.Abs(cross)<.001f) continue;
                    float t=Cross(b.a-a.a,direction)/cross,u=Cross(b.a-a.a,delta)/cross;
                    if(t>.0001f && t<.9999f && u>=-.0001f && u<=1.0001f) offsets.Add(t);
                }
                offsets.Sort();
                int previous=Vertex(a.a);
                for(int j=1;j<offsets.Count;j++)
                {
                    int next=Vertex(a.a+delta*offsets[j]);
                    if(previous!=next && !adjacent[previous].Contains(next))
                    { adjacent[previous].Add(next); adjacent[next].Add(previous); }
                    previous=next;
                }
            }
            for(int i=0;i<adjacent.Count;i++)
            {
                Vector2 origin=points[i];
                adjacent[i].Sort((a,b)=>Angle(points[a]-origin).CompareTo(Angle(points[b]-origin)));
            }
            var visited=new HashSet<(int,int)>();
            var regions=new List<List<Vector2>>();
            for(int v=0;v<points.Count;v++)
                foreach(int w in adjacent[v])
                {
                    if(visited.Contains((v,w))) continue;
                    int a=v,b=w;
                    var ring=new List<Vector2>();
                    var ringIds=new HashSet<int>();
                    bool simple=true;
                    do
                    {
                        if(!visited.Add((a,b))) { simple=false; break; }
                        if(!ringIds.Add(a)) simple=false;
                        ring.Add(points[a]);
                        var outgoing=adjacent[b];
                        int next=outgoing[(outgoing.IndexOf(a)+outgoing.Count-1)%outgoing.Count];
                        a=b;b=next;
                    } while(a!=v || b!=w);
                    if(simple && ring.Count>=3 && Area(ring)>0) regions.Add(ring);
                }
            return regions;
        }

        static float Angle(Vector2 v)=>Mathf.Atan2(v.y,v.x);

        public List<string> Validate()
        {
            var errors=new List<string>();
            if(Blocks.Count<35 || Streets.Count<25) errors.Add("Too few urban blocks or local streets.");
            var connected=new List<Street>(Arterials);
            foreach(var road in Streets)
            {
                bool Reaches(Vector2 p)=>connected.Exists(edge=>Distance(p,edge)<.30f);
                if(!Reaches(road.a) || !Reaches(road.b) || !DryStreet(road.a,road.b))
                    errors.Add($"Orphan or invalid local road {road.a} to {road.b}.");
                connected.Add(road);
            }
            foreach(var block in Blocks)
                if(block.area<1800 || block.ring.Count<3)
                    errors.Add("Invalid block geometry.");
            return errors;
        }
    }
}
