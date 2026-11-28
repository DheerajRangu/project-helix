using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectRex
{
    internal static class RexEditor
    {
        internal const string Scene = "Assets/ProjectRex/Scenes/Rudrapur.unity";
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

        [MenuItem("Project REX/Build Rudrapur Android development APK")]
        public static void BuildAndroid()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Install the official Android Build Support, SDK, NDK and OpenJDK modules.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                (Application.isBatchMode ||
                 !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android)))
                throw new InvalidOperationException("Open this Editor with -buildTarget Android before building Rudrapur.");
            RexPhase4Assets.BakeAndValidate();
            Directory.CreateDirectory("Builds/ProjectRex");
            var named=NamedBuildTarget.Android;
            string identifier=PlayerSettings.GetApplicationIdentifier(named);
            string product=PlayerSettings.productName;
            var scripting=PlayerSettings.GetScriptingBackend(named);
            var architecture=PlayerSettings.Android.targetArchitectures;
            bool bundle=EditorUserBuildSettings.buildAppBundle;
            bool timings=PlayerSettings.enableFrameTimingStats;
            try
            {
                PlayerSettings.productName="PROJECT REX";
                PlayerSettings.SetApplicationIdentifier(named,"com.projectrex.rudrapur");
                PlayerSettings.SetScriptingBackend(named,ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
                PlayerSettings.enableFrameTimingStats=true;
                EditorUserBuildSettings.buildAppBundle=false;
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes=new[] {Scene},
                    target=BuildTarget.Android,
                    locationPathName="Builds/ProjectRex/Rudrapur-Phase4-Development.apk",
                    options=BuildOptions.Development | BuildOptions.CompressWithLz4
                });
                if (report.summary.result!=BuildResult.Succeeded)
                    throw new InvalidOperationException($"Rudrapur Android build {report.summary.result} with {report.summary.totalErrors} errors.");
                Debug.Log($"Rudrapur Android development build completed at {report.summary.outputPath}.");
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(named,identifier);
                PlayerSettings.productName=product;
                PlayerSettings.SetScriptingBackend(named,scripting);
                PlayerSettings.Android.targetArchitectures=architecture;
                PlayerSettings.enableFrameTimingStats=timings;
                EditorUserBuildSettings.buildAppBundle=bundle;
            }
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
