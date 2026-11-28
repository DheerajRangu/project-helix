using System.Collections.Generic;
using UnityEngine;

namespace ProjectRex
{
    internal sealed class RexPopulation : MonoBehaviour
    {
        sealed class Circuit
        {
            public readonly Vector2[] points;
            readonly float[] distances;
            public float Length => distances[distances.Length - 1];

            public Circuit(Vector2[] vertices, float laneOffset = 0)
            {
                points=(Vector2[])vertices.Clone();
                distances=new float[points.Length+1];
                for (int i=0;i<points.Length;i++)
                {
                    Vector2 before=(vertices[i]-vertices[(i+vertices.Length-1)%vertices.Length]).normalized;
                    Vector2 after=(vertices[(i+1)%vertices.Length]-vertices[i]).normalized;
                    Vector2 bisector=new Vector2(-before.y-after.y,before.x+after.x);
                    points[i]+=bisector*(laneOffset/Mathf.Max(.15f,1+Vector2.Dot(before,after)));
                }
                for (int i=0;i<points.Length;i++)
                    distances[i+1]=distances[i]+Vector2.Distance(points[i],points[(i+1)%points.Length]);
            }

            public Vector2 Place(float position, out Vector2 heading)
            {
                position=Mathf.Repeat(position,Length);
                int i=0;
                while (i<points.Length-1 && position>=distances[i+1]) i++;
                Vector2 a=points[i],b=points[(i+1)%points.Length];
                heading=(b-a).normalized;
                return Vector2.Lerp(a,b,(position-distances[i])/(distances[i+1]-distances[i]));
            }
        }

        sealed class Agent
        {
            public Transform transform;
            public Animator animator;
            public Circuit route;
            public float progress, speed, targetSpeed, phase, height;
            public bool car, crossing;
        }

        readonly List<Agent> agents=new List<Agent>();
        readonly List<Mesh> meshes=new List<Mesh>();
        RexWorld world;
        Transform holder;

        public void Initialize(RexWorld rex, GameObject pedestrianPrefab)
        {
            world=rex;
            holder=new GameObject("Bazaar Ward local population").transform;
            holder.SetParent(transform,false);
            var outer=new[] { Node("B00"),Node("B40"),Node("B44"),Node("B04") };
            var inner=new[] { Node("B11"),Node("B31"),Node("B33"),Node("B13") };
            CreateVehicles(new Circuit(outer,1.59f),8,0);
            System.Array.Reverse(outer);
            CreateVehicles(new Circuit(outer,1.59f),7,1);
            CreateVehicles(new Circuit(inner,1.15f),6,2);
            if (world.Showcase != null)
            {
                var avenue=new[] { Node("B20"),Node("B24"),Node("B44"),Node("B40") };
                CreateVehicles(new Circuit(avenue,1.60f),6,3);
                System.Array.Reverse(avenue);
                CreateVehicles(new Circuit(avenue,1.60f),5,4);
            }
            if (pedestrianPrefab)
            {
                Walkers(pedestrianPrefab,845.28f,-461.9f,952.68f,-357.32f,8,0);
                Walkers(pedestrianPrefab,967.32f,-461.9f,1074.72f,-357.32f,8,1);
                Walkers(pedestrianPrefab,845.28f,-342.68f,952.68f,-238.1f,8,2);
                Walkers(pedestrianPrefab,967.32f,-342.68f,1074.72f,-238.1f,8,3);
                foreach (var court in world.Layout.markets)
                    for (int stand=1;stand<8;stand+=2)
                    {
                        bool replaced=world.Showcase != null && world.Showcase.ReplacesWestMarket && court.x<960;
                        float x=replaced?879+stand*3.92f:court.x+(stand-3.5f)*5.7f;
                        float z=replaced?-411.5f:court.z-8.33f;
                        var space=new Circuit(new[] { new Vector2(x,z),new Vector2(x+.6f,z),
                            new Vector2(x+.6f,z-.45f),new Vector2(x,z-.45f) });
                        CreatePedestrian(pedestrianPrefab,space,0,0,.051f,stand,"Bazaar vendor");
                    }
                if (world.Showcase != null)
                {
                    // Use the two marked crosswalks on either side of the existing junction.
                    var crossing=new Circuit(new[] {new Vector2(952.6f,-474),new Vector2(967.3f,-474),
                        new Vector2(967.3f,-458),new Vector2(952.6f,-458)});
                    for (int i=0;i<4;i++)
                        CreatePedestrian(pedestrianPrefab,crossing,crossing.Length*(i+.17f)/4,
                            1.12f,.09f,i*7.7f,"Crossing pedestrian",true);
                }
            }
        }

        Vector2 Node(string id) => world.Layout.NodePosition(id);

        void CreateVehicles(Circuit circuit,int count,int lane)
        {
            Color32[] paint={new Color32(213,154,45,35),new Color32(202,167,60,35),new Color32(194,140,48,45)};
            string[] streetFleet={"auto","sedan","hatchback","auto","van","suv","bus","truck"};
            string[] alleyFleet={"auto","scooter","auto","motorcycle","hatchback"};
            string[] avenueFleet={"auto","scooter","sedan","motorcycle","bus","auto","hatchback","van"};

            for (int index=0;index<count;index++)
            {
                bool bus=lane!=2 && index%7==6;
                string[] fleet=lane==2?alleyFleet:lane>=3 && world.Neighborhood!=null?avenueFleet:streetFleet;
                string vehicle=fleet[(index+lane*2)%fleet.Length];
                var obj=new GameObject(world.Showcase != null ? $"Rudrapur {vehicle}" : bus?"Rudrapur city bus":"Rudrapur auto-rickshaw").transform;
                obj.SetParent(holder,false);
                Vector3 size;
                if (world.Neighborhood != null) size=world.Neighborhood.MountVehicle(obj,vehicle);
                else if (world.Showcase != null) size=world.Showcase.MountVehicle(obj,vehicle);
                else
                {
                    var batch=new RexMesh();
                    if (bus) Bus(batch);
                    else RexArt.Rickshaw(batch,paint[(index+lane)%paint.Length]);
                    var mesh=batch.Build(obj.name);
                    meshes.Add(mesh);
                    obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=world.architecture;
                    size=bus?new Vector3(2.4f,3f,8.1f):new Vector3(1.4f,1.72f,2.4f);
                }
                var collider=obj.gameObject.AddComponent<BoxCollider>();
                collider.center=Vector3.up*(size.y*.5f);
                collider.size=size;
                var body=obj.gameObject.AddComponent<Rigidbody>();
                body.isKinematic=true;
                body.useGravity=false;
                var agent=new Agent { transform=obj, route=circuit, progress=circuit.Length*(index+.21f)/count,
                    car=true,targetSpeed=size.z>5.9f?6.2f:7.8f,height=.087f };
                agents.Add(agent);
                Position(agent);
            }
        }

        void Walkers(GameObject visual,float left,float south,float right,float north,int count,int order)
        {
            var path=new Circuit(new[] { new Vector2(left,south),new Vector2(left,north),
                new Vector2(right,north),new Vector2(right,south) });
            for (int index=0;index<count;index++)
                CreatePedestrian(visual,path,path.Length*(index+.36f+order*.1f)/count,
                    1.19f+(index%4)*.13f,.20f,index*5.2f+order,"Bazaar pedestrian");
        }

        void CreatePedestrian(GameObject visual,Circuit route,float progress,float speed,float height,float phase,string name,
            bool crossing=false)
        {
            var wardrobe=world.showcasePeople;
            if (world.Showcase != null && wardrobe != null && wardrobe.Length>0)
            {
                var variant=wardrobe[Mathf.Abs(Mathf.RoundToInt(phase*3.9f+progress))%wardrobe.Length];
                if (variant) visual=variant;
            }
            var pedestrian=Instantiate(visual,holder);
            pedestrian.name=name;
            foreach (var collider in pedestrian.GetComponentsInChildren<Collider>()) collider.enabled=false;
            var agent=new Agent { transform=pedestrian.transform, animator=pedestrian.GetComponentInChildren<Animator>(),
                route=route,progress=progress,targetSpeed=speed,height=height,phase=phase,crossing=crossing };
            agents.Add(agent);
            Position(agent);
        }

        void Update()
        {
            float dt=Time.deltaTime;
            foreach (var agent in agents)
            {
                Vector2 x=agent.route.Place(agent.progress,out var forward);
                float distance=(world.Player.position-RexLayout.At(x,world.Player.position.y)).sqrMagnitude;
                bool visible=distance<=(agent.car?420*420:190*190);
                if (agent.transform.gameObject.activeSelf!=visible) agent.transform.gameObject.SetActive(visible);
                float target=agent.targetSpeed;
                if (agent.car && visible) target=TrafficSpeed(agent,x,forward,target);
                if (!agent.car && Mathf.Repeat(Time.time+agent.phase,31)<3.8f) target=0;
                agent.speed=Mathf.MoveTowards(agent.speed,target,dt*(agent.car?5.4f:2.5f));
                agent.progress=Mathf.Repeat(agent.progress+dt*agent.speed,agent.route.Length);
                if (!visible) continue;
                Position(agent);
            }
        }

        float TrafficSpeed(Agent agent,Vector2 position,Vector2 direction,float speed)
        {
            Vector2 relative=RexLayout.Flat(world.Player.position)-position;
            float front=Vector2.Dot(relative,direction);
            float width=Mathf.Abs(relative.x*direction.y-relative.y*direction.x);
            if (front>-1f && front<9 && width<1.65f) speed*=Mathf.InverseLerp(3.2f,9,front);

            foreach (var other in agents)
            {
                if (other.crossing && other.transform.gameObject.activeSelf)
                {
                    Vector2 walker=RexLayout.Flat(other.transform.position)-position;
                    float ahead=Vector2.Dot(walker,direction);
                    float offset=Mathf.Abs(walker.x*direction.y-walker.y*direction.x);
                    if (ahead>=0 && ahead<8 && offset<1.75f) speed*=Mathf.InverseLerp(2.0f,8,ahead);
                }
                if (!other.car || other==agent || agent.route!=other.route) continue;
                float gap=Mathf.Repeat(other.progress-agent.progress,agent.route.Length);
                if (gap<21) speed*=Mathf.InverseLerp(8.2f,21,gap);
            }
            return world.Neighborhood == null ? speed : RexNeighborhoodSignals.AvenueSpeed(position,direction,speed);
        }

        void Position(Agent agent)
        {
            Vector2 p=agent.route.Place(agent.progress,out Vector2 heading);
            Vector3 at=RexLayout.At(p,world.Layout.Height(p)+agent.height);
            Quaternion headingRotation=Quaternion.LookRotation(RexLayout.At(heading,0));
            agent.transform.SetPositionAndRotation(at,headingRotation);
            if (agent.animator && !(agent.animator.GetComponent<HelixCity.HumanoidMotion>()))
            {
                agent.animator.SetFloat("Speed",agent.speed);
                agent.animator.SetBool("Grounded",true);
            }
        }

        static void Bus(RexMesh mesh)
        {
            var blue=new Color32(57,107,135,35);
            var sand=new Color32(226,211,169,0);
            var glass=new Color32(43,61,64,90);
            RexArt.Box(mesh,0,1.87f,0,2.43f,1.72f,8.0f,sand);
            RexArt.Box(mesh,0,.91f,0,2.45f,.63f,8.06f,blue);
            RexArt.Box(mesh,0,2.77f,-.26f,2.33f,.26f,7.57f,blue);
            RexArt.Box(mesh,0,1.98f,4.033f,2.11f,.86f,.084f,glass);
            RexArt.Box(mesh,0,2.57f,4.031f,1.14f,.23f,.073f,RexArt.Iron);
            for (int side=-1;side<=1;side+=2)
            {
                for (int i=0;i<6;i++) RexArt.Box(mesh,side*1.223f,2.05f,(i-2.5f)*1.115f,.046f,.64f,.96f,glass);
                RexArt.Box(mesh,side*.78f,.98f,4.066f,.46f,.17f,.046f,RexArt.Concrete);
                for (int direction=-1;direction<=1;direction+=2)
                {
                    mesh.origin=new Vector3(side*1.13f-.12f,.46f,direction*2.49f);
                    mesh.rotation=Quaternion.Euler(0,0,-90);
                    mesh.Cylinder(Vector3.zero,.44f,.24f,RexArt.Iron,14);
                }
            }
            mesh.origin=Vector3.zero; mesh.rotation=Quaternion.identity;
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes) Destroy(mesh);
        }
    }
}
