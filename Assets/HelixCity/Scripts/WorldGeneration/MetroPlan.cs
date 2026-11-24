using System.Collections.Generic;
using UnityEngine;

namespace HelixCity
{
    public static class MetroPlan
    {
        public const float HalfExtent = 1500;
        public const float WaterLevel = -2.85f;
        public const float BridgeZ = -180;
        public const float BridgeWest = 425;
        public const float BridgeEast = 680;

        public readonly struct District
        {
            public readonly string name;
            public readonly Vector2 hub;
            public readonly Vector2 bounds;
            public readonly int target;

            public District(string name, float x, float z, float width, float depth, int target)
            {
                this.name = name;
                hub = new Vector2(x, z);
                bounds = new Vector2(width, depth);
                this.target = target;
            }
        }

        public readonly struct Road
        {
            public readonly int a, b;
            public readonly float width;
            public readonly bool bridge;
            public Road(int a, int b, float width, bool bridge = false)
            { this.a = a; this.b = b; this.width = width; this.bridge = bridge; }
        }

        public static readonly District[] Districts =
        {
            new District("Central Downtown", -205, 26, 760, 570, 140),
            new District("Old Town", -537, -627, 510, 490, 120),
            new District("Ironworks", 1055, 297, 500, 480, 65),
            new District("Red Zone", -775, 587, 540, 460, 85),
            new District("Blackwall Research", -84, 753, 570, 430, 40),
            new District("Stormgate Harbor", 1010, -520, 520, 480, 50),
        };

        // Downtown road ports retain the existing right-of-way and ground elevation.
        public static readonly Vector3[] Nodes =
        {
            P(180,-180), P(310,-180), P(BridgeWest,BridgeZ,5.3f), P(BridgeEast,BridgeZ,5.3f),
            P(870,-180), P(942,-545), P(1040,280), P(1005,519),
            P(180,180), P(302,170), P(267,600), P(-97,799), P(-480,784), P(-820,543),
            P(-779,153), P(-586,-204), P(-688,-583), P(-477,-802), P(-183,-669),
            P(-180,-180), P(-180,180), P(-377,188), P(235,-452), P(58,-588), P(1097,-698),
            P(470,BridgeZ,9), P(635,BridgeZ,9), P(1220,342), P(1160,-365),
            P(-333,500), P(35,505), P(-480,-415), P(-295,-445), P(840,82), P(1139,19),
            P(-1095,491), P(-980,253), P(-756,-348), P(-852,-575), P(1180,-646),
            P(-138,359), P(62,340), P(-280,-82), P(-302,-263), P(340,-399), P(347,-16),
        };

        public static readonly Road[] Roads =
        {
            new Road(0,1,20), new Road(1,2,20), new Road(2,25,20,true), new Road(25,26,20,true),
            new Road(26,3,20,true), new Road(3,4,20), new Road(4,5,20), new Road(4,33,20),
            new Road(33,6,18), new Road(6,7,16), new Road(6,27,16), new Road(27,34,16),
            new Road(34,33,16), new Road(34,28,16), new Road(28,5,16), new Road(5,24,16),
            new Road(24,39,14), new Road(39,28,16),
            new Road(1,45,16), new Road(45,9,16), new Road(8,9,20), new Road(9,10,20),
            new Road(10,11,20), new Road(11,12,18), new Road(12,13,16), new Road(13,14,16),
            new Road(14,15,18), new Road(15,16,18), new Road(16,17,16), new Road(17,18,16),
            new Road(18,23,18), new Road(23,22,18), new Road(22,44,16), new Road(44,1,16),
            new Road(18,19,18), new Road(19,15,18), new Road(20,21,18), new Road(21,14,18),
            new Road(21,29,16), new Road(29,12,16), new Road(29,30,16), new Road(30,10,16),
            new Road(30,41,14), new Road(41,40,14), new Road(40,21,14), new Road(41,9,16),
            new Road(15,31,14), new Road(31,32,14), new Road(32,18,14), new Road(31,17,16),
            new Road(15,37,14), new Road(37,38,14), new Road(38,16,14), new Road(13,35,14),
            new Road(35,36,14), new Road(36,14,14), new Road(21,42,14), new Road(42,43,14),
            new Road(43,19,14), new Road(43,32,14),
        };

        static Vector3 P(float x, float z, float y = .045f) => new Vector3(x,y,z);
        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        public static float CoastDistance(Vector2 p)
        {
            float mainland = Mathf.Max(Ellipse(p, -452, 192, 1060, 1130),
                Ellipse(p, -510, -507, 691, 565));
            float channelBank = 423 + 48 * Mathf.Sin((p.y + 180) * .0054f) + 16 * Mathf.Sin((p.y + 180) * .013f);
            mainland = Mathf.Max(Mathf.Min(mainland, channelBank - p.x),
                Ellipse(p,391,-180,66,54)); // Western bridge causeway and retained embankment.
            float easternShore = Mathf.Max(Ellipse(p, 1002, -48, 413, 846),
                Ellipse(p, 1092, -616, 300, 343));
            float rockIslets = Mathf.Max(Ellipse(p,-1110,-1120,150,107), Ellipse(p,1309,860,134,115));
            float irregular = (Mathf.PerlinNoise((p.x+1500)*.011f, (p.y+1500)*.011f)-.5f)*43
                + (Mathf.PerlinNoise((p.x+1500)*.026f+9,(p.y+1500)*.026f)-.5f)*13;
            return Mathf.Max(Mathf.Max(mainland,easternShore),rockIslets) + irregular;
        }

        static float Ellipse(Vector2 p, float x, float z, float w, float h)
        {
            return (1 - new Vector2((p.x-x)/w,(p.y-z)/h).magnitude) * Mathf.Min(w,h);
        }

        public static float DistanceToRoad(Vector2 point, Road road, out float progress)
        {
            var from = Flat(Nodes[road.a]);
            var delta = Flat(Nodes[road.b])-from;
            progress = Mathf.Clamp01(Vector2.Dot(point-from, delta)/delta.sqrMagnitude);
            return Vector2.Distance(point,from+delta*progress);
        }

        public static float GroundHeight(Vector2 p)
        {
            float coast = CoastDistance(p);
            float rim = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y));
            if (rim <= 201f) return -.12f;
            float height = WaterLevel + Mathf.Clamp(coast,-46,34)*.23f;
            float inland = Mathf.SmoothStep(0,1,Mathf.InverseLerp(15,130,coast));
            float hills = Hill(p,-1110,790,265,150) + Hill(p,-810,1110,260,210)
                + Hill(p,-990,-150,225,90) + Hill(p,1240,600,180,53);
            height = Mathf.Lerp(height, 2.5f + hills +
                (Mathf.PerlinNoise((p.x+1700)*.006f,(p.y+1700)*.006f)-.5f)*10, inland);
            if (coast > -9)
            {
                float best = float.PositiveInfinity, grade = 0;
                foreach (var road in Roads)
                {
                    if (road.bridge) continue;
                    float distance = DistanceToRoad(p, road, out float t) - road.width*.5f;
                    if (distance >= best) continue;
                    best = distance;
                    grade = Mathf.Lerp(Nodes[road.a].y, Nodes[road.b].y, t) - .24f;
                }
                float shoulder = 1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,39,best));
                height = Mathf.Lerp(height,grade,shoulder);
            }
            return Mathf.Lerp(-.12f,height,Mathf.SmoothStep(0,1,Mathf.InverseLerp(201,228,rim)));
        }

        static float Hill(Vector2 p, float x, float z, float radius, float height)
        {
            float d = (p - new Vector2(x,z)).sqrMagnitude / (radius*radius);
            return Mathf.Exp(-d*1.5f)*height;
        }

        public static float BridgeHeight(float x)
        {
            for (int i = 1; i <= 3; i++)
            {
                Road r = Roads[i+1];
                var a = Nodes[r.a]; var b = Nodes[r.b];
                if (x <= b.x) return Mathf.Lerp(a.y,b.y,Mathf.InverseLerp(a.x,b.x,x));
            }
            return Nodes[3].y;
        }

        public static List<string> Validate()
        {
            var errors = new List<string>();
            var visited = new HashSet<int> { 0, 8, 19, 20 }; // Ports connected by the preserved Downtown grid.
            for (int pass = 0; pass < Nodes.Length; pass++)
                foreach (var road in Roads)
                {
                    if (visited.Contains(road.a)) visited.Add(road.b);
                    if (visited.Contains(road.b)) visited.Add(road.a);
                }
            if (visited.Count != Nodes.Length) errors.Add("Metropolitan transport graph has disconnected nodes.");
            foreach (var road in Roads)
            {
                var a = Nodes[road.a]; var b = Nodes[road.b];
                float length = Vector2.Distance(Flat(a),Flat(b));
                if (length < road.width || Mathf.Abs(a.y-b.y)/length > .12f)
                    errors.Add($"Invalid alignment or grade on road {road.a}–{road.b}.");
                if (!road.bridge)
                    for (int n=0; n<=12; n++)
                        if (CoastDistance(Vector2.Lerp(Flat(a),Flat(b),n/12f)) < -10)
                        { errors.Add($"Unbridged road {road.a}–{road.b} enters water."); break; }
            }
            if (CoastDistance(new Vector2((BridgeWest + BridgeEast)/2, BridgeZ)) >= -20)
                errors.Add("Stormgate Bridge does not span open water.");
            foreach (var district in Districts)
                if (CoastDistance(district.hub) < 20) errors.Add(district.name + " has no dry district center.");
            return errors;
        }
    }
}
