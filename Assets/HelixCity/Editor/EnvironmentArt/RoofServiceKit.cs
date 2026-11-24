using System.Collections.Generic;
using UnityEngine;

namespace HelixCity.EditorArt
{
    internal sealed class RoofServiceKit
    {
        readonly Mesh unit;
        readonly Material metal, dark;

        public RoofServiceKit(Material metal, Material dark)
        {
            this.metal = metal;
            this.dark = dark;
            var mesh = new EnvironmentMesh(2);
            mesh.FrameBar(0, 0,.60f,2.77f,1.05f,-.65f,.67f);
            mesh.FrameBar(1, 0,.13f,2.66f,.24f,-.64f,.62f);
            mesh.FrameBar(0, 0,1.18f,2.88f,.15f,-.69f,.70f);
            for (int grille = -1; grille <= 1; grille += 2)
            {
                mesh.FrameBar(1, grille * .68f,.64f,1.14f,.75f,-.69f,-.63f);
                for (int fin = 0; fin < 8; fin++)
                    mesh.FrameBar(0, grille * .68f,.34f + fin * .08f,1.04f,.025f,-.712f,-.67f);
                var fan = new Vector3(grille * .64f,1.25f,0);
                mesh.Branch(1, fan, fan + Vector3.up * .06f,.41f,.41f,16);
                for (int blade = 0; blade < 4; blade++)
                {
                    float a = blade * Mathf.PI * .5f;
                    var radial = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var tangent = Vector3.Cross(Vector3.up,radial);
                    mesh.Face(0, Vector3.up, fan + Vector3.up*.07f,
                        fan + radial*.35f + tangent*.08f + Vector3.up*.07f,
                        fan + radial*.29f - tangent*.105f + Vector3.up*.07f);
                }
            }
            var pipeStart = new Vector3(1.39f,.49f,.29f);
            var elbow = new Vector3(1.82f,.49f,.29f);
            mesh.Branch(0,pipeStart,elbow,.10f,.10f,10);
            mesh.Branch(0,elbow,elbow + Vector3.down*.49f,.10f,.10f,10);
            unit = mesh.Save("Roof twin-fan condenser");
        }

        public void Place(GameObject building, Vector3 position)
        {
            var renderer = EnvironmentMesh.Instance(building.transform, unit, position, metal, dark);
            var collider = renderer.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0,.60f,0);
            collider.size = new Vector3(2.77f,1.20f,1.32f);
            var lod = building.GetComponent<LODGroup>();
            var levels = lod.GetLODs();
            var nearby = new List<Renderer>(levels[0].renderers) { renderer };
            levels[0].renderers = nearby.ToArray();
            lod.SetLODs(levels);
            lod.RecalculateBounds();
        }
    }
}
