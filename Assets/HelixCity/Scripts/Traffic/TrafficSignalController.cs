using UnityEngine;

namespace HelixCity
{
    public sealed class TrafficSignalController : MonoBehaviour
    {
        public bool northSouth;
        public Renderer redLamp;
        public Renderer amberLamp;
        public Renderer greenLamp;

        MaterialPropertyBlock redBlock;
        MaterialPropertyBlock amberBlock;
        MaterialPropertyBlock greenBlock;
        float lastPhase = -1;

        void Awake()
        {
            redBlock = new MaterialPropertyBlock();
            amberBlock = new MaterialPropertyBlock();
            greenBlock = new MaterialPropertyBlock();
        }

        static float Phase => Time.time % 24f;

        public static bool Green(bool northSouth)
        {
            float phase = Phase;
            return northSouth ? phase < 10f : phase >= 14f && phase < 22f;
        }

        static bool Amber(bool northSouth)
        {
            float phase = Phase;
            return northSouth ? phase >= 10f && phase < 12f : phase >= 22f;
        }

        void LateUpdate()
        {
            float phase = Phase;
            if (Mathf.Floor(phase * 2f) == Mathf.Floor(lastPhase * 2f)) return;
            lastPhase = phase;

            SetLamp(redLamp, redBlock, !Green(northSouth) && !Amber(northSouth), new Color(.95f, .08f, .035f));
            SetLamp(amberLamp, amberBlock, Amber(northSouth), new Color(1f, .49f, .035f));
            SetLamp(greenLamp, greenBlock, Green(northSouth), new Color(.11f, .88f, .21f));
        }

        static void SetLamp(Renderer lamp, MaterialPropertyBlock block, bool active, Color color)
        {
            if (!lamp) return;
            block.Clear();
            block.SetColor("_BaseColor", active ? color : color * .055f);
            block.SetColor("_EmissionColor", active ? color * .7f : Color.black);
            lamp.SetPropertyBlock(block);
        }
    }
}
