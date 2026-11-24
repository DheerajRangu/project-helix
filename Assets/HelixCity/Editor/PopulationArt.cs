using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HelixCity.EditorArt
{
    internal sealed class PopulationArt
    {
        const string Folder="Assets/HelixCity/Art/StreetModels";
        readonly GameObject[] cars=new GameObject[5];
        readonly GameObject[] people=new GameObject[6];
        readonly Material material;

        public PopulationArt()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/HelixCity/Art","StreetModels");
            string path=Folder+"/Street finish.mat";
            material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material)
            {
                Shader shader=Shader.Find("Helix/Street Models");
                if(!shader) throw new System.InvalidOperationException("Unable to import Helix/Street Models shader.");
                material=new Material(shader) {enableInstancing=true};
                AssetDatabase.CreateAsset(material,path);
            }
        }

        internal static Mesh StoreMesh(Mesh fresh)
        {
            string path=Folder+"/"+fresh.name+".asset";
            Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh)
            {
                AssetDatabase.CreateAsset(fresh,path);
                return fresh;
            }
            EditorUtility.CopySerialized(fresh,mesh);
            EditorUtility.SetDirty(mesh);
            Object.DestroyImmediate(fresh);
            return mesh;
        }

        static GameObject SavePrefab(GameObject model)
        {
            string path=Folder+"/"+model.name+".prefab";
            var prefab=PrefabUtility.SaveAsPrefabAsset(model,path);
            Object.DestroyImmediate(model);
            if(!prefab) throw new System.InvalidOperationException("Could not save "+path);
            return prefab;
        }

        public void Explorer(Transform player)
        {
            var model=SavePrefab(ProductionArt.Human(6) ?? CivilianKit.Build(6,material));
            PrefabUtility.InstantiatePrefab(model,player);
        }

        public void Populate(Transform world,WorldConfiguration config)
        {
            for(int i=0;i<cars.Length;i++) cars[i]=SavePrefab(ProductionArt.Vehicle(i) ?? VehicleKit.Build(i,material));
            for(int i=0;i<people.Length;i++) people[i]=SavePrefab(ProductionArt.Human(i) ?? CivilianKit.Build(i,material));
            var traffic=new GameObject("Moving traffic").transform; traffic.SetParent(world,false);
            var walkers=new GameObject("Pedestrians").transform; walkers.SetParent(world,false);
            var parking=new GameObject("Curbside parking").transform; parking.SetParent(world,false);
            Vector3[][] lanes={Loop(Vector3.zero,176,.031f),Loop(Vector3.zero,56,.031f)};
            for(int i=0;i<config.vehicles;i++)
            {
                int loop=i%2, total=(config.vehicles+1-loop)/2;
                var car=(GameObject)PrefabUtility.InstantiatePrefab(cars[i%cars.Length],traffic);
                SetRoute(car,lanes[loop],(i/2+.42f)/total,7,false);
            }
            // Each sidewalk circuit stays two metres inboard of the curb and outside building plots.
            for(int i=0;i<config.pedestrians;i++)
            {
                int block=i%9;
                var center=new Vector3(-120+120*(block%3),0,-120+120*(block/3));
                int total=(config.pedestrians+8-block)/9;
                float start=(i/9+.31f)/total+block*.087f;
                var person=(GameObject)PrefabUtility.InstantiatePrefab(people[(i+block/3)%people.Length],walkers);
                SetRoute(person,Loop(center,47,.202f),start,1.37f,true);
            }
            // Park in the outer three metres of asphalt, clear of crosswalks and moving lanes.
            foreach(float street in new[]{-60f,60f})
                for(int bay=0;bay<5;bay++)
                {
                    float z=-142+bay*10;
                    var car=(GameObject)PrefabUtility.InstantiatePrefab(cars[bay],parking);
                    car.transform.SetPositionAndRotation(new Vector3(street+8.4f,.031f,z),Quaternion.identity);
                }
            foreach (var bay in new[] { (x: -12f, model: 1), (x: 27f, model: 3) })
            {
                var car = (GameObject)PrefabUtility.InstantiatePrefab(cars[bay.model], parking);
                car.transform.SetPositionAndRotation(new Vector3(bay.x,.031f,-68.5f), Quaternion.Euler(0,90,0));
            }
        }

        static Vector3[] Loop(Vector3 center,float extent,float ground)
        {
            return new[]{center+new Vector3(-extent,ground,-extent),center+new Vector3(-extent,ground,extent),
                center+new Vector3(extent,ground,extent),center+new Vector3(extent,ground,-extent)};
        }

        static void SetRoute(GameObject model,Vector3[] route,float progress,float speed,bool pedestrian)
        {
            float point=Mathf.Repeat(progress,1)*4;
            int segment=Mathf.FloorToInt(point);
            int next=(segment+1)%4;
            model.transform.SetPositionAndRotation(Vector3.Lerp(route[segment],route[next],point-segment),
                Quaternion.LookRotation(route[next]-route[segment]));
            var agent=model.AddComponent<RouteAgent>();
            agent.route=route; agent.next=next; agent.speed=speed; agent.pedestrian=pedestrian;
        }
    }
}
