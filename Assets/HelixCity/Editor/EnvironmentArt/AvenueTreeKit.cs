using UnityEditor;
using UnityEngine;

namespace HelixCity.EditorArt
{
    internal sealed class AvenueTreeKit
    {
        readonly Mesh[,] meshes = new Mesh[3, 3];
        readonly Material[] materials;

        public AvenueTreeKit(Material bark)
        {
            materials = new[] { bark, LeafMaterial() };
            for (int variant = 0; variant < 3; variant++)
                for (int lod = 0; lod < 3; lod++)
                    meshes[variant, lod] = Generate(variant, lod);
        }

        public void Place(Transform parent, Vector3 position, int variant, float scale, float yaw)
        {
            var root = new GameObject("Avenue tree " + (variant + 1));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            root.transform.localScale = Vector3.one * scale;
            var trunk = root.AddComponent<CapsuleCollider>();
            trunk.center = new Vector3(0, 1.5f, 0);
            trunk.radius = .145f;
            trunk.height = 3;
            var levels = new LOD[3];
            for (int i = 0; i < levels.Length; i++)
            {
                var renderer = EnvironmentMesh.Instance(root.transform, meshes[variant, i], Vector3.zero, materials);
                if (i > 0) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                levels[i] = new LOD(i == 0 ? .15f : i == 1 ? .045f : .009f, new Renderer[] { renderer });
            }
            var lod = root.AddComponent<LODGroup>();
            lod.SetLODs(levels);
            lod.RecalculateBounds();
        }

        static Mesh Generate(int variant, int lod)
        {
            var mesh = new EnvironmentMesh(2);
            var structure = new System.Random(6703 + variant * 117);
            Vector3 lean = new Vector3(.31f - variant * .23f, 0, .13f);
            float height = 4.45f + .31f * variant;
            var fork = lean * .4f + Vector3.up * 2.2f;
            var top = lean + Vector3.up * height;
            int sides = lod == 0 ? 9 : 5;
            mesh.Branch(0, Vector3.zero, fork, .17f, .098f, sides);
            mesh.Branch(0, fork, top, .098f, .021f, sides);

            for (int branch = 0; branch < 9; branch++)
            {
                float angle = branch * 2.39996f + variant;
                float rise = branch / 8f;
                var start = Vector3.Lerp(fork, top, rise * .83f);
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float reach = Mathf.Lerp(1.65f, .68f, rise) * Range(structure, .8f, 1.18f);
                var bend = start + radial * reach * .52f + Vector3.up * .37f;
                var end = start + radial * reach + Vector3.up * Range(structure, .52f, .88f);
                mesh.Branch(0, start, bend, Mathf.Lerp(.073f,.028f,rise), .036f, sides);
                mesh.Branch(0, bend, end, .036f, .008f, sides);
                for (int twig = -1; twig <= 1; twig++)
                {
                    var tip = end + Vector3.Cross(radial, Vector3.up) * (twig * .5f)
                        + Vector3.up * (.45f + .17f * Mathf.Abs(twig));
                    if (lod < 2) mesh.Branch(0, Vector3.Lerp(bend, end, .42f), tip, .020f, .006f, 4);
                    var leaves = new System.Random(variation(variant,branch,twig));
                    int count = lod == 0 ? 36 : lod == 1 ? 10 : 3;
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 offset = new Vector3(Range(leaves,-1,1), Range(leaves,-1,1), Range(leaves,-1,1));
                        if (offset.sqrMagnitude > 1) offset.Normalize();
                        float span = Range(leaves,.19f,.37f) * (lod == 0 ? 1 : lod == 1 ? 1.45f : 2.2f);
                        Leaf(mesh, tip + offset * (.62f + .1f * variant), Range(leaves,0,6.28f), span);
                    }
                }
            }
            return mesh.Save($"Avenue tree {variant + 1} LOD{lod}");

            static int variation(int tree, int branch, int twig) => 80091 + 103 * tree + 37 * branch + 7 * twig;
        }

        static float Range(System.Random random, float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());

        static void Leaf(EnvironmentMesh mesh, Vector3 anchor, float angle, float length)
        {
            var direction = new Vector3(Mathf.Cos(angle), .38f * Mathf.Sin(angle * 3), Mathf.Sin(angle));
            var across = Vector3.Cross(direction, new Vector3(.57f,1,.32f)).normalized * (length * .38f);
            var mid = anchor + direction * (.47f * length);
            var tip = anchor + direction * length + Vector3.up * (.14f * length);
            var points = new[] { anchor, mid + across, tip, mid - across };
            var uv = new[] { new Vector2(.5f,0), new Vector2(1,.46f), new Vector2(.5f,1), new Vector2(0,.46f) };
            mesh.Face(1, Vector3.up, points, uv);
        }

        static Material LeafMaterial()
        {
            System.IO.Directory.CreateDirectory(EnvironmentMesh.Folder);
            string texturePath = $"{EnvironmentMesh.Folder}/Avenue leaf.png";
            if (!System.IO.File.Exists(texturePath))
            {
                var texture = new Texture2D(256, 256, TextureFormat.RGB24, false);
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        float edge = Mathf.Abs(x - 127.5f) / 128;
                        float vein = 1 - Mathf.SmoothStep(0, 1, Mathf.Min(edge * 12, Mathf.Abs(Mathf.Sin(y * .16f - edge * 8))));
                        float variation = .5f + .25f * Mathf.Sin(x * .128f + y * .02f) + .18f * Mathf.Cos(y * .37f);
                        texture.SetPixel(x, y, Color.Lerp(new Color(.16f,.25f,.068f), new Color(.42f,.52f,.19f),
                            .17f + .44f * variation + .24f * vein));
                    }
                System.IO.File.WriteAllBytes(texturePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            }
            string path = $"{EnvironmentMesh.Folder}/Avenue foliage.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            material.SetFloat("_Smoothness", .14f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
