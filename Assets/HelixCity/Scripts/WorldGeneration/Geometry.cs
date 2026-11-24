using UnityEngine;
namespace HelixCity
{
    public static class Geometry
    {
        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collision = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collision) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        public static void Label(string text, Transform parent, Vector3 pos, float size, Color color)
        {
            var go = new GameObject(text); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var tm = go.AddComponent<TextMesh>(); tm.text = text; tm.characterSize = size; tm.fontSize = 64;
            tm.anchor = TextAnchor.MiddleCenter; tm.color = color;
        }
    }
}
