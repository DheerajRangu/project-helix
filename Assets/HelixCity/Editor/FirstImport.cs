using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class FirstImport
{
    static FirstImport()
    {
        EditorApplication.delayCall += () =>
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode) return;
            if(!File.Exists("Assets/HelixCity/Scenes/Downtown.unity"))
            {
                Debug.Log("HELIX: First import detected. Generating the native Downtown scene and sector assets.");
                CityProjectBuilder.Generate();
            }
        };
    }
}
