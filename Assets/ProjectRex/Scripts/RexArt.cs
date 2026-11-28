using UnityEngine;

namespace ProjectRex
{
    internal static class RexArt
    {
        internal static readonly Color32 Stone = new Color32(153, 139, 108, 0);
        internal static readonly Color32 Concrete = new Color32(179, 169, 145, 0);
        internal static readonly Color32 Iron = new Color32(69, 70, 62, 35);
        internal static readonly Color32 Ash = new Color32(107, 102, 91, 0);
        static readonly Color32 Glass = new Color32(47, 66, 68, 95);
        static readonly Color32 LitGlass = new Color32(181, 144, 89, 45);
        static readonly Color32 Terracotta = new Color32(171, 103, 75, 0);
        static readonly Color32 Jade = new Color32(84, 126, 105, 0);
        static readonly Color32 Ivory = new Color32(215, 190, 144, 0);
        static readonly Color32 Indigo = new Color32(69, 101, 129, 0);
        static readonly Color32 Yellow = new Color32(203, 153, 56, 0);

        public static bool UseDetail(RexLayout map, RexLayout.Plot plot) =>
            (plot.Position - map.slice.Position).sqrMagnitude < 17000 || plot.roofAccess;

        public static void Building(RexLayout.Plot plot, float ground, bool detail, RexMesh walls, RexMesh signs)
        {
            bool bazaar = plot.style == "bazaar";
            float width = plot.width, depth = plot.depth, height = 3.3f * plot.floors + (bazaar ? .48f : 0);
            Color32 plaster = plot.style == "terracotta" ? Terracotta : plot.style == "lime" ? Jade :
                plot.style == "terrace" ? Concrete : Ivory;
            int variation = Mathf.RoundToInt(plot.x * 7 + plot.z * 13) & 255;
            Vector3 center = new Vector3(plot.x, ground, plot.z);
            Quaternion orientation = Quaternion.Euler(0, plot.yaw, 0);
            walls.origin = signs.origin = center;
            walls.rotation = signs.rotation = orientation;
            Box(walls, 0, .22f, 0, width + .12f, .44f, depth + .12f, Stone);
            Box(walls, 0, (height + .44f) * .5f, 0, width - .20f, height - .44f, depth - .20f, plaster);
            Box(walls, 0, height + .08f, 0, width + .48f, .24f, depth + .48f, Concrete);

            for (int side = 0; side < 4; side++)
            {
                walls.rotation = orientation * Quaternion.Euler(0, side * 90, 0);
                float face = (side % 2 == 0 ? depth : width) * .5f;
                float span = side % 2 == 0 ? width : depth;
                if (side == 2 && plot.roofAccess)
                {
                    const float openingLeft=2.01f, openingRight=3.46f;
                    float left=openingLeft+span*.5f, right=span*.5f-openingRight;
                    Box(walls, openingLeft-left*.5f, height+.46f, face-.07f, left,.62f,.19f,plaster);
                    Box(walls, openingRight+right*.5f, height+.46f, face-.07f, right,.62f,.19f,plaster);
                }
                else Box(walls, 0, height + .46f, face - .07f, span, .62f, .19f, plaster);
                for (int floor = 0; floor < plot.floors; floor++)
                {
                    if (side == 0 && bazaar && floor == 0) continue;
                    float sill = .84f + floor * 3.3f + (bazaar && floor > 0 ? .43f : 0);
                    int bays = Mathf.Clamp(Mathf.RoundToInt(span / 3.5f), 3, 5);
                    float pitch = span / bays;
                    for (int bay = 0; bay < bays; bay++)
                    {
                        float x = -span * .5f + pitch * (bay + .5f);
                        if (floor == 0 && side > 0 && (bay + side + variation) % 3 == 0) continue;
                        bool windowDetail = detail && (side == 0 || side == 1 && floor == 0);
                        bool balcony = windowDetail && floor > 0 && (bay + floor + variation) % 3 != 0;
                        Color32 pane = (bay + floor * 3 + variation) % 8 == 0 ? LitGlass : Glass;
                        Window(walls, x, sill, face, pane, balcony, windowDetail, (variation + floor + bay) % 4);
                    }
                    if (detail)
                        Box(walls, 0, sill -.35f, face + .04f, span, .13f, .23f, Concrete);
                }
                if (detail)
                    Box(walls, span * .5f - .23f, height * .48f, face + .108f, .09f, height * .89f, .12f, Ash);
            }
            walls.rotation = orientation;
            float front = depth * .5f;
            if (bazaar)
            {
                int shops = 3;
                for (int i = 0; i < shops; i++)
                    Shop(walls, signs, width * ((i + .5f) / shops - .5f), front, width / shops, (variation + i) % 3, detail);
            }
            else
            {
                Box(walls, 0, 1.46f, front + .025f, 1.46f, 2.43f, .16f, Iron);
                Box(walls, 0, 2.76f, front + .32f, 2.26f, .17f, .66f, Concrete);
                if (detail)
                    for (int step = 0; step < 3; step++)
                        Box(walls, 0, .067f * (step + 1), front + .64f - step * .15f, 1.93f, .134f * (step + 1), .72f - .17f * step, Stone);
            }

            Box(walls, -width * .22f, height + 1.0f, -depth * .21f, 2.5f, 2.03f, 2.8f, plaster);
            Box(walls, -width * .22f, height + 2.08f, -depth * .21f, 2.68f, .19f, 3.02f, Concrete);
            Box(walls, width * .22f, height + .37f, depth * .18f, 1.86f, .45f, 1.86f, Ash);
            walls.Cylinder(new Vector3(width * .22f, height + .6f, depth * .18f), .76f, 1.04f, Iron, detail ? 14 : 8);
            walls.Cylinder(new Vector3(width * .22f, height + 1.624f, depth * .18f), .80f, .095f, Ash, detail ? 14 : 8);
            if (detail)
            {
                var dark = new Color32(66, 89, 111, 80);
                for (int i = 0; i < 2; i++)
                {
                    float x = width * .19f + i * 1.55f;
                    walls.Face(new Vector3(x - .69f, height + .33f, -1.2f), new Vector3(x - .69f, height + .61f, -2.48f),
                        new Vector3(x + .69f, height + .61f, -2.48f), new Vector3(x + .69f, height + .33f, -1.2f), dark);
                    Box(walls, x, height + .21f, -2.38f, .075f, .40f, .085f, Iron);
                }
            }
        }

        static void Window(RexMesh mesh, float x, float y, float z, Color32 glass, bool balcony, bool detail, int variant)
        {
            if (!detail)
            {
                const float offset=-.086f;
                mesh.Face(new Vector3(x-.77f,y,z+offset),new Vector3(x+.77f,y,z+offset),
                    new Vector3(x+.77f,y+1.51f,z+offset),new Vector3(x-.77f,y+1.51f,z+offset),glass);
                return;
            }
            Box(mesh, x, y + .76f, z + .025f, 1.71f, 1.73f, .18f, Iron);
            Box(mesh, x, y + .76f, z + .124f, 1.44f, 1.49f, .032f, glass);
            Box(mesh, x, y + .76f, z + .16f, .052f, 1.57f, .063f, Iron);
            Box(mesh, x, y + 1.02f, z + .16f, 1.49f, .055f, .060f, Iron);
            Box(mesh, x, y - .095f, z + .13f, 1.89f, .14f, .35f, Concrete);
            if (balcony)
            {
                Box(mesh, x, y - .46f, z + .39f, 2.84f, .20f, .84f, Concrete);
                Box(mesh, x, y + .38f, z + .81f, 2.82f, .065f, .073f, Iron);
                for (int i = 0; i < 5; i++)
                    Box(mesh, x + (i - 2) * .66f, y - .022f, z + .81f, .043f, .82f, .052f, Iron);
                Box(mesh, x + 1.39f, y + .34f, z + .44f, .058f, .065f, .77f, Iron);
                Box(mesh, x - 1.39f, y + .34f, z + .44f, .058f, .065f, .77f, Iron);
                if (variant == 0)
                {
                    Box(mesh, x - .58f, y + .13f, z + .84f, .44f, .40f, .018f, Terracotta);
                    Box(mesh, x + .12f, y + .13f, z + .84f, .53f, .34f, .019f, Indigo);
                }
            }
            else if (variant == 1)
            {
                Box(mesh, x + .52f, y + .05f, z + .29f, .52f, .38f, .42f, Concrete);
                for (int i = 0; i < 4; i++)
                    Box(mesh, x + .52f, y - .07f + i * .071f, z + .508f, .38f, .014f, .021f, Ash);
            }
        }

        static void Shop(RexMesh mesh, RexMesh signs, float x, float z, float span, int kind, bool detail)
        {
            Color32 paint = kind == 0 ? Jade : kind == 1 ? Terracotta : kind == 2 ? Indigo : Yellow;
            Box(mesh, x, 1.39f, z + .031f, span - .23f, 2.28f, .21f, paint);
            Box(mesh, x - span * .17f, 1.47f, z + .145f, span * .45f, 1.68f, .055f, kind % 2 == 0 ? LitGlass : Glass);
            Box(mesh, x + span * .28f, 1.24f, z + .146f, span * .27f, 2.08f, .075f, Iron);
            Box(mesh, x, 2.88f, z + .063f, span - .25f, .58f, .20f, paint);
            if (!detail) return;
            Billboard(signs, x, 2.69f, z + .172f, span - .29f, .42f, kind);
            Box(mesh, x, 2.57f, z + .15f, span - .13f, .10f, .31f, Iron);
            Box(mesh, x, 2.31f, z + .88f, span - .13f, .14f, .094f, paint);
            for (int stripe = 0; stripe < 8; stripe++)
            {
                float x0 = x - span * .47f + stripe * span * .118f;
                float x1 = x0 + span * .118f;
                mesh.Face(new Vector3(x0, 2.32f, z + .89f), new Vector3(x1, 2.32f, z + .89f),
                    new Vector3(x1, 2.57f, z + .12f), new Vector3(x0, 2.57f, z + .12f),
                    stripe % 2 == 0 ? paint : Ivory);
            }
        }

        public static void Billboard(RexMesh signs, float x, float y, float z, float width, float height, int kind)
        {
            var atlas = new Rect(.01f, (3 - kind) * .25f + .009f, .98f, .232f);
            signs.Face(new Vector3(x - width * .5f, y, z), new Vector3(x + width * .5f, y, z),
                new Vector3(x + width * .5f, y + height, z), new Vector3(x - width * .5f, y + height, z),
                Color.white, atlas);
        }

        public static void Market(RexMesh mesh, Vector3 position, int variant)
        {
            mesh.origin = position;
            mesh.rotation = Quaternion.Euler(0, variant % 2 == 0 ? 0 : 180, 0);
            Color32 canopy = variant % 3 == 0 ? Terracotta : variant % 3 == 1 ? Jade : Indigo;
            Box(mesh, 0, .62f, 0, 2.74f, .19f, 1.32f, Stone);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Box(mesh, x * 1.3f, 1.12f, z * .60f, .072f, 2.24f, .072f, Iron);
            for (int i=0;i<7;i++)
            {
                float a=-1.46f+i*.417f, b=a+.417f;
                Color32 fabric=(i+variant)%3==1?Ivory:canopy;
                mesh.Face(new Vector3(a,2.22f,.76f),new Vector3(b,2.22f,.76f),
                    new Vector3(b,2.61f,.01f),new Vector3(a,2.61f,.01f),fabric);
                mesh.Face(new Vector3(a,2.61f,.01f),new Vector3(b,2.61f,.01f),
                    new Vector3(b,2.25f,-.77f),new Vector3(a,2.25f,-.77f),fabric);
            }
            Box(mesh, 0, 2.16f, .773f, 2.93f, .16f, .09f, canopy);
            Box(mesh, -1.01f, .14f, -.30f, .55f, .27f, .52f, Ash);
            Box(mesh, -1.01f, .38f, -.30f, .49f, .24f, .49f, Stone);
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * .49f;
                Box(mesh, x, .78f, .21f, .45f, .16f, .48f, Ash);
                for (int j = 0; j < 3; j++)
                    mesh.Cylinder(new Vector3(x + (j - 1) * .116f, .87f, .19f), .077f, .119f,
                        (variant + i) % 2 == 0 ? Yellow : Terracotta, 7);
            }
        }

        public static void Bazaar(RexLayout map, Rect tile, RexMesh paving, RexMesh props, RexMesh signs,
            System.Action<Vector3,Vector3> counterCollision = null, bool skipWestMarket = false)
        {
            for (int site=0;site<map.markets.Length;site++)
            {
                var court=map.markets[site];
                if (skipWestMarket && court.x<960) continue;
                if (!tile.Contains(court.Position)) continue;
                Vector3 at=RexLayout.At(court.Position,map.Height(court.Position)+.039f);
                paving.origin=at;
                float w=court.width*.5f,d=court.depth*.5f;
                paving.Face(new Vector3(-w,0,-d),new Vector3(-w,0,d),new Vector3(w,0,d),new Vector3(w,0,-d),Stone);
                for (int row=-1;row<=1;row+=2)
                    for (int stand=0;stand<8;stand++)
                    {
                        Vector3 center=at+new Vector3((stand-3.5f)*5.7f,.012f,row*7.4f);
                        Market(props,center,site*12+stand*2+(row+1)/2);
                        counterCollision?.Invoke(center+Vector3.up*.42f,new Vector3(2.68f,.85f,1.23f));
                    }

                props.origin=signs.origin=at+new Vector3(0,0,-d+.7f);
                props.rotation=signs.rotation=Quaternion.Euler(0,180,0);
                for (int side=-1;side<=1;side+=2)
                    Box(props,side*2.9f,1.61f,0,.16f,3.22f,.22f,Iron);
                Box(props,0,2.92f,0,6.05f,.65f,.22f,Jade);
                Billboard(signs,0,2.65f,.121f,5.9f,.54f,0);
                for (int side=-1;side<=1;side+=2)
                {
                    props.origin=at+new Vector3(side*(w-4),0,0);
                    props.rotation=Quaternion.Euler(0,side*90,0);
                    Box(props,0,.49f,0,2.44f,.16f,.48f,Stone);
                    for (int x=-1;x<=1;x+=2) Box(props,x*.97f,.23f,0,.18f,.45f,.45f,Iron);
                }
            }
            for (int i=0;i<map.palms.Length;i++)
            {
                var palm=map.palms[i];
                if (skipWestMarket && palm.x<960) continue;
                if (tile.Contains(palm.Position)) Palm(props,RexLayout.At(palm.Position,map.Height(palm.Position)+.04f),i);
            }
            foreach (var stop in map.busStops)
            {
                if (skipWestMarket && RexShowcase.CoversAvenue(stop.Position)) continue;
                if (!tile.Contains(stop.Position)) continue;
                props.origin=signs.origin=RexLayout.At(stop.Position,map.Height(stop.Position)+.20f);
                props.rotation=signs.rotation=Quaternion.Euler(0,stop.yaw,0);
                for (int side=-1;side<=1;side+=2)
                    Box(props,side*1.9f,1.20f,-.36f,.088f,2.40f,.098f,Iron);
                Box(props,0,2.42f,-.20f,4.18f,.13f,1.12f,Indigo);
                Box(props,0,2.18f,.345f,4.0f,.34f,.072f,Iron);
                Box(props,0,.53f,-.33f,3.7f,.13f,.38f,Stone);
                Billboard(signs,0,2.04f,.388f,3.91f,.27f,3);
            }
        }

        public static void Palm(RexMesh mesh, Vector3 position, int variant)
        {
            mesh.origin = position;
            mesh.rotation = Quaternion.Euler(0, variant * 27, 0);
            float height = 5.8f + variant % 4 * .55f;
            mesh.Cylinder(Vector3.zero, .19f, height, Stone, 9);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 center = Vector3.up * height, tip = center + direction * 2.9f - Vector3.up * .66f;
                Vector3 side = Vector3.Cross(direction, Vector3.up);
                Vector3 arc = center + direction * 1.45f + Vector3.up * .63f;
                for (int leaf = 0; leaf < 4; leaf++)
                {
                    Vector3 p = Vector3.Lerp(center, arc, (leaf + 1) / 4f);
                    Vector3 t = Vector3.Lerp(p, tip, .42f);
                    Vector3 l = side * (.34f - leaf * .04f);
                    mesh.Face(p, p + l, t + l * .31f, t, Jade);
                    mesh.Face(p - l, p, t, t - l * .31f, Jade);
                }
            }
        }

        public static void Rickshaw(RexMesh mesh, Color32 body)
        {
            Box(mesh, 0, .46f, -.16f, 1.39f, .34f, 2.25f, body);
            Box(mesh, 0, .84f, .63f, 1.13f, .42f, .64f, body);
            Box(mesh, 0, 1.24f, .76f, 1.035f, .55f, .083f, Glass);
            Box(mesh, 0, 1.65f, -.12f, 1.39f, .20f, 1.90f, Iron);
            Box(mesh, 0, 1.20f, -1.0f, 1.26f, .74f, .12f, Iron);
            Box(mesh, 0, .80f, -.53f, 1.05f, .23f, .49f, Stone);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(mesh, side * .59f, 1.24f, .751f, .09f, .71f, .105f, Iron);
                Box(mesh, side * .67f, .74f, -.69f, .098f, .47f, .59f, body);
            }
            Box(mesh, 0, .81f, .965f, .28f, .16f, .057f, LitGlass);
            Wheel(mesh, new Vector3(0, .23f, .83f));
            Wheel(mesh, new Vector3(-.63f, .25f, -.72f));
            Wheel(mesh, new Vector3(.63f, .25f, -.72f));
        }

        static void Wheel(RexMesh mesh, Vector3 position)
        {
            Vector3 prevOrigin = mesh.origin;
            Quaternion prevRotation = mesh.rotation;
            mesh.origin = position - Vector3.right * .10f;
            mesh.rotation = Quaternion.Euler(0, 0, -90);
            mesh.Cylinder(Vector3.zero, .235f, .2f, Iron);
            mesh.origin = prevOrigin;
            mesh.rotation = prevRotation;
        }

        internal static void Box(RexMesh mesh, float x, float y, float z, float w, float h, float d, Color32 color)
            => mesh.Box(new Vector3(x, y, z), new Vector3(w, h, d), color);

        public static void RoofStairs(RexLayout.Plot plot, float ground, RexMesh mesh, RexMesh collision)
        {
            var origin=new Vector3(plot.x,ground,plot.z);
            var rotation=Quaternion.Euler(0,plot.yaw,0);
            mesh.origin=collision.origin=origin;
            mesh.rotation=collision.rotation=rotation;
            float rear=-plot.depth*.5f;
            float roof=3.3f*plot.floors+.48f+.20f;
            int flights=plot.floors*2;
            float rise=roof/flights;
            const float left=-2.73f, right=.79f, halfWidth=.57f;
            for (int flight=0;flight<flights;flight++)
            {
                bool first=flight%2==0;
                float bottom=flight*rise, top=(flight+1)*rise;
                float start=first?left:right, end=first?right:left;
                float z=rear-(first?.86f:2.04f);
                for (int step=0;step<12;step++)
                {
                    float x=Mathf.Lerp(start,end,(step+.5f)/12);
                    float stepTop=Mathf.Lerp(bottom,top,(step+1)/12f);
                    Box(mesh,x,stepTop-.092f,z,.315f,.184f,halfWidth*2,Concrete);
                }
                float yLeft=first?bottom:top, yRight=first?top:bottom;
                collision.Face(new Vector3(left,yLeft,z-halfWidth),new Vector3(left,yLeft,z+halfWidth),
                    new Vector3(right,yRight,z+halfWidth),new Vector3(right,yRight,z-halfWidth),Concrete);
                mesh.Bar(new Vector3(start,bottom+.88f,z-halfWidth),new Vector3(end,top+.88f,z-halfWidth),.07f,Iron);
                mesh.Bar(new Vector3(start,bottom+.88f,z+halfWidth),new Vector3(end,top+.88f,z+halfWidth),.07f,Iron);
                for (int post=0;post<4;post++)
                {
                    float t=post/3f;
                    float x=Mathf.Lerp(start,end,t), y=Mathf.Lerp(bottom,top,t);
                    Box(mesh,x,y+.44f,z-halfWidth,.064f,.9f,.064f,Iron);
                    Box(mesh,x,y+.44f,z+halfWidth,.064f,.9f,.064f,Iron);
                }
                float landLeft=first?end:end-1.26f, landRight=first?end+1.26f:end;
                float front=rear-.29f, outside=rear-2.61f;
                if (flight==flights-1) front=rear+.31f;
                Box(mesh,(landLeft+landRight)*.5f,top-.10f,(front+outside)*.5f,
                    1.26f,.20f,front-outside,Concrete);
                collision.Face(new Vector3(landLeft,top,outside),new Vector3(landLeft,top,front),
                    new Vector3(landRight,top,front),new Vector3(landRight,top,outside),Concrete);
                float outerRail=first?landRight:landLeft;
                Box(mesh,outerRail,top+.46f,(front+outside)*.5f,.074f,.91f,front-outside,Iron);
            }
            // The approach and roof bridge sit at the free ends of the two-flight stair.
            Box(mesh,left-.55f,-.06f,rear-.86f,1.1f,.12f,1.13f,Concrete);
            Box(mesh,left-.11f,roof-.08f,rear-1.33f,1.18f,.16f,2.92f,Concrete);
            collision.Face(new Vector3(left-.70f,roof,rear-2.79f),new Vector3(left-.70f,roof,rear+.13f),
                new Vector3(left+.48f,roof,rear+.13f),new Vector3(left+.48f,roof,rear-2.79f),Concrete);
        }
    }
}
