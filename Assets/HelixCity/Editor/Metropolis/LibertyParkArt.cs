using HelixCity;
using UnityEngine;

namespace HelixCity.EditorArt
{
    internal static class LibertyParkArt
    {
        public static void Place(Transform world, AvenueTreeKit trees, Material grass, Material path, Material stone,
            Material water, Material bronze)
        {
            var root = new GameObject("Liberty Park").transform;
            root.SetParent(world,false);
            root.localPosition=new Vector3(-120,0,-120);
            Geometry.Box("Open recreation lawn",root,new Vector3(0,.12f,0),new Vector3(91,.24f,91),grass);
            var walks=new EnvironmentMesh(1);
            for(int i=0;i<56;i++)
            {
                float a=i*Mathf.PI*2/56, b=(i+1)*Mathf.PI*2/56;
                walks.Face(0,Vector3.up,Loop(a,-1.65f),Loop(b,-1.65f),Loop(b,1.65f),Loop(a,1.65f));
            }
            foreach(int sign in new[]{-1,1})
            {
                walks.Face(0,Vector3.up,new Vector3(-2,.255f,sign*30),new Vector3(2,.255f,sign*30),
                    new Vector3(2,.255f,sign*45.55f),new Vector3(-2,.255f,sign*45.55f));
                walks.Face(0,Vector3.up,new Vector3(sign*31,.258f,-2),new Vector3(sign*44,.258f,-2),
                    new Vector3(sign*44,.258f,2),new Vector3(sign*31,.258f,2));
                walks.Face(0,Vector3.up,new Vector3(-1.6f,.257f,sign*9),new Vector3(1.6f,.257f,sign*9),
                    new Vector3(1.6f,.257f,sign*33),new Vector3(-1.6f,.257f,sign*33));
            }
            Ring(walks,0,Vector3.zero,8.1f,10,.256f,.256f,Vector3.up);
            var walkway=EnvironmentMesh.Instance(root,walks.Save("Liberty Park walks",MetroLandscape.Folder),Vector3.zero,path);
            walkway.gameObject.AddComponent<MeshCollider>().sharedMesh=walkway.GetComponent<MeshFilter>().sharedMesh;
            walkway.gameObject.AddComponent<SurfaceMetadata>().kind=SurfaceKind.Ground;

            var fountain=new EnvironmentMesh(3);
            Ring(fountain,0,Vector3.zero,6.65f,7.2f,.76f,.76f,Vector3.up);
            Ring(fountain,0,Vector3.zero,6.65f,6.65f,.27f,.76f,Vector3.zero);
            Ring(fountain,0,Vector3.zero,7.2f,7.2f,.27f,.76f,Vector3.zero);
            Ring(fountain,1,Vector3.zero,.20f,6.65f,.59f,.59f,Vector3.up);
            var foot=new Vector3(0,.53f,0);
            fountain.Branch(0,foot,foot+Vector3.up*.8f,1.3f,.63f,14);
            for(int blade=0;blade<6;blade++)
            {
                float angle=blade*Mathf.PI/3;
                var v=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var point=foot+v*.45f+Vector3.up*.55f;
                var bend=foot+v*1.12f+Vector3.up*1.70f;
                var top=foot+v*.3f+Vector3.up*3.7f;
                fountain.Branch(2,point,bend,.19f,.17f,7);
                fountain.Branch(2,bend,top,.17f,.065f,7);
            }
            var basin=EnvironmentMesh.Instance(root,fountain.Save("Liberty fountain and bronze sculpture",MetroLandscape.Folder),
                Vector3.zero,stone,water,bronze);
            basin.gameObject.AddComponent<MeshCollider>().sharedMesh=basin.GetComponent<MeshFilter>().sharedMesh;

            Vector2[] groves={new(-36,-25),new(-24,-27),new(26,-24),new(38,-25),new(-37,28),
                new(-25,25),new(-17,34),new(26,26),new(33,22),new(21,35),new(25,10),new(-24,-10)};
            for(int i=0;i<groves.Length;i++)
                trees.Place(root,new Vector3(groves[i].x,.24f,groves[i].y),i%3,1.1f+(i%4)*.17f,i*71);
        }

        static Vector3 Loop(float angle,float offset)
        {
            float wave=2.6f*Mathf.Sin(angle*3)+1.5f*Mathf.Cos(angle*5);
            return new Vector3(Mathf.Cos(angle)*(34+offset+wave),.257f,Mathf.Sin(angle)*(32+offset+wave));
        }

        static void Ring(EnvironmentMesh mesh,int slot,Vector3 center,float inner,float outer,float low,float high,
            Vector3 outward)
        {
            for(int i=0;i<40;i++)
            {
                float a=i*Mathf.PI*2/40, b=(i+1)*Mathf.PI*2/40;
                var u=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var v=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                mesh.Face(slot,outward==Vector3.zero ? u+v : outward,
                    center+u*inner+Vector3.up*low,center+v*inner+Vector3.up*low,
                    center+v*outer+Vector3.up*high,center+u*outer+Vector3.up*high);
            }
        }
    }
}
