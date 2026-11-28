using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectRex
{
    internal static class RexEditor
    {
        const string Scene = "Assets/ProjectRex/Scenes/Rudrapur.unity";
        const string Layout = "Assets/ProjectRex/Data/Rudrapur.json";

        [MenuItem("Project REX/Open Rudrapur")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Scene);
        }

        [MenuItem("Project REX/Validate Rudrapur assets")]
        public static void Validate()
        {
            var layout = RexLayout.Read(AssetDatabase.LoadAssetAtPath<TextAsset>(Layout));
            if (layout.Height(layout.spawn.Position) < 3 || layout.plots.Any(plot => !layout.InSlice(plot.Position)))
                throw new InvalidOperationException("Rudrapur has an invalid Bazaar Ward spawn or plot.");
            if (layout.districts.Any(district => layout.FindRoute(layout.spawn.Position,district.Position).Count == 0))
                throw new InvalidOperationException("A district is unreachable from Bazaar Ward.");
            var scene = SceneManager.GetSceneByPath(Scene);
            bool temporary = !scene.isLoaded;
            if (temporary) scene = EditorSceneManager.OpenScene(Scene,OpenSceneMode.Additive);
            try
            {
                var world = scene.GetRootGameObjects().Select(root => root.GetComponent<RexWorld>()).SingleOrDefault(item => item);
                if (!world || !world.cityData || !world.locomotion || !world.explorerVisual || !world.civilianVisual ||
                    !world.architecture || !world.asphalt || !world.pavement || !world.signs ||
                    !world.water || !world.sky || !world.rain || !world.marketAmbience || !world.coastAmbience)
                    throw new InvalidOperationException("The Rudrapur scene has an unassigned resource.");
                if (world.showcaseLayout) RexPhase2Assets.ValidateScene(world);
                if (world.neighborhoodLayout)
                {
                    using var neighborhood = new RexNeighborhood(world.neighborhoodLayout,world.neighborhoodGeometry,
                        world.neighborhoodFleet,world.showcaseSurfaces,world.neighborhoodSigns);
                }
            }
            finally
            {
                if (temporary) EditorSceneManager.CloseScene(scene,true);
            }
            Debug.Log($"Rudrapur verified {layout.districts.Length} districts, {layout.links.Length} roads and {layout.plots.Length} Bazaar Ward plots.");
        }

        [MenuItem("Project REX/Build macOS development player")]
        public static void BuildMac()
        {
            Validate();
            Directory.CreateDirectory("Builds/ProjectRex");
            string product = PlayerSettings.productName;
            try
            {
                PlayerSettings.productName = "PROJECT REX";
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = BuildTarget.StandaloneOSX,
                    scenes = new[] { Scene },
                    locationPathName = "Builds/ProjectRex/Project REX.app",
                    options = BuildOptions.Development
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"Rudrapur build {report.summary.result} with {report.summary.totalErrors} errors.");
            }
            finally { PlayerSettings.productName = product; }
        }
    }
}
