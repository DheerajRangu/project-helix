using UnityEngine;

namespace ProjectRex
{
    internal static class RexTransport
    {
        static readonly Color32 Asphalt = new Color32(86, 82, 73, 0);
        static readonly Color32 Stripe = new Color32(213, 204, 176, 0);
        static readonly Color32 Centre = new Color32(206, 154, 68, 0);

        public static void Bake(RexLayout map, Rect tile, bool near, RexMesh roads, RexMesh walks, RexMesh marks, RexMesh props,
            bool showcase = false)
        {
            Rect work = Rect.MinMaxRect(tile.xMin - 14, tile.yMin - 14, tile.xMax + 14, tile.yMax + 14);
            foreach (var link in map.links)
            {
                Vector2 a = map.NodePosition(link.a), b = map.NodePosition(link.b);
                if (Mathf.Max(a.x, b.x) < work.xMin || Mathf.Min(a.x, b.x) > work.xMax ||
                    Mathf.Max(a.y, b.y) < work.yMin || Mathf.Min(a.y, b.y) > work.yMax) continue;
                Vector2 along = (b - a).normalized;
                Vector2 left = new Vector2(-along.y, along.x);
                float length = Vector2.Distance(a,b), half = link.Width * .5f;
                int divisions = Mathf.Max(1, Mathf.CeilToInt(length / 12));
                bool Bazaar = link.a.StartsWith("B", System.StringComparison.Ordinal) &&
                    link.b.StartsWith("B", System.StringComparison.Ordinal);
                bool bridge = link.kind == "bridge";
                for (int i = 0; i < divisions; i++)
                {
                    float t0 = (float)i / divisions, t1 = (float)(i + 1) / divisions;
                    Vector2 p0 = Vector2.Lerp(a,b,t0), p1 = Vector2.Lerp(a,b,t1);
                    if (!tile.Contains((p0 + p1) * .5f)) continue;
                    float h0 = map.RoadHeight(link,a,b,t0), h1 = map.RoadHeight(link,a,b,t1);
                    Strip(roads, p0, p1, left, -half, half, h0, h1, Asphalt);
                    if (bridge && near && i % 3 == 1)
                    {
                        Vector2 mid = (p0+p1)*.5f;
                        float top = (h0+h1)*.5f, bottom=map.Height(mid);
                        if (top-bottom>2)
                            props.Box(RexLayout.At(mid,(top+bottom)*.5f),new Vector3(2.9f,top-bottom,3.3f),RexArt.Stone);
                    }
                    if (bridge)
                    {
                        for (int side = -1; side <= 1; side += 2)
                            props.Bar(RexLayout.At(p0 + left * side * (half-.16f), h0+.64f),
                                RexLayout.At(p1 + left * side * (half-.16f), h1+.64f),.18f,RexArt.Iron);
                    }
                    if (!Bazaar || i < 1 || i == divisions - 1) continue;
                    float shoulder = link.kind == "alley" ? 1.12f : 1.75f;
                    if (near)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float edge = side * half, outer = edge + side * shoulder;
                            Strip(walks,p0,p1,left,Mathf.Min(edge,outer),Mathf.Max(edge,outer),
                                h0+.115f,h1+.115f,RexArt.Concrete);
                            Vector3 high0 = RexLayout.At(p0 + left * edge, h0 + .115f);
                            Vector3 high1 = RexLayout.At(p1 + left * edge, h1 + .115f);
                            Vector3 low0 = high0 - Vector3.up * .115f, low1 = high1 - Vector3.up * .115f;
                            if (side < 0) walks.Face(low1,high1,high0,low0,RexArt.Stone);
                            else walks.Face(low0,high0,high1,low1,RexArt.Stone);
                        }
                    if (link.kind == "alley") continue;
                    Vector2 m0=Vector2.Lerp(p0,p1,.24f),m1=Vector2.Lerp(p0,p1,.55f);
                    Strip(marks,m0,m1,left,-.062f,.062f,Mathf.Lerp(h0,h1,.24f)+.017f,Mathf.Lerp(h0,h1,.55f)+.017f,Centre);
                    for (int lane = 1; lane < link.lanes; lane++)
                    {
                        float offset = lane*3.2f-half;
                        if (Mathf.Abs(offset)<.01f) continue;
                        Strip(marks,m0,m1,left,offset-.047f,offset+.047f,
                            Mathf.Lerp(h0,h1,.24f)+.017f,Mathf.Lerp(h0,h1,.55f)+.017f,Stripe);
                    }
                    if (near && i%3==1 && (!showcase || !RexShowcase.CoversAvenue((p0+p1)*.5f)))
                    {
                        float side = i % 2 == 0 ? -1f : 1f;
                        Vector3 basePoint = RexLayout.At((p0+p1)*.5f + left * side * (half + 1.38f),(h0+h1)*.5f+.12f);
                        props.Cylinder(basePoint,.092f,4.85f,RexArt.Iron,8);
                        Vector3 tip = basePoint + Vector3.up*4.93f - RexLayout.At(left,0)*side*.9f;
                        props.Bar(basePoint + Vector3.up*4.76f,tip,.102f,RexArt.Iron);
                        props.Box(tip,new Vector3(.22f,.108f,.52f),Stripe);
                        Vector3 drain = RexLayout.At((p0+p1)*.5f + left * side * (half-.27f),(h0+h1)*.5f+.023f);
                        Quaternion old = props.rotation;
                        props.origin = drain;
                        props.rotation = Quaternion.LookRotation(RexLayout.At(along,0));
                        RexArt.Box(props,0,.012f,0,.47f,.025f,.70f,RexArt.Iron);
                        for (int slot=0;slot<5;slot++) RexArt.Box(props,0,.026f,(slot-2)*.112f,.35f,.015f,.033f,RexArt.Ash);
                        props.origin=Vector3.zero; props.rotation=old;
                    }
                }
                if (Bazaar && near && link.lanes >= 2)
                {
                    Crossing(map, link, marks, tile, a, b, left, along, 8, half);
                    Crossing(map, link, marks, tile, a, b, left, along, length - 8, half);
                }
            }
        }

        static void Crossing(RexLayout map, RexLayout.Link link, RexMesh mesh, Rect tile,
            Vector2 a, Vector2 b, Vector2 left, Vector2 along, float distance, float half)
        {
            Vector2 center = a + along * distance;
            if (!tile.Contains(center)) return;
            float h = map.RoadHeight(link,a,b,distance / Vector2.Distance(a,b)) + .024f;
            for (float x = -half + .4f; x < half - .4f; x += .86f)
                Strip(mesh,center - along * .93f,center + along * .93f,left,x-.24f,x+.24f,h,h,Stripe);
        }

        static void Strip(RexMesh mesh, Vector2 a, Vector2 b, Vector2 left,
            float rightWidth, float leftWidth, float y0, float y1, Color32 color)
        {
            mesh.Face(RexLayout.At(a + left * leftWidth,y0),RexLayout.At(b + left * leftWidth,y1),
                RexLayout.At(b + left * rightWidth,y1),RexLayout.At(a + left * rightWidth,y0),color);
        }
    }
}
