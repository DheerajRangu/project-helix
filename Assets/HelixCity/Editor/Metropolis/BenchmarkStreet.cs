using HelixCity;
using UnityEngine;

namespace HelixCity.EditorArt
{
    internal static class BenchmarkStreet
    {
        public static void Place(Transform world,Material metal,Material stone,Material wood,Material paint)
        {
            var root=new GameObject("Switchback commercial avenue").transform;
            root.SetParent(world,false);
            var furnishings=new EnvironmentMesh(4);
            for(int side=-1;side<=1;side+=2)
            {
                float z=-60+side*11.2f;
                foreach(float x in new[]{-153f,-124f,-91f,92f,125f,153f})
                {
                    var foot=new Vector3(x,.2f,z);
                    var top=foot+Vector3.up*5;
                    furnishings.Branch(0,foot,foot+Vector3.up*.52f,.15f,.095f,8);
                    furnishings.Branch(0,foot+Vector3.up*.5f,top,.072f,.046f,8);
                    var tip=top+Vector3.forward*(-side*1.45f)+Vector3.up*.19f;
                    furnishings.Branch(0,top,tip,.053f,.045f,8);
                    furnishings.FrameBar(3,tip.x,tip.y-.035f,.37f,.10f,tip.z-.23f,tip.z+.23f);
                    if(side==1 && (x==-124 || x==125))
                    {
                        var light=new GameObject("Avenue production streetlight").AddComponent<Light>();
                        light.transform.SetParent(root,false);
                        light.transform.localPosition=tip-Vector3.up*.09f;
                        light.transform.localRotation=Quaternion.Euler(90,0,0);
                        light.type=LightType.Spot;light.range=18;light.spotAngle=102;
                        light.color=new Color(1,.74f,.45f);light.shadows=LightShadows.None;
                        light.intensity=0;
                    }
                }
                foreach(float x in new[]{-140f,-107f,108f,140f})
                {
                    furnishings.FrameBar(0,x,.55f,.22f,.73f,z-.17f,z+.17f);
                    furnishings.FrameBar(2,x,.68f,1.70f,.10f,z-.32f,z+.32f);
                    furnishings.FrameBar(2,x,.98f,1.70f,.24f,z+side*.31f-.045f,z+side*.31f+.045f);
                    furnishings.FrameBar(0,x+1.82f,.55f,.47f,.72f,z-.2f,z+.2f);
                    furnishings.FrameBar(1,x+1.82f,.925f,.51f,.085f,z-.24f,z+.24f);
                }
            }
            foreach(float x in new[]{-113f,116f})
            {
                const float z=-48.38f;
                for(int side=-1;side<=1;side+=2)
                    furnishings.Branch(0,new Vector3(x+side*2.15f,.2f,z),new Vector3(x+side*2.15f,2.88f,z),.076f,.076f,8);
                furnishings.FrameBar(0,x,2.84f,4.7f,.135f,z-.79f,z+.89f);
                furnishings.FrameBar(3,x,2.63f,4.48f,.235f,z-.80f,z-.72f);
                furnishings.FrameBar(2,x,1.31f,2.78f,1.92f,z+.51f,z+.58f);
                furnishings.FrameBar(1,x,.67f,2.48f,.10f,z-.15f,z+.54f);
            }
            EnvironmentMesh.Instance(root,furnishings.Save("Avenue furniture and shelters",MetroLandscape.Folder),
                Vector3.zero,metal,stone,wood,paint);
        }
    }
}
