using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HelixCity.EditorArt
{
    public sealed class BuildingVisualReplacement : EditorWindow
    {
        GameObject building, nearPrefab, middlePrefab;
        Material variant;
        Vector3 offset;
        float turn, scale = 1;
        string result;

        [MenuItem("Helix/Building Visual Replacement")]
        static void Open() => GetWindow<BuildingVisualReplacement>("Building Visual Replacement");

        void OnGUI()
        {
            building = (GameObject)EditorGUILayout.ObjectField("Building root", building, typeof(GameObject), true);
            nearPrefab = (GameObject)EditorGUILayout.ObjectField("Near visual prefab", nearPrefab, typeof(GameObject), false);
            middlePrefab = (GameObject)EditorGUILayout.ObjectField("Middle visual prefab", middlePrefab, typeof(GameObject), false);
            variant = (Material)EditorGUILayout.ObjectField("Single-material variant", variant, typeof(Material), false);
            offset = EditorGUILayout.Vector3Field("Local foundation offset", offset);
            turn = EditorGUILayout.FloatField("Y rotation", turn);
            scale = EditorGUILayout.FloatField("Uniform scale", scale);
            EditorGUILayout.HelpBox("Match the prefab’s origin to the foundation. A prefab can provide Entrance and Roof markers; each must match the building’s corresponding child marker if present. Keep the original root in its sector and save the scene or prefab variant.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!building || !nearPrefab || EditorApplication.isPlaying))
                if (GUILayout.Button("Apply to building")) Apply();
            if (!string.IsNullOrEmpty(result)) EditorGUILayout.HelpBox(result, MessageType.Info);
        }

        void Apply()
        {
            var group = building.GetComponent<LODGroup>();
            if (!group || !building.scene.IsValid() || !float.IsFinite(scale) || scale <= 0)
            {
                result = "Select an instance with a root LOD Group and enter a positive uniform scale.";
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Replace building visuals");
            var levels = group.GetLODs();
            try
            {
                if (building.transform.Find("Replacement visuals"))
                    throw new InvalidOperationException("Undo or revert the current replacement before applying another.");
                var visual = new GameObject("Replacement visuals");
                SceneManager.MoveGameObjectToScene(visual, building.scene);
                Undo.RegisterCreatedObjectUndo(visual, "Replacement visuals");
                Undo.SetTransformParent(visual.transform, building.transform, "Replacement visuals");
                visual.transform.SetLocalPositionAndRotation(offset, Quaternion.Euler(0, turn, 0));
                visual.transform.localScale = Vector3.one * scale;
                var near = CreateVisual(nearPrefab, visual.transform);
                var middle = middlePrefab ? CreateVisual(middlePrefab, visual.transform) : near;
                ValidateFit(building, near, middle);
                Undo.RecordObject(group, "Replace renderer assignments");
                var superseded = levels.Take(levels.Length - 1).SelectMany(l => l.renderers)
                    .Except(levels[levels.Length - 1].renderers)
                    .Where(renderer => renderer).ToArray();
                Undo.RecordObjects(superseded, "Disable superseded visual details");
                foreach (var renderer in superseded) renderer.enabled = false;
                SetVisuals(group, near.GetComponentsInChildren<Renderer>(), middle.GetComponentsInChildren<Renderer>(), false);
                Undo.CollapseUndoOperations(undoGroup);
                result = "Replacement applied. Inspect entrance and roof clearance in Play Mode before adopting the asset.";
            }
            catch (Exception ex)
            {
                Undo.RevertAllDownToGroup(undoGroup);
                group.SetLODs(levels);
                result = ex.Message;
            }
        }

        GameObject CreateVisual(GameObject prefab, Transform parent)
        {
            var instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (!instance) throw new InvalidOperationException("Select a project prefab or imported model.");
            Undo.RegisterCreatedObjectUndo(instance, "Instantiate visual");
            if (instance.GetComponentsInChildren<Component>(true).Any(c =>
                    !(c is Transform || c is MeshFilter || c is MeshRenderer)))
                throw new InvalidOperationException("Use a visual-only prefab containing meshes, renderers, and optional marker transforms.");
            if (variant)
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
                {
                    if (renderer.sharedMaterials.Length != 1)
                        throw new InvalidOperationException("The material override requires single-material meshes.");
                    renderer.sharedMaterial = variant;
                }
            return instance;
        }

        static void ValidateFit(GameObject root, GameObject near, GameObject middle)
        {
            var colliders = root.GetComponentsInChildren<Collider>();
            if (colliders.Length == 0)
                throw new InvalidOperationException("The building has no gameplay collision to preserve.");
            Bounds footprint = colliders[0].bounds;
            foreach (var collider in colliders) footprint.Encapsulate(collider.bounds);

            foreach (var visual in new[] { near, middle }.Distinct())
            {
                var renderers = visual.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0)
                    throw new InvalidOperationException("The prefab has no visible mesh.");
                Bounds bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                if (Vector3.Distance(bounds.min, footprint.min) > 1.25f ||
                    Vector3.Distance(bounds.max, footprint.max) > 1.5f)
                    throw new InvalidOperationException("The render bounds differ from the existing collision envelope. Align the model or choose a better-fitting asset.");
                foreach (string marker in new[] { "Entrance", "Roof" })
                {
                    var target = root.transform.Find(marker);
                    var source = visual.transform.Find(marker);
                    if (target && (!source || Vector3.Distance(source.position, target.position) > .3f ||
                        Quaternion.Angle(source.rotation, target.rotation) > 15))
                        throw new InvalidOperationException($"{marker} markers must align within 0.3 m and 15 degrees.");
                }
            }
        }

        internal static void SetVisuals(LODGroup group, Renderer[] near, Renderer[] middle, bool retainShell, bool hideSouthDisplay = false)
        {
            var original = group.GetLODs();
            if (original.Length < 2)
                throw new InvalidOperationException("The building must have a retained distant LOD.");
            if (hideSouthDisplay)
                foreach (var renderer in original[0].renderers)
                    if (renderer.name == "Display glazing") renderer.enabled = false;
            int retainedLevel = retainShell ? 1 : original.Length - 1;
            var levels = new List<LOD>
            {
                new LOD(original[0].screenRelativeTransitionHeight, retainShell
                    ? original[0].renderers.Where(r => r.enabled).Concat(near).ToArray()
                    : near),
                new LOD(Mathf.Lerp(original[retainedLevel].screenRelativeTransitionHeight,
                        original[0].screenRelativeTransitionHeight, .30f), retainShell
                    ? original[retainedLevel].renderers.Concat(middle).ToArray() : middle)
            };
            levels.AddRange(original.Skip(retainedLevel));
            group.SetLODs(levels.ToArray());
            group.RecalculateBounds();
        }
    }
}
