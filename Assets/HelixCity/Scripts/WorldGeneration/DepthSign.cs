using System.Collections.Generic;
using UnityEngine;

namespace HelixCity
{
    [RequireComponent(typeof(TextMesh))]
    public sealed class DepthSign : MonoBehaviour
    {
        sealed class SharedFont
        {
            public Material material;
            public int instances;
        }

        static readonly Dictionary<Font, SharedFont> Fonts = new();
        Font font;

        void OnEnable()
        {
            var label = GetComponent<TextMesh>();
            var shader = Resources.Load<Shader>("DepthSign");
            if (!label.font || !shader) return;
            font = label.font;
            if (!Fonts.TryGetValue(font, out var shared))
            {
                shared = new SharedFont { material = new Material(shader) { name = "Depth-tested " + font.name } };
                Fonts.Add(font, shared);
                if (Fonts.Count == 1) Font.textureRebuilt += RefreshAtlas;
                RefreshAtlas(font);
            }
            shared.instances++;
            GetComponent<MeshRenderer>().sharedMaterial = shared.material;
        }

        static void RefreshAtlas(Font changed)
        {
            if (Fonts.TryGetValue(changed, out var shared))
                shared.material.mainTexture = changed.material.mainTexture;
        }

        void OnDisable()
        {
            if (!font || !Fonts.TryGetValue(font, out var shared)) return;
            if (--shared.instances == 0)
            {
                Fonts.Remove(font);
                Destroy(shared.material);
                if (Fonts.Count == 0) Font.textureRebuilt -= RefreshAtlas;
            }
            font = null;
        }
    }
}
