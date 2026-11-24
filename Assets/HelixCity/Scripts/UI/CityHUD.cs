using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
namespace HelixCity
{
    public sealed class CityHUD : MonoBehaviour
    {
        public PlayerExplorationController player;
        public EnvironmentController environment;
        public ChunkStreamingController streaming;
        public WorldConfiguration configuration;
        public bool mapOpen;
        public DevelopmentProfile profiler;
        List<BuildingPlot> plots;
        UrbanSubdivision urban;
        Vector2 waypoint;
        bool hasWaypoint;
        Vector2 pan;
        float zoom=1;
        float nextPopulationSample;
        int vehicles, pedestrians;
        readonly RaycastHit[] groundHits = new RaycastHit[24];
        string saveStatus="";
        [Serializable] sealed class Save { public int version=1; public int seed; public Vector3 position; public float hour; public int quality; public bool hasWaypoint; public Vector2 waypoint; }
        void Awake() { plots=CityLayout.Create(configuration.seed); urban=UrbanSubdivision.Build(configuration.seed); }
        public void ToggleMap() => mapOpen = !mapOpen;
        void Update()
        {
            if (Debug.isDebugBuild && Time.unscaledTime >= nextPopulationSample)
            {
                nextPopulationSample = Time.unscaledTime + 1;
                vehicles = pedestrians = 0;
                foreach (var agent in FindObjectsByType<RouteAgent>(FindObjectsSortMode.None))
                    if (agent.pedestrian) pedestrians++;
                    else vehicles++;
            }
            if (Keyboard.current == null) return;
            if (Keyboard.current.mKey.wasPressedThisFrame) ToggleMap();
            if (!mapOpen && Keyboard.current.eKey.wasPressedThisFrame && ObservationLift.Active)
                ObservationLift.Active.TryRide(player);
        }
        float MapExtent => mapOpen ? MetroPlan.HalfExtent * 2 : 440;
        Vector2 MapOffset => mapOpen ? pan : Vector2.zero;
        Vector2 MapPoint(Vector3 p, Rect rect)
        {
            var position = new Vector2(p.x,-p.z);
            if (!mapOpen) position -= new Vector2(player.transform.position.x,-player.transform.position.z);
            return rect.center + position*rect.width/MapExtent*(mapOpen?zoom:1) + MapOffset;
        }

        void MapRoad(Vector3 from, Vector3 to, Rect rect, Color color, float width)
        {
            Vector2 a = MapPoint(from,rect), b = MapPoint(to,rect);
            if (Mathf.Max(a.x,b.x)<0 || Mathf.Min(a.x,b.x)>rect.width ||
                Mathf.Max(a.y,b.y)<0 || Mathf.Min(a.y,b.y)>rect.height) return;
            var old = GUI.matrix;
            Vector2 direction = b-a;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg,a);
            Draw(new Rect(a.x,a.y-width/2,direction.magnitude,width), color);
            GUI.matrix=old;
        }
        void Draw(Rect rect, Color color) { var old=GUI.color; GUI.color=color; GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=old; }
        void Map(Rect rect)
        {
            GUI.BeginGroup(rect); var area=new Rect(0,0,rect.width,rect.height);
            Draw(area,new Color(.035f,.09f,.12f));
            if (mapOpen)
                foreach (var district in MetroPlan.Districts)
                {
                    var center = MapPoint(new Vector3(district.hub.x,0,district.hub.y),area);
                    var size = district.bounds * (area.width / MapExtent * zoom);
                    Draw(new Rect(center.x-size.x/2,center.y-size.y/2,size.x,size.y), new Color(.115f,.18f,.19f));
                }
            foreach (var road in urban.Streets)
                MapRoad(new Vector3(road.a.x,0,road.a.y),new Vector3(road.b.x,0,road.b.y),
                    area,new Color(.30f,.42f,.44f),mapOpen?1:2);
            foreach (var road in MetroPlan.Roads)
                MapRoad(MetroPlan.Nodes[road.a],MetroPlan.Nodes[road.b],area,
                    road.bridge ? new Color(.95f,.67f,.27f) : new Color(.42f,.56f,.59f), mapOpen?2:3);
            foreach(float r in WorldConfiguration.Roads)
            {
                var a=MapPoint(new Vector3(r,0,200),area); var b=MapPoint(new Vector3(r,0,-200),area);
                Draw(new Rect(a.x-3,a.y,6,b.y-a.y),new Color(.3f,.37f,.4f));
                a=MapPoint(new Vector3(-200,0,r),area); b=MapPoint(new Vector3(200,0,r),area);
                Draw(new Rect(a.x,a.y-3,b.x-a.x,6),new Color(.3f,.37f,.4f));
            }
            foreach(var plot in plots)
            {
                var p=MapPoint(plot.center,area); float s=area.width/MapExtent*(mapOpen?zoom:1);
                Draw(new Rect(p.x-plot.size.x*s/2,p.y-plot.size.z*s/2,plot.size.x*s,plot.size.z*s),plot.landmark?new Color(.9f,.38f,.18f):new Color(.48f,.6f,.64f));
            }
            if (mapOpen)
                foreach (var district in MetroPlan.Districts)
                {
                    var center = MapPoint(new Vector3(district.hub.x,0,district.hub.y),area);
                    GUI.Label(new Rect(center.x-56,center.y-10,135,23),district.name);
                }
            var point=MapPoint(player.transform.position,area);
            var matrix=GUI.matrix; GUIUtility.RotateAroundPivot(player.transform.eulerAngles.y,point);
            GUI.Label(new Rect(point.x-8,point.y-10,30,24),"▲"); GUI.matrix=matrix;
            if(hasWaypoint) { var p=MapPoint(new Vector3(waypoint.x,0,waypoint.y),area); GUI.Label(new Rect(p.x-8,p.y-10,30,24),"◆"); }
            if(mapOpen)
            {
                var e=Event.current;
                if(area.Contains(e.mousePosition))
                {
                    if(e.type==EventType.ScrollWheel) { zoom=Mathf.Clamp(zoom-e.delta.y*.05f,.6f,4); e.Use(); }
                    if(e.type==EventType.MouseDrag && e.button==1) { pan+=e.delta; e.Use(); }
                    if(e.type==EventType.MouseDown && e.button==0) {
                        var p=(e.mousePosition-area.center-pan)*MapExtent/(area.width*zoom);
                        waypoint=new Vector2(Mathf.Clamp(p.x,-MetroPlan.HalfExtent,MetroPlan.HalfExtent),Mathf.Clamp(-p.y,-MetroPlan.HalfExtent,MetroPlan.HalfExtent)); hasWaypoint=true; e.Use();
                    }
                }
            }
            GUI.EndGroup();
        }
        public void SaveWorld()
        {
            try { var data=new Save { seed=configuration.seed,position=player.transform.position,hour=environment.hour,quality=environment.quality,hasWaypoint=hasWaypoint,waypoint=waypoint }; File.WriteAllText(Path.Combine(Application.persistentDataPath,"helix-save.json"),JsonUtility.ToJson(data,true)); saveStatus="Saved"; }
            catch(Exception e) { saveStatus="Save failed: "+e.Message; }
        }
        public void LoadWorld()
        {
            try {
                string path=Path.Combine(Application.persistentDataPath,"helix-save.json");
                if(!File.Exists(path)) { saveStatus="No save yet"; return; }
                var data=JsonUtility.FromJson<Save>(File.ReadAllText(path));
                if(data.version!=1 || data.seed!=configuration.seed) { saveStatus="Save version/seed differs; regenerate matching city first"; return; }
                // Start on retained ground while sectors load, avoiding a fall through an unloaded rooftop.
                var p=data.position;
                p.y=3;
                foreach (var plot in plots)
                {
                    if (!plot.landmark || !plot.Bounds.Contains(p)) continue;
                    p = new Vector3(plot.center.x, 3, plot.center.z - plot.size.z/2 - 4.15f);
                    break;
                }
                if (Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z)) > 200)
                    p = MetropolitanGround(p);
                player.Teleport(p); environment.hour=data.hour; environment.SetQuality(data.quality); hasWaypoint=data.hasWaypoint; waypoint=data.waypoint; saveStatus="Loaded at ground level";
            } catch(Exception e) { saveStatus="Load failed: "+e.Message; }
        }
        Vector3 MetropolitanGround(Vector3 p)
        {
            int hits = Physics.RaycastNonAlloc(new Vector3(p.x,290,p.z),Vector3.down,groundHits,315,
                ~0,QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int i=0; i<hits; i++)
                if (groundHits[i].collider.TryGetComponent(out SurfaceMetadata metadata) &&
                    metadata.kind == SurfaceKind.Ground && groundHits[i].normal.y > .45f)
                    best = Mathf.Max(best,groundHits[i].point.y);
            return best > MetroPlan.WaterLevel+.1f ? new Vector3(p.x,best+.35f,p.z) : new Vector3(0,3,-52);
        }

        void OnGUI()
        {
            GUI.Box(new Rect(15,15,300,68),$"HELIX CITY\n{environment.hour:00.0} h   |   {environment.fps:0} FPS");
            if(GUI.Button(new Rect(Screen.width-120,15,100,45),mapOpen?"CLOSE MAP":"MAP [M]")) ToggleMap();
            if(mapOpen)
            {
                float s=Mathf.Min(Screen.height-160,Screen.width-50);
                Map(new Rect((Screen.width-s)/2,90,s,s));
                GUI.Label(new Rect(20,Screen.height-65,Screen.width-40,30),"METROPOLIS • Tap to set waypoint • Scroll to zoom • Right drag to pan");
                if(GUI.Button(new Rect(20,Screen.height-35,140,30),"Clear waypoint")) hasWaypoint=false;
                if(GUI.Button(new Rect(170,Screen.height-35,50,30),"+")) zoom=Mathf.Min(4,zoom+.25f);
                if(GUI.Button(new Rect(225,Screen.height-35,50,30),"−")) zoom=Mathf.Max(.6f,zoom-.25f);
            }
            else Map(new Rect(20,95,170,170));
            if(hasWaypoint) GUI.Label(new Rect(20,270,300,25),$"Waypoint {Vector2.Distance(waypoint,new Vector2(player.transform.position.x,player.transform.position.z)):0} m");
            var lift = ObservationLift.Active;
            if (!mapOpen && lift)
            {
                bool toRoof = lift.IsNearStreet(player.transform.position);
                bool toStreet = lift.IsNearRoof(player.transform.position);
                if ((toRoof || toStreet) && GUI.Button(new Rect(Screen.width / 2 - 105, 18, 210, 44),
                    toRoof ? "OBSERVATION DECK [E]" : "RETURN TO PLAZA [E]"))
                    lift.TryRide(player);
            }
            if(Debug.isDebugBuild && !mapOpen)
            {
                GUILayout.BeginArea(new Rect(20,305,220,350),GUI.skin.box);
                GUILayout.Label($"DEVELOPMENT  {environment.fps:0} FPS / {1000/Mathf.Max(1,environment.fps):0.0} ms\n" +
                    $"Sectors {streaming.loaded} / {streaming.sectors.Length} · last load {streaming.lastLoadMilliseconds:0} ms\n" +
                    $"Vehicles {vehicles} · NPCs {pedestrians}\nMemory {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576} MB");
                environment.hour=GUILayout.HorizontalSlider(environment.hour,0,24);
                environment.overcast=GUILayout.Toggle(environment.overcast,"Overcast");
                player.flight=GUILayout.Toggle(player.flight,"Debug flight [F / Space up]");
                int q=GUILayout.SelectionGrid(environment.quality,new[]{"Low","Med","High"},3);
                if(q!=environment.quality) environment.SetQuality(q);
                if(GUILayout.Button("Save")) SaveWorld(); if(GUILayout.Button("Load")) LoadWorld();
                if(GUILayout.Button("Return to plaza")) player.Teleport(new Vector3(0,3,-52));
                if (profiler)
                {
                    if (!profiler.Recording && GUILayout.Button("Record 90 s profile")) profiler.Begin();
                    if (!string.IsNullOrEmpty(profiler.Status)) GUILayout.Label(profiler.Status);
                }
                GUILayout.Label(saveStatus); GUILayout.EndArea();
            }
        }
    }
}
