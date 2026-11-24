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
        List<BuildingPlot> plots;
        Vector2 waypoint;
        bool hasWaypoint;
        Vector2 pan;
        float zoom=1;
        string saveStatus="";
        [Serializable] sealed class Save { public int version=1; public int seed; public Vector3 position; public float hour; public int quality; public bool hasWaypoint; public Vector2 waypoint; }
        void Awake() { plots=CityLayout.Create(configuration.seed); }
        public void ToggleMap() => mapOpen = !mapOpen;
        void Update()
        {
            if (Keyboard.current == null) return;
            if (Keyboard.current.mKey.wasPressedThisFrame) ToggleMap();
            if (!mapOpen && Keyboard.current.eKey.wasPressedThisFrame && ObservationLift.Active)
                ObservationLift.Active.TryRide(player);
        }
        Vector2 MapPoint(Vector3 p, Rect rect) => rect.center + new Vector2(p.x,-p.z)*rect.width/440*zoom+pan;
        void Draw(Rect rect, Color color) { var old=GUI.color; GUI.color=color; GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=old; }
        void Map(Rect rect)
        {
            GUI.BeginGroup(rect); var area=new Rect(0,0,rect.width,rect.height);
            Draw(area,new Color(.035f,.09f,.12f));
            foreach(float r in WorldConfiguration.Roads)
            {
                var a=MapPoint(new Vector3(r,0,200),area); var b=MapPoint(new Vector3(r,0,-200),area);
                Draw(new Rect(a.x-3,a.y,6,b.y-a.y),new Color(.3f,.37f,.4f));
                a=MapPoint(new Vector3(-200,0,r),area); b=MapPoint(new Vector3(200,0,r),area);
                Draw(new Rect(a.x,a.y-3,b.x-a.x,6),new Color(.3f,.37f,.4f));
            }
            foreach(var plot in plots)
            {
                var p=MapPoint(plot.center,area); float s=area.width/440*zoom;
                Draw(new Rect(p.x-plot.size.x*s/2,p.y-plot.size.z*s/2,plot.size.x*s,plot.size.z*s),plot.landmark?new Color(.9f,.38f,.18f):new Color(.48f,.6f,.64f));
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
                        var p=(e.mousePosition-area.center-pan)*440/(area.width*zoom);
                        waypoint=new Vector2(Mathf.Clamp(p.x,-200,200),Mathf.Clamp(-p.y,-200,200)); hasWaypoint=true; e.Use();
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
                player.Teleport(p); environment.hour=data.hour; environment.SetQuality(data.quality); hasWaypoint=data.hasWaypoint; waypoint=data.waypoint; saveStatus="Loaded at ground level";
            } catch(Exception e) { saveStatus="Load failed: "+e.Message; }
        }
        void OnGUI()
        {
            GUI.Box(new Rect(15,15,300,68),$"HELIX CITY / DOWNTOWN\n{environment.hour:00.0} h   |   {environment.fps:0} FPS");
            if(GUI.Button(new Rect(Screen.width-120,15,100,45),mapOpen?"CLOSE MAP":"MAP [M]")) ToggleMap();
            if(mapOpen)
            {
                float s=Mathf.Min(Screen.height-160,Screen.width-50);
                Map(new Rect((Screen.width-s)/2,90,s,s));
                GUI.Label(new Rect(20,Screen.height-65,Screen.width-40,30),"DOWNTOWN • Tap to set waypoint • Scroll to zoom • Right drag to pan");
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
                GUILayout.Label($"DEVELOPMENT\nSectors: {streaming.loaded}\nMemory: {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576} MB");
                environment.hour=GUILayout.HorizontalSlider(environment.hour,0,24);
                environment.overcast=GUILayout.Toggle(environment.overcast,"Overcast");
                player.flight=GUILayout.Toggle(player.flight,"Debug flight [F / Space up]");
                int q=GUILayout.SelectionGrid(environment.quality,new[]{"Low","Med","High"},3);
                if(q!=environment.quality) environment.SetQuality(q);
                if(GUILayout.Button("Save")) SaveWorld(); if(GUILayout.Button("Load")) LoadWorld();
                if(GUILayout.Button("Return to plaza")) player.Teleport(new Vector3(0,3,-52));
                GUILayout.Label(saveStatus); GUILayout.EndArea();
            }
        }
    }
}
