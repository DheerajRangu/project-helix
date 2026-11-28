using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HelixCity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace ProjectRex
{
    // SessionState keeps the batch request across the Play Mode domain reload.
    [InitializeOnLoad]
    public static class RexPhase4PlaySmoke
    {
        const string Pending="ProjectRex.Phase4PlaySmoke";
        const string Folder="Logs/RexPhase4";
        static Report report;
        static IEnumerator run;
        static double deadline;
        static int lastFrame=-1;
        static string stage;

        [Serializable]
        sealed class Report
        {
            public string unityVersion, failure, capture;
            public bool passed;
            public List<string> checks=new List<string>();
            public List<string> errors=new List<string>();
            public List<string> abilities=new List<string>();
        }

        static RexPhase4PlaySmoke()
        {
            if (SessionState.GetBool(Pending,false)) Monitor();
        }

        public static void Run()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Use a batch Editor in Edit Mode without -quit.");

            Directory.CreateDirectory(Folder);
            RexPhase4Assets.BakeAndValidate();
            EditorSceneManager.OpenScene(RexEditor.Scene);
            SessionState.SetBool(Pending,true);
            Monitor();
            EditorApplication.EnterPlaymode();
        }

        static void Monitor()
        {
            report=new Report {unityVersion=Application.unityVersion};
            stage="enter Play Mode";
            deadline=EditorApplication.timeSinceStartup+260;
            EditorApplication.update-=Tick;
            EditorApplication.update+=Tick;
            Application.logMessageReceived-=RecordError;
            Application.logMessageReceived+=RecordError;
        }

        static void RecordError(string text,string trace,LogType type)
        {
            if ((type==LogType.Error || type==LogType.Exception || type==LogType.Assert) && report.errors.Count<16)
                report.errors.Add(text+"\n"+trace);
        }

        static void Tick()
        {
            try
            {
                if (report.errors.Count>0) throw new InvalidOperationException("Unity logged an error during "+stage);
                if (EditorApplication.timeSinceStartup>deadline) throw new TimeoutException("Timed out during "+stage);
                if (!EditorApplication.isPlaying || Time.frameCount<3 || lastFrame==Time.frameCount) return;

                lastFrame=Time.frameCount;
                run??=Route();
                if (!run.MoveNext()) Finish(null);
            }
            catch (Exception error) { Finish(error.ToString()); }
        }

        static void Check(bool passed,string label)
        {
            if (!passed) throw new InvalidOperationException(label+" failed.");
            report.checks.Add(label);
        }

        static IEnumerator Route()
        {
            var world=Object.FindFirstObjectByType<RexWorld>();
            Check(world && world.Traversal && world.Neighborhood!=null, "Rudrapur and Phase 3 assets loaded");
            var player=world.Player;
            var traversal=world.Traversal;
            var input=player.GetComponent<MobileInputController>();
            var animator=player.GetComponentInChildren<Animator>();
            Check(input.TraversalActions && animator && animator.avatar && animator.avatar.isValid &&
                animator.avatar.isHuman && animator.runtimeAnimatorController && !animator.applyRootMotion,
                "Kael Humanoid rig, Animator and mobile actions are attached");
            var candidate=Resources.Load<GameObject>("RexKaelCandidate");
            Check(candidate && player.Find("Kael visual/"+candidate.name+"(Clone)"),"Kael V2 candidate was baked and spawned");
            traversal.StateChanged+=mode =>
            {
                string label=mode.ToString();
                if (!report.abilities.Contains(label)) report.abilities.Add(label);
            };
            while (!traversal.OnGround || world.ActiveTiles<9) yield return null;
            var vehicle=GameObject.Find("Rudrapur auto");
            Check(vehicle && vehicle.GetComponent<Rigidbody>() && vehicle.GetComponent<BoxCollider>(),
                "A live traffic vehicle has a rigidbody and collision");
            Vector3 vehicleStart=vehicle.transform.position;
            var pedestrian=GameObject.Find("Bazaar pedestrian");
            Check(pedestrian && pedestrian.GetComponentInChildren<Animator>(),"A live bazaar pedestrian is animated");
            Vector3 pedestrianStart=pedestrian.transform.position;
            int tileLoads=0;
            world.TileLoaded+=_=>tileLoads++;
            var driver=new Driver(world,input);
            float entry=world.Showcase.MarketEntranceZ;

            stage="avenue and market";
            var sidewalk=driver.Walk(new Vector2(967.45f,-551));
            while (sidewalk.MoveNext()) yield return null;
            var storefronts=driver.Walk(new Vector2(967.45f,entry));
            while (storefronts.MoveNext()) yield return null;
            Check(vehicle && Vector3.Distance(vehicleStart,vehicle.transform.position)>1,"A live traffic agent moved");
            Check(pedestrian && Vector3.Distance(pedestrianStart,pedestrian.transform.position)>.40f,"A live pedestrian moved");
            Check(tileLoads>0,"The benchmark crossed a streaming boundary");
            var entryLeg=driver.Walk(new Vector2(922.75f,entry));
            while (entryLeg.MoveNext()) yield return null;
            Check(player.position.x<924 && traversal.OnGround,"Market passage reached on foot");
            Check(Physics.Raycast(new Vector3(928.1f,9,-395.5f),Vector3.down,out var parked,4,
                ~0,QueryTriggerInteraction.Ignore) && parked.collider is BoxCollider,
                "Parked market auto has standing-height collision");
            Check(Physics.Raycast(new Vector3(931.49f,23,-431.0f),Vector3.down,out var access,19,
                ~0,QueryTriggerInteraction.Ignore) && access.collider is MeshCollider &&
                access.collider.name=="Roof approach and link surfaces",
                "Existing rooftop approach stairs are collidable");
            var service=driver.Walk(new Vector2(952.62f,entry));
            while (service.MoveNext()) yield return null;
            Check(player.position.x>951,"Service passage returned to the avenue");

            stage="super sprint and charged jump";
            var sprint=driver.Walk(new Vector2(952.62f,-435.0f),surge:true);
            while (sprint.MoveNext()) yield return null;
            Check(driver.PeakSpeed>15,"Super sprint exceeded 15 metres per second");
            float street=player.position.y;
            input.SetAutomatedTraversal(Vector2.zero,holdJump:true);
            var held=Time.time+.94f;
            while (Time.time<held) yield return null;
            Check(traversal.ChargeFraction>.9f,"Charged jump reached full charge");
            input.SetAutomatedTraversal(Vector2.zero);
            float maximum=street;
            while (traversal.State!=RexTraversalController.Mode.Airborne) yield return null;
            while (!traversal.OnGround)
            {
                maximum=Mathf.Max(maximum,player.position.y);
                yield return null;
            }
            Check(maximum-street>10.4f && maximum-street<13.5f,"Charged jump achieved the expected apex and landed");

            stage="first wall run and adjacent roof";
            var first=driver.Wall("REX-BLD-08",new Vector2(952.08f,-421.55f),Vector2.left);
            while (first.MoveNext()) yield return null;
            var roofStart=driver.Walk(new Vector2(942.20f,-425.5f),arrival:.32f);
            while (roofStart.MoveNext()) yield return null;
            Vector2 south=driver.Input(Vector2.down);
            input.SetAutomatedTraversal(south,holdJump:true);
            yield return null;
            yield return null;
            input.SetAutomatedTraversal(south);
            float jumpTimeout=Time.time+3;
            while (player.position.z>-429.8f)
            {
                if (Time.time>jumpTimeout) throw new TimeoutException("Adjacent roof jump stalled.");
                yield return null;
            }
            input.SetAutomatedTraversal(Vector2.zero);
            while (!traversal.OnGround) yield return null;
            Check(player.position.y>16 && player.position.z<-429.7f,"Adjacent rooftop landed above the street");

            stage="air dash down to street";
            var roofExit=driver.Walk(new Vector2(949.5f,-430.15f),arrival:.35f);
            while (roofExit.MoveNext()) yield return null;
            Vector2 east=driver.Input(Vector2.right);
            input.SetAutomatedTraversal(east,holdJump:true);
            yield return null;
            yield return null;
            input.SetAutomatedTraversal(east);
            while (traversal.OnGround) yield return null;
            input.SetAutomatedTraversal(east,traversal:true);
            while (traversal.State!=RexTraversalController.Mode.AirDash) yield return null;
            float dashStart=player.position.x;
            input.SetAutomatedTraversal(Vector2.zero);
            while (traversal.State==RexTraversalController.Mode.AirDash) yield return null;
            Check(player.position.x-dashStart>10.5f,"Air dash crossed the expected open-air distance");
            while (!traversal.OnGround) yield return null;
            Check(player.position.y<6 && report.abilities.Contains("Landing"),"Controlled landing returned to street level");

            stage="two additional wall runs";
            foreach (var entryPoint in new[] {("REX-BLD-23",new Vector2(967.91f,-443.2f)),
                                                ("REX-BLD-11",new Vector2(967.91f,-452.8f))})
            {
                var run=driver.Wall(entryPoint.Item1,entryPoint.Item2,Vector2.right);
                while (run.MoveNext()) yield return null;
                var edge=driver.Walk(new Vector2(969.3f,entryPoint.Item2.y),arrival:.28f);
                while (edge.MoveNext()) yield return null;
                Vector2 west=driver.Input(Vector2.left);
                input.SetAutomatedTraversal(west,holdJump:true);
                yield return null;
                yield return null;
                input.SetAutomatedTraversal(west);
                while (player.position.x>965.6f) yield return null;
                input.SetAutomatedTraversal(Vector2.zero);
                while (!traversal.OnGround) yield return null;
            }

            stage="night, monsoon, streaming and return";
            Check(world.GetComponent<RexNeighborhoodSignals>(),"Avenue signal controller initialized");
            var phaseDeadline=Time.time+31;
            while (RexNeighborhoodSignals.IsRed && Time.time<phaseDeadline) yield return null;
            Check(!RexNeighborhoodSignals.IsRed,"Avenue signal opens the traffic lane");
            while (!RexNeighborhoodSignals.IsRed && Time.time<phaseDeadline) yield return null;
            Check(RexNeighborhoodSignals.IsRed &&
                RexNeighborhoodSignals.AvenueSpeed(new Vector2(958.4f,-477),Vector2.up,7)<2,
                "Timed red signal requests braking in the northbound left lane");
            var weather=world.GetComponent<RexWeather>();
            Check(weather,"Weather controller initialized");
            weather.SetPreset(2);
            Check(world.Environment.hour>20,"Night preset selected");
            weather.SetPreset(3);
            while (!weather.RainAudible) yield return null;
            Check(weather.RainPlaying && world.Environment.overcast,"Monsoon particles, audio and overcast activated");
            Check(world.CollisionReady(world.Spawn) && world.ActiveTiles<=25,"Near collision and streaming ring are present");
            var start=driver.Walk(new Vector2(967.4f,-548));
            while (start.MoveNext()) yield return null;
            var returned=driver.Walk(new Vector2(world.Spawn.x,world.Spawn.z));
            while (returned.MoveNext()) yield return null;
            Check(Vector3.Distance(player.position,world.Spawn)<1.2f,"Player returned to the original spawn");
            if (SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            {
                string capture=Folder+"/Rudrapur_PlayMode_"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".png";
                ScreenCapture.CaptureScreenshot(capture);
                float time=Time.realtimeSinceStartup+8;
                while (!File.Exists(capture) && Time.realtimeSinceStartup<time) yield return null;
                if (File.Exists(capture)) report.capture=capture;
            }
        }

        sealed class Driver
        {
            readonly RexWorld world;
            readonly MobileInputController input;
            public float PeakSpeed { get; private set; }

            public Driver(RexWorld city,MobileInputController controls)
            {
                world=city;
                input=controls;
            }

            public Vector2 Input(Vector2 direction)
            {
                Vector3 forward=Vector3.ProjectOnPlane(Camera.main.transform.forward,Vector3.up).normalized;
                Vector3 right=Vector3.Cross(Vector3.up,forward);
                Vector3 worldSpace=new Vector3(direction.x,0,direction.y);
                return new Vector2(Vector3.Dot(worldSpace,right),Vector3.Dot(worldSpace,forward));
            }

            public IEnumerator Walk(Vector2 target,bool surge=false,float arrival=.55f)
            {
                float timeout=Time.time+42;
                while (true)
                {
                    Vector2 delta=target-RexLayout.Flat(world.Player.position);
                    if (delta.magnitude<=arrival) break;
                    if (Time.time>timeout) throw new TimeoutException($"Could not walk to {target}. Player at {world.Player.position}.");
                    float amount=delta.magnitude<2.5f ? .55f : 1;
                    input.SetAutomatedTraversal(Input(delta.normalized)*amount,surge:surge && delta.magnitude>9);
                    PeakSpeed=Mathf.Max(PeakSpeed,world.Traversal.HorizontalSpeed);
                    yield return null;
                }
                input.SetAutomatedTraversal(Vector2.zero);
                while (world.Traversal.HorizontalSpeed>.12f) yield return null;
            }

            public IEnumerator Wall(string id,Vector2 start,Vector2 normal)
            {
                var approach=Walk(start,arrival:.24f);
                while (approach.MoveNext()) yield return null;
                float floor=world.Player.position.y;
                input.SetAutomatedTraversal(Input(normal),traversal:true);
                yield return null;
                yield return null;
                Check(world.Traversal.State==RexTraversalController.Mode.WallRun && world.Traversal.WallBuilding==id,
                    "Wall run began on "+id);
                input.SetAutomatedTraversal(Vector2.zero);
                while (world.Traversal.State==RexTraversalController.Mode.WallRun ||
                       world.Traversal.State==RexTraversalController.Mode.Rooftop ||
                       !world.Traversal.OnGround) yield return null;
                Check(world.Player.position.y-floor>7,"Roof transition raised Kael onto "+id);
            }
        }

        static void Finish(string failure)
        {
            EditorApplication.update-=Tick;
            Application.logMessageReceived-=RecordError;
            SessionState.EraseBool(Pending);
            report.failure=failure;
            report.passed=failure==null;
            File.WriteAllText(Folder+"/PlayMode.json",JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.passed?0:1);
        }
    }
}
