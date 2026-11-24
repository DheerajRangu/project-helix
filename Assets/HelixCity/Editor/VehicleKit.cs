using UnityEngine;
using static HelixCity.EditorArt.StreetMesh;

namespace HelixCity.EditorArt
{
    internal static class VehicleKit
    {
        public static readonly string[] Names = {"Meridian Saloon", "Signal Taxi", "Pioneer SUV", "Quay Service Van", "District Shuttle"};
        static readonly string[] Paints = {"496879","EDB43E","763E3D","D6D5C5","428F93"};
        static readonly float[] Lengths = {4.55f,4.3f,4.7f,5.1f,6.4f};
        static readonly float[] Widths = {1.8f,1.78f,1.94f,2.04f,2.22f};
        static readonly float[] Heights = {1.47f,1.55f,1.77f,2.25f,2.59f};

        public static GameObject Build(int kind,Material material)
        {
            var root=new GameObject(Names[kind]);
            float length=Lengths[kind], w=Widths[kind], h=Heights[kind], half=length*.5f;
            float wheel=kind>=3 ? .4f : .33f;
            float belt=kind==4 ? 1.25f : kind==3 ? 1.03f : .91f;
            bool van=kind>=3;
            var paint=Paint(Paints[kind],100);
            Color32 black=Paint("252A2C"), chrome=Paint("BAC5C6",170), windows=Paint("435D69",210);
            var m=new StreetMesh();
            m.Skin(new[]{Cross(-half,.34f,belt-.11f,w*.9f,w*.90f),
                Cross(-half+.35f,.28f,belt+.015f,w*.94f,w),
                Cross(half-.5f,.28f,belt+.02f,w*.94f,w),Cross(half,.34f,belt-.13f,w*.9f,w*.88f)},paint);
            float back=van ? -half+.12f : kind==2 ? -half+.35f : -half+.82f;
            float front=half-(kind==4 ? .13f : kind==3 ? .50f : 1.05f);
            float rake=van ? .2f : .55f;
            m.Skin(new[]{ Cross(back,belt-.06f,belt+.04f,w*.91f,w*.86f),
                Cross(back+rake,belt-.06f,h-.05f,w*.95f,w*.80f),
                Cross(front-rake,belt-.06f,h-.05f,w*.95f,w*.80f),
                Cross(front,belt-.06f,belt+.04f,w*.91f,w*.89f)},windows);
            m.Box(new Vector3(0,h-.035f,(back+front)/2),new Vector3(w*.81f,.075f,front-back-2*rake+.05f),paint);
            float wheelZ=half*(kind==4 ? .62f : .60f);
            for(int s=-1;s<=1;s+=2)
            {
                foreach(float z in new[]{-wheelZ,wheelZ})
                    m.Wheel(new Vector3(s*(w/2-.085f),wheel,z),wheel,.21f,black,chrome);
                int pillars=kind==4 ? 5 : 1;
                for(int k=1;k<=pillars;k++)
                {
                    float z=Mathf.Lerp(back+rake,front-rake,(float)k/(pillars+1));
                    m.Skin(new[]{Cross(z-.05f,belt,h-.05f,w*.96f,w*.813f),Cross(z+.05f,belt,h-.05f,w*.96f,w*.813f)},black);
                }
                if(kind==3)
                    m.Box(new Vector3(s*w*.437f,(belt+h)/2,back*.53f),new Vector3(w*.09f,h-belt-.06f,(front-back)*.49f),paint);
                m.Box(new Vector3(s*w*.33f,belt-.22f,half+.014f),new Vector3(w*.19f,.12f,.035f),Paint("FFF2C6",120));
                m.Box(new Vector3(s*w*.36f,belt-.2f,-half-.014f),new Vector3(w*.16f,.15f,.035f),Paint("CD3930",75));
                m.Box(new Vector3(s*w*.52f,belt+.15f,front-rake*.55f),new Vector3(.18f,.13f,.23f),paint);
            }
            m.Box(new Vector3(0,belt-.26f,half+.018f),new Vector3(w*.39f,.13f,.03f),black);
            m.Box(new Vector3(0,.42f,-half-.016f),new Vector3(w*.86f,.08f,.05f),chrome);
            m.Box(new Vector3(0,.55f,-half-.018f),new Vector3(.42f,.14f,.04f),Paint("E4DDB8"));
            if(kind==1) m.Box(new Vector3(0,h+.095f,-.1f),new Vector3(.48f,.18f,.25f),Paint("FFF1AB",90));
            if(kind==2)
                foreach(int side in new[]{-1,1}) m.Box(new Vector3(side*w*.33f,h+.065f,-.08f),new Vector3(.07f,.09f,front-back-2*rake),chrome);
            root.AddComponent<MeshFilter>().sharedMesh=PopulationArt.StoreMesh(m.Bake(Names[kind]));
            root.AddComponent<MeshRenderer>().sharedMaterial=material;
            var collider=root.AddComponent<BoxCollider>();
            collider.size=new Vector3(w,h-.22f,length);
            collider.center=Vector3.up*(h+.22f)*.5f;
            return root;
        }
    }
}
