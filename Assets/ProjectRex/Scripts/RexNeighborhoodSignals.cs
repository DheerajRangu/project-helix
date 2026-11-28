using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectRex
{
    public sealed class RexNeighborhoodSignals : MonoBehaviour
    {
        const float Junction = -466;
        readonly Transform[] lenses = new Transform[6];
        readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
        static readonly Color[] Colors = {new Color(.98f,.12f,.04f),new Color(1,.65f,.09f),new Color(.12f,.85f,.28f)};
        Material lamp;
        int current = -1;

        static int Phase => (int)Mathf.Repeat(Time.time,30) switch { <18 => 2, <21 => 1, _ => 0 };

        public static bool IsRed => Phase==0;

        public static float AvenueSpeed(Vector2 position, Vector2 heading, float speed)
        {
            if (Phase != 0 || Mathf.Abs(position.x-960)>6.4f || Mathf.Abs(heading.y)<.92f) return speed;
            float stopLine=Junction-Mathf.Sign(heading.y)*10f;
            float ahead=(stopLine-position.y)*Mathf.Sign(heading.y);
            return ahead>=0 && ahead<11 ? Mathf.Min(speed,ahead*.85f) : speed;
        }

        public void Initialize(Material signMaterial)
        {
            lamp = new Material(signMaterial) {name="Rudrapur signal lenses", mainTexture=Texture2D.whiteTexture};
            for (int face=0;face<2;face++)
                for (int color=0;color<3;color++)
                {
                    var lens=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    lens.name="Avenue signal lens";
                    lens.transform.SetParent(transform,false);
                    lens.transform.position=new Vector3(face==0?951.58f:968.49f,8.098f-color*.250f,face==0?-466.014f:-465.586f);
                    lens.transform.localScale=new Vector3(.228f,.217f,.046f);
                    Destroy(lens.GetComponent<Collider>());
                    var renderer=lens.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial=lamp;
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                    lenses[face*3+color]=lens.transform;
                }
        }

        void Update()
        {
            int phase=Phase;
            if (current==phase) return;

            current=phase;
            for (int i=0;i<lenses.Length;i++)
            {
                var renderer=lenses[i].GetComponent<MeshRenderer>();
                int color=i%3;
                tint.SetColor("_BaseColor",color==phase ? Colors[color] : Colors[color]*.12f);
                renderer.SetPropertyBlock(tint);
            }
        }

        void OnDestroy()
        {
            if (lamp) Destroy(lamp);
        }
    }
}
