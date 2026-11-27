using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectRex
{
    internal sealed class RexMapView : MonoBehaviour
    {
        static readonly Color Road = new Color(.8f,.72f,.57f,.88f);
        static readonly Color Rail = new Color(.41f,.66f,.7f,.73f);
        static readonly Color Marker = new Color(1f,.74f,.31f);
        RexWorld world;
        HelixCity.MobileInputController playerInput;
        Texture2D overview;
        Vector2? waypoint;
        Vector2 lastRouteOrigin, center;
        List<Vector2> route = new List<Vector2>();
        bool open, dragging, selecting;
        Vector2 pressPosition;
        float zoom = 1;
        string districtName;

        public void Initialize(RexWorld available)
        {
            world=available;
            playerInput=world.Player.GetComponent<HelixCity.MobileInputController>();
            overview=BuildOverview();
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) Toggle();
            Vector2 here=RexLayout.Flat(world.Player.position);
            districtName=world.Layout.DistrictAt(here).name;
            if (waypoint.HasValue && (here-lastRouteOrigin).sqrMagnitude>1225)
            {
                route=world.Layout.FindRoute(here,waypoint.Value);
                lastRouteOrigin=here;
            }
        }

        void Toggle()
        {
            open=!open;
            playerInput.Blocked=open;
            dragging=selecting=false;
            if (open) center=zoom>1 ? RexLayout.Flat(world.Player.position) : Vector2.zero;
        }

        void OnGUI()
        {
            if (!overview) return;
            if (!open)
            {
                var mini=new Rect(Screen.width-181,15,165,165);
                GUI.Box(new Rect(mini.x-5, mini.y-5, mini.width+10, mini.height+35), GUIContent.none);
                GUI.BeginGroup(mini);
                DrawMap(new Rect(0,0,mini.width,mini.height),RexLayout.Flat(world.Player.position),13,false);
                GUI.EndGroup();
                if (GUI.Button(new Rect(mini.x,mini.yMax+3,mini.width,24),districtName+"  ·  Map (M)")) Toggle();
                return;
            }

            float size=Mathf.Min(Screen.width-36, Screen.height-103);
            if (size<60) return;
            var bounds=new Rect((Screen.width-size)*.5f,(Screen.height-size)*.5f-14,size,size);
            GUI.Box(new Rect(bounds.x-10,bounds.y-32,size+20,size+79),GUIContent.none);
            GUI.Label(new Rect(bounds.x,bounds.y-27,size,21),"Rudrapur  /  City map");
            HandleInput(bounds);
            GUI.BeginGroup(bounds);
            DrawMap(new Rect(0,0,size,size),center,zoom,true);
            GUI.EndGroup();
            float y=bounds.yMax+8;
            if (GUI.Button(new Rect(bounds.x,y,32,29),"−")) ChangeZoom(1/1.35f);
            if (GUI.Button(new Rect(bounds.x+39,y,32,29),"+")) ChangeZoom(1.35f);
            if (GUI.Button(new Rect(bounds.x+77,y,83,29),"Center")) center=RexLayout.Flat(world.Player.position);
            if (GUI.Button(new Rect(bounds.x+167,y,107,29),"Clear route"))
            {
                waypoint=null;
                route.Clear();
            }
            if (GUI.Button(new Rect(bounds.xMax-70,y,70,29),"Close")) Toggle();
        }

        void HandleInput(Rect bounds)
        {
            var input=Event.current;
            bool within=bounds.Contains(input.mousePosition);
            if (input.type==EventType.ScrollWheel && within)
            {
                Vector2 anchor=ToWorld(input.mousePosition,bounds);
                ChangeZoom(Mathf.Pow(1.14f,-input.delta.y));
                center+=anchor-ToWorld(input.mousePosition,bounds);
                ClampCenter();
                input.Use();
            }
            else if (input.type==EventType.MouseDown && (input.button==0 || input.button==1) && within)
            {
                selecting=input.button==0;
                dragging=input.button==1;
                pressPosition=input.mousePosition;
                input.Use();
            }
            else if (input.type==EventType.MouseDrag && (selecting || dragging))
            {
                if (dragging || (input.mousePosition-pressPosition).sqrMagnitude>=25)
                {
                    dragging=true;
                    selecting=false;
                    center+=new Vector2(-input.delta.x,input.delta.y)/PixelsPerMetre(bounds,zoom);
                    ClampCenter();
                }
                input.Use();
            }
            else if (input.type==EventType.MouseUp && (selecting || dragging))
            {
                Vector2 selected=ToWorld(input.mousePosition,bounds);
                if (selecting && within && Mathf.Abs(selected.x)<=world.Layout.halfSize && Mathf.Abs(selected.y)<=world.Layout.halfSize &&
                    world.Layout.Height(selected)>world.Layout.seaLevel)
                {
                    waypoint=selected;
                    lastRouteOrigin=RexLayout.Flat(world.Player.position);
                    route=world.Layout.FindRoute(lastRouteOrigin,selected);
                }
                dragging=selecting=false;
                input.Use();
            }
        }

        void ChangeZoom(float factor)
        {
            zoom=Mathf.Clamp(zoom*factor,1,18);
            ClampCenter();
        }

        void ClampCenter()
        {
            float limit=world.Layout.halfSize*(1-1/zoom);
            center=new Vector2(Mathf.Clamp(center.x,-limit,limit),Mathf.Clamp(center.y,-limit,limit));
        }

        float PixelsPerMetre(Rect area, float scale) => area.width*scale/(world.Layout.halfSize*2);
        Vector2 ToWorld(Vector2 pos, Rect area)
        {
            Vector2 relative=(pos-area.center)/PixelsPerMetre(area,zoom);
            return center+new Vector2(relative.x,-relative.y);
        }
        static Vector2 ToScreen(Vector2 pos, Rect area, Vector2 focus, float scale)
        {
            Vector2 relative=(pos-focus)*scale;
            return area.center+new Vector2(relative.x,-relative.y);
        }

        void DrawMap(Rect area, Vector2 focus, float magnification, bool labels)
        {
            float scale=PixelsPerMetre(area,magnification);
            float radius=world.Layout.halfSize*scale;
            Vector2 mapCenter=ToScreen(Vector2.zero,area,focus,scale);
            GUI.DrawTexture(new Rect(mapCenter.x-radius,mapCenter.y-radius,radius*2,radius*2),overview);
            foreach (var link in world.Layout.rail)
                Line(ToScreen(world.Layout.NodePosition(link.a),area,focus,scale),
                    ToScreen(world.Layout.NodePosition(link.b),area,focus,scale),Rail,1,area);
            foreach (var link in world.Layout.links)
                Line(ToScreen(world.Layout.NodePosition(link.a),area,focus,scale),
                    ToScreen(world.Layout.NodePosition(link.b),area,focus,scale),Road,link.lanes>=4?1.6f:.9f,area);
            if (labels)
            {
                foreach (var district in world.Layout.districts)
                {
                    Vector2 p=ToScreen(district.Position,area,focus,scale);
                    if (!area.Contains(p)) continue;
                    GUI.Label(new Rect(p.x+4,p.y-12,125,24),magnification>1.4f?district.name:district.id);
                }
                foreach (var site in world.Layout.landmarks)
                {
                    Vector2 p=ToScreen(site.Position,area,focus,scale);
                    if (!area.Contains(p)) continue;
                    Square(p,4,new Color(.63f,.81f,.77f));
                    if (magnification>=4) GUI.Label(new Rect(p.x+6,p.y-8,130,20),site.name);
                }
                if (magnification<=1.4f)
                    GUI.Label(new Rect(8,area.height-48,area.width-16,44),
                        "Districts D01–D16  ·  Transit in blue\nTap to route  ·  Scroll to zoom  ·  Drag to pan");
            }
            for (int i=1;i<route.Count;i++)
                Line(ToScreen(route[i-1],area,focus,scale),ToScreen(route[i],area,focus,scale),Marker,2.5f,area);
            if (waypoint.HasValue)
            {
                Vector2 target=ToScreen(waypoint.Value,area,focus,scale);
                if (area.Contains(target)) Square(target,8,Marker);
            }
            Vector2 player=ToScreen(RexLayout.Flat(world.Player.position),area,focus,scale);
            if (area.Contains(player)) Square(player,8,new Color(.85f,1f,.96f));
        }

        static void Square(Vector2 position, float length, Color tint)
        {
            Color old=GUI.color;
            GUI.color=tint;
            GUI.DrawTexture(new Rect(position.x-length*.5f,position.y-length*.5f,length,length),Texture2D.whiteTexture);
            GUI.color=old;
        }

        static void Line(Vector2 a, Vector2 b, Color color, float width, Rect area)
        {
            if (Mathf.Max(a.x,b.x)<area.xMin || Mathf.Min(a.x,b.x)>area.xMax ||
                Mathf.Max(a.y,b.y)<area.yMin || Mathf.Min(a.y,b.y)>area.yMax) return;
            Vector2 delta=b-a;
            if (delta.sqrMagnitude<.01f) return;
            Matrix4x4 original=GUI.matrix;
            Color old=GUI.color;
            GUI.color=color;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);
            GUI.DrawTexture(new Rect(a.x,a.y-width*.5f,delta.magnitude,width),Texture2D.whiteTexture);
            GUI.matrix=original;
            GUI.color=old;
        }

        Texture2D BuildOverview()
        {
            const int resolution=192;
            var tex=new Texture2D(resolution,resolution,TextureFormat.RGBA32,false) { name="Rudrapur contour map" };
            var pixels=new Color32[resolution*resolution];
            float extent=world.Layout.halfSize;
            for (int y=0;y<resolution;y++)
                for (int x=0;x<resolution;x++)
                {
                    var point=new Vector2(Mathf.Lerp(-extent,extent,(x+.5f)/resolution),
                                          Mathf.Lerp(-extent,extent,(y+.5f)/resolution));
                    float height=world.Layout.Height(point);
                    Color land=Color.Lerp(new Color(.24f,.32f,.28f),new Color(.47f,.47f,.34f),Mathf.Clamp01(height/205));
                    if (height<0) land=Color.Lerp(new Color(.075f,.16f,.205f),new Color(.17f,.29f,.31f),1+height/28);
                    else if (world.Layout.InSlice(point)) land=new Color(.47f,.35f,.27f);
                    else if (Mathf.Repeat(height,25)<4) land*=.84f;
                    land.a=1;
                    pixels[y*resolution+x]=land;
                }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return tex;
        }

        void OnDestroy()
        {
            if (overview) Destroy(overview);
        }
    }
}
