using System.Collections.Generic;
using UnityEngine;

namespace HelixCity.EditorArt
{
    // Meshes are baked once in the Editor. A vertex's alpha stores specular strength.
    internal sealed class StreetMesh
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        public int bone;

        public static Color32 Paint(string hex, byte gloss = 0)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            Color32 paint = c;
            paint.a = gloss;
            return paint;
        }

        void Face(Vector3[] points, Vector3 outward, Color32 color)
        {
            int start = vertices.Count;
            for (int i=0; i<points.Length; i++)
            {
                vertices.Add(points[i]);
                colors.Add(color);
                weights.Add(new BoneWeight { boneIndex0=bone, weight0=1 });
            }
            bool reverse=Vector3.Dot(Vector3.Cross(points[1]-points[0],points[2]-points[0]),outward)<0;
            for (int i=1; i<points.Length-1; i++)
            {
                indices.Add(start);
                indices.Add(start+(reverse?i+1:i));
                indices.Add(start+(reverse?i:i+1));
            }
        }

        public void Skin(Vector3[][] rings, Color32 color)
        {
            Vector3 center=Vector3.zero;
            foreach (var ring in rings) foreach (var v in ring) center+=v;
            center/=rings.Length*rings[0].Length;
            for(int j=0;j<rings.Length-1;j++)
            {
                for(int i=0;i<rings[j].Length;i++)
                {
                    int k=(i+1)%rings[j].Length;
                    var quad=new[]{rings[j][i],rings[j][k],rings[j+1][k],rings[j+1][i]};
                    // Segment-relative centre keeps outward normals correct on sloped glass and shoulders.
                    Vector3 middle=Vector3.zero;
                    foreach(var v in rings[j]) middle+=v;
                    foreach(var v in rings[j+1]) middle+=v;
                    middle/=2*rings[j].Length;
                    Face(quad,(quad[0]+quad[1]+quad[2]+quad[3])*.25f-middle,color);
                }
            }
            for(int j=0;j<rings.Length;j+=rings.Length-1)
            {
                Vector3 middle=Vector3.zero;
                foreach(var v in rings[j]) middle+=v;
                Face(rings[j],middle/rings[j].Length-center,color);
            }
        }

        public void Box(Vector3 center, Vector3 size, Color32 color)
        {
            var lo=Cross(center.z-size.z/2,center.y-size.y/2,center.y+size.y/2,size.x,size.x);
            var hi=Cross(center.z+size.z/2,center.y-size.y/2,center.y+size.y/2,size.x,size.x);
            for(int i=0;i<4;i++) { lo[i].x+=center.x; hi[i].x+=center.x; }
            Skin(new[]{lo,hi},color);
        }

        // Four-point transverse sections are lofted into the hull, bonnet and greenhouse.
        public static Vector3[] Cross(float z,float bottom,float top,float beam,float topBeam) => new[]{
            new Vector3(-beam/2,bottom,z),new Vector3(beam/2,bottom,z),
            new Vector3(topBeam/2,top,z),new Vector3(-topBeam/2,top,z)};

        public void Oval(Vector3 center, Color32 tint, params Vector4[] levels)
        {
            var rings=new Vector3[levels.Length][];
            for(int j=0;j<levels.Length;j++)
            {
                Vector4 level=levels[j]; // height above origin, x radius, z radius, forward offset
                rings[j]=new Vector3[10];
                for(int i=0;i<10;i++)
                {
                    float angle=2*Mathf.PI*i/10;
                    rings[j][i]=center+new Vector3(Mathf.Cos(angle)*level.y,level.x,level.w+Mathf.Sin(angle)*level.z);
                }
            }
            Skin(rings,tint);
        }

        public void Wheel(Vector3 center,float radius,float width,Color32 tire,Color32 rim)
        {
            var rings=new Vector3[4][];
            for(int j=0;j<4;j++)
            {
                rings[j]=new Vector3[14];
                for(int i=0;i<14;i++)
                {
                    float angle=i*2*Mathf.PI/14;
                    float r=(j==0 || j==3) ? radius*.88f : radius;
                    float x=(j==0 ? -.5f : j==1 ? -.32f : j==2 ? .32f : .5f)*width;
                    rings[j][i]=center+new Vector3(x,Mathf.Cos(angle)*r,Mathf.Sin(angle)*r);
                }
            }
            Skin(rings,tire);
            int side=center.x<0 ? -1 : 1;
            var hub=new Vector3[10];
            var hubCenter=center+Vector3.right*(side*(width*.5f+.004f));
            for(int i=0;i<hub.Length;i++) { float a=i*2*Mathf.PI/hub.Length; hub[i]=hubCenter+new Vector3(0,Mathf.Cos(a),Mathf.Sin(a))*radius*.58f; }
            Face(hub,Vector3.right*side,rim);
        }

        public Mesh Bake(string name,Matrix4x4[] bindPoses=null)
        {
            var mesh=new Mesh { name=name };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            if(bindPoses!=null) { mesh.boneWeights=weights.ToArray(); mesh.bindposes=bindPoses; }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
