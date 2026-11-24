using UnityEngine;
using static HelixCity.EditorArt.StreetMesh;

namespace HelixCity.EditorArt
{
    internal static class CivilianKit
    {
        public static readonly string[] Names = {"Courier", "Archivist", "Steward", "Mechanic", "Commuter", "Visitor", "Explorer"};
        static readonly string[] Jackets={"A86043","5F797A","354153","45656F","A99980","8A6774","38454B"};
        static readonly string[] Trousers={"414647","514943","333946","525653","363C46","454351","30383F"};
        static readonly string[] Skin={"995F42","C78D69","915F47","D5A181","B67F60","8C5C47","B77C57"};
        static readonly string[] Hair={"302824","47382F","211E1E","543B2D","39302B","332727","292C2E"};
        static Vector4 L(float height,float x,float z,float forward=0) => new Vector4(height,x,z,forward);

        public static GameObject Build(int kind,Material mat)
        {
            var root=new GameObject(Names[kind]);
            var b=new Transform[9];
            var m=new StreetMesh();
            Color32 top=Paint(Jackets[kind]), pants=Paint(Trousers[kind]), skin=Paint(Skin[kind]), hair=Paint(Hair[kind]), shoe=Paint("302F31");
            float shoulders=(kind%3==1 ? .202f : .23f);
            Transform Joint(int i,string name,int parent,Vector3 local)
            {
                var t=new GameObject(name).transform;
                t.SetParent(parent<0?root.transform:b[parent],false); t.localPosition=local; b[i]=t; return t;
            }
            Joint(0,"Pelvis",-1,Vector3.up*.91f);
            Joint(1,"Chest",0,Vector3.up*.13f);
            Joint(2,"Head",1,Vector3.up*.48f);
            m.Oval(Vector3.zero,pants,L(.78f,.135f,.10f),L(.9f,.171f,.122f),L(1.01f,.145f,.103f));
            m.bone=1;
            m.Oval(Vector3.zero,top,L(.9f,.175f,.135f),L(1.035f,.16f,.115f),L(1.25f,.198f,.137f),L(1.42f,shoulders,.123f),L(1.48f,.115f,.092f));
            m.Oval(Vector3.zero,skin,L(1.45f,.068f,.061f),L(1.56f,.064f,.066f));
            m.bone=2;
            m.Oval(Vector3.zero,skin,L(1.50f,.066f,.081f,.034f),L(1.56f,.092f,.103f,.025f),L(1.66f,.114f,.116f,.011f),L(1.755f,.100f,.10f),L(1.79f,.054f,.063f));
            m.Oval(Vector3.zero,hair,L(1.678f,.114f,.109f,-.012f),L(1.748f,.112f,.115f),L(1.798f,.075f,.086f));
            m.Box(new Vector3(0,1.627f,.124f),new Vector3(.037f,.038f,.026f),skin);
            foreach(int side in new[]{-1,1})
            {
                m.bone=2;
                m.Box(new Vector3(side*.048f,1.661f,.117f),new Vector3(.029f,.009f,.012f),hair);
                int arm=side<0 ? 3 : 4, thigh=side<0 ? 5 : 6, shin=side<0 ? 7 : 8;
                Joint(arm,side<0?"Left shoulder":"Right shoulder",1,new Vector3(side*shoulders,.37f,0));
                Joint(thigh,side<0?"Left hip":"Right hip",0,new Vector3(side*.088f,-.05f,0));
                Joint(shin,side<0?"Left knee":"Right knee",thigh,new Vector3(0,-.43f,0));
                m.bone=arm;
                var shoulder=new Vector3(side*shoulders,0,0);
                m.Oval(shoulder,top,L(1.12f,.059f,.061f,-.02f),L(1.28f,.077f,.079f,-.015f),L(1.4f,.08f,.085f),L(1.43f,.038f,.048f));
                m.Oval(shoulder,kind==3?skin:top,L(.93f,.046f,.045f,.035f),L(1.04f,.051f,.056f),L(1.15f,.063f,.065f,-.021f));
                m.Oval(shoulder,skin,L(.83f,.027f,.03f,.056f),L(.894f,.048f,.048f,.048f),L(.954f,.042f,.042f,.036f));
                m.bone=thigh;
                var hip=new Vector3(side*.09f,0,0);
                m.Oval(hip,pants,L(.411f,.065f,.069f),L(.59f,.081f,.087f),L(.76f,.094f,.11f),L(.881f,.092f,.101f));
                m.bone=shin;
                m.Oval(hip,pants,L(.105f,.062f,.063f),L(.26f,.075f,.081f,-.017f),L(.435f,.066f,.071f));
                m.Oval(hip,shoe,L(.016f,.073f,.139f,.047f),L(.075f,.076f,.141f,.05f),L(.142f,.065f,.082f));
            }
            m.bone=1;
            if(kind==0 || kind==6)
            {
                m.Oval(new Vector3(0,0,-.125f),kind==6?Paint("AC6346"):Paint("555A49"),
                    L(1.03f,.12f,.066f),L(1.12f,.149f,.075f),L(1.34f,.14f,.072f),L(1.4f,.099f,.052f));
                foreach(int side in new[]{-1,1}) m.Box(new Vector3(side*.111f,1.273f,.092f),new Vector3(.036f,.3f,.051f),shoe);
            }
            if(kind==1 || kind==4) m.Oval(Vector3.zero,Paint("B9B095"),L(1.41f,.101f,.104f),L(1.49f,.104f,.099f));
            if(kind==3) m.Box(new Vector3(0,1.262f,.132f),new Vector3(.34f,.036f,.015f),Paint("D7BA78"));
            var bind=new Matrix4x4[b.Length];
            for(int i=0;i<b.Length;i++) bind[i]=b[i].worldToLocalMatrix*root.transform.localToWorldMatrix;
            var renderer=root.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh=PopulationArt.StoreMesh(m.Bake(Names[kind],bind)); renderer.sharedMaterial=mat;
            renderer.rootBone=b[0]; renderer.bones=b; renderer.quality=SkinQuality.Bone1;
            renderer.localBounds=new Bounds(new Vector3(0,.9f,0),new Vector3(1.55f,2.1f,1.75f));
            var stride=root.AddComponent<CharacterStride>();
            stride.pelvis=b[0]; stride.leftArm=b[3]; stride.rightArm=b[4]; stride.leftThigh=b[5]; stride.rightThigh=b[6]; stride.leftShin=b[7]; stride.rightShin=b[8];
            if(kind!=6)
            {
                var collider=root.AddComponent<CapsuleCollider>();
                collider.radius=.23f; collider.height=1.8f; collider.center=Vector3.up*.9f;
            }
            return root;
        }
    }
}
