using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FirefighterVR.EditorTools
{
    public static class GreyboxBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Main_Firefighter_Training.unity";

        [MenuItem("Last Dispatch/Открыть игровую сцену")]
        public static void OpenGame()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Last Dispatch/Собрать Windows x64")]
        public static void BuildWindows()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(args, "-dispatchOutput");
            string directory = outputIndex >= 0 && outputIndex + 1 < args.Length
                ? args[outputIndex + 1] : "../LastDispatch_Windows";
            Directory.CreateDirectory(directory);
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(directory, "LastDispatch.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build: " + result.summary.result);
            Debug.Log("Last Dispatch build completed: " + result.summary.outputPath);
        }
    }
}
