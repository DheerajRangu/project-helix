using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectRex
{
    [Serializable]
    public sealed class RexLayout
    {
        [Serializable]
        public class Place
        {
            public float x, z;
            public Vector2 Position => new Vector2(x, z);
        }
        [Serializable] public sealed class District : Place { public string id, name; public float radius; }
        [Serializable] public sealed class Landmark : Place { public string district, name; }
        [Serializable] public sealed class Node : Place { public string id; }
        [Serializable] public sealed class Link
        {
            public string a, b, kind;
            public int lanes;
            public float Width => kind == "alley" ? 4.8f : lanes * 3.2f;
        }
        [Serializable] public sealed class Plot : Place
        {
            public string style;
            public float width, depth, yaw;
            public int floors;
            public bool roofAccess;
        }
        [Serializable] public sealed class Slice : Place { public float width; }
        [Serializable] public sealed class MarketCourt : Place { public float width, depth; }
        [Serializable] public sealed class BusStop : Place { public float yaw; }

        public int version, halfSize, tileSize;
        public float seaLevel;
        public Place spawn;
        public Slice slice;
        public Place[] river;
        public District[] districts;
        public Landmark[] landmarks;
        public Node[] nodes;
        public Link[] links, rail;
        public Plot[] plots;
        public MarketCourt[] markets;
        public Place[] palms;
        public BusStop[] busStops;

        Dictionary<string, int> nodeIds;
        List<(int to, float cost)>[] adjacency;

        public static RexLayout Read(TextAsset source)
        {
            var map = JsonUtility.FromJson<RexLayout>(source.text);
            if (map.version != 1 || map.halfSize != 4000 || map.tileSize != 500 ||
                map.districts.Length != 16 || map.nodes.Length == 0 || map.plots.Length == 0)
                throw new InvalidOperationException("Unexpected Rudrapur map data.");
            map.BuildGraph();
            return map;
        }

        void BuildGraph()
        {
            nodeIds = new Dictionary<string, int>(nodes.Length);
            adjacency = new List<(int, float)>[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                nodeIds.Add(nodes[i].id, i);
                adjacency[i] = new List<(int, float)>();
            }
            foreach (var link in links)
            {
                int a = nodeIds[link.a], b = nodeIds[link.b];
                float distance = Vector2.Distance(nodes[a].Position, nodes[b].Position);
                adjacency[a].Add((b, distance));
                adjacency[b].Add((a, distance));
            }
        }

        public Vector2 NodePosition(string id) => nodes[nodeIds[id]].Position;

        public District DistrictAt(Vector2 p)
        {
            District closest = districts[0];
            float score = float.PositiveInfinity;
            foreach (var district in districts)
            {
                float candidate = (p - district.Position).sqrMagnitude / (district.radius * district.radius);
                if (candidate >= score) continue;
                score = candidate;
                closest = district;
            }
            return closest;
        }

        public bool InSlice(Vector2 point, float extra = 0)
        {
            Vector2 local = point - slice.Position;
            return Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.y)) <= slice.width * .5f + extra;
        }

        public float RiverDistance(Vector2 point)
        {
            float distanceSquared = float.PositiveInfinity;
            for (int i = 1; i < river.Length; i++)
            {
                Vector2 start = river[i - 1].Position;
                Vector2 span = river[i].Position - start;
                float dot = Mathf.Clamp01(Vector2.Dot(point - start, span) / span.sqrMagnitude);
                distanceSquared = Mathf.Min(distanceSquared, (point - start - span * dot).sqrMagnitude);
            }
            return Mathf.Sqrt(distanceSquared);
        }

        public float Height(Vector2 point)
        {
            float x = point.x, z = point.y;
            float coastX = -2530 + Mathf.Sin((z + 920) / 630) * 185 + Mathf.Sin(z / 260) * 49;
            float coastZ = -2240 + Mathf.Sin((x + 240) / 710) * 145 + Mathf.Cos(x / 360) * 40;
            float coast = Mathf.Min(x - coastX, z - coastZ);
            float rolling = Mathf.PerlinNoise(x / 820 + 18, z / 760 + 21) * 15;
            float north = Smooth(1500, 3600, z);
            float ridges = Mathf.PerlinNoise(x / 735 + 34, z / 820 + 20) * 133 +
                Mathf.PerlinNoise(x / 260 + 9, z / 300 + 8) * 42;
            float bluff = Mathf.Exp(-((x + 1450) * (x + 1450) + (z - 3130) * (z - 3130)) / 1350000) * 96;
            float height = Mathf.Lerp(Mathf.Max(-28, coast * .065f),
                3.2f + rolling + north * (ridges + bluff), Smooth(25, 290, coast));

            float valley = RiverDistance(point);
            float channel = 55 + Mathf.Sin(z / 450) * 13;
            height = Mathf.Lerp(-4.7f, height, Smooth(channel, channel + 138, valley));
            float reservoir = Vector2.Distance(point, new Vector2(-1240, 2600));
            height = Mathf.Lerp(-3.0f, height, Smooth(157, 290, reservoir));

            Vector2 offset = point - slice.Position;
            float distance = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y));
            return Mathf.Lerp(4, height, Smooth(slice.width * .5f + 40, slice.width * .5f + 215, distance));
        }

        public float RoadHeight(Link link, Vector2 a, Vector2 b, float t)
        {
            Vector2 point = Vector2.LerpUnclamped(a, b, t);
            float ground = Height(point);
            Vector2 local = point - slice.Position;
            float distance = Mathf.Max(Mathf.Abs(local.x),Mathf.Abs(local.y));
            float clearance = .085f + .33f * Smooth(slice.width*.5f,slice.width*.5f+80,distance);
            if (link.kind != "bridge") return ground + clearance;
            float grade = Mathf.Lerp(Height(a), Height(b), t);
            float deck = Mathf.Max(8, grade);
            float ramp = Mathf.Min(Smooth(0, .19f, t), Smooth(0, .19f, 1 - t));
            return Mathf.Lerp(ground, deck, ramp) + clearance;
        }

        static float Smooth(float begin, float end, float value)
        {
            float t = Mathf.InverseLerp(begin, end, value);
            return t * t * (3f - 2f * t);
        }

        int Nearest(Vector2 p)
        {
            int index = 0;
            float best = float.PositiveInfinity;
            for (int i = 0; i < nodes.Length; i++)
            {
                float distance = (nodes[i].Position - p).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                index = i;
            }
            return index;
        }

        public List<Vector2> FindRoute(Vector2 from, Vector2 to)
        {
            int begin = Nearest(from), end = Nearest(to);
            var distance = new float[nodes.Length];
            var parent = new int[nodes.Length];
            var visited = new bool[nodes.Length];
            for (int i = 0; i < nodes.Length; i++) { distance[i] = float.PositiveInfinity; parent[i] = -1; }
            distance[begin] = 0;
            for (int pass = 0; pass < nodes.Length; pass++)
            {
                int current = -1;
                for (int i = 0; i < nodes.Length; i++)
                    if (!visited[i] && (current < 0 || distance[i] < distance[current])) current = i;
                if (current < 0 || float.IsInfinity(distance[current]) || current == end) break;
                visited[current] = true;
                foreach (var edge in adjacency[current])
                {
                    float cost = distance[current] + edge.cost;
                    if (cost >= distance[edge.to]) continue;
                    distance[edge.to] = cost;
                    parent[edge.to] = current;
                }
            }

            var result = new List<Vector2>();
            if (float.IsInfinity(distance[end])) return result;
            result.Add(to);
            for (int index = end; index >= 0; index = parent[index]) result.Add(nodes[index].Position);
            result.Add(from);
            result.Reverse();
            return result;
        }

        public static Vector3 At(Vector2 p, float y) => new Vector3(p.x, y, p.y);
        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
    }
}
