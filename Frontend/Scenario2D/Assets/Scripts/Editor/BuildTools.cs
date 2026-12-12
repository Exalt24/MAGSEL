using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Magsel.Scenario2D.Editor
{
    // Batch-mode entry points. Usage (see the README):
    //   Unity.exe -batchmode -nographics -quit -projectPath Frontend/Scenario2D -executeMethod Magsel.Scenario2D.Editor.BuildTools.BuildWebGL -logFile build.log
    public static class BuildTools
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        // Creates the one scene: an orthographic camera and the game object. Everything else is built
        // at runtime from the content, so the scene stays tiny and merge-friendly.
        public static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 3.6f;
            camGo.transform.position = new Vector3(0, 0, -10);
            var game = new GameObject("Game");
            game.AddComponent<GameController>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Scene written to " + ScenePath);
        }

        // Fails the batch run when the bundled content has a broken link between story nodes.
        public static void ValidateBundledContent()
        {
            string json = File.ReadAllText("Assets/StreamingAssets/content.json");
            Content c;
            string err;
            if (ContentLoader.TryParse(json, false, out c, out err))
            {
                Debug.Log("Bundled content is valid: " + c.places.Length + " places, " + c.scenarios.Length + " scenarios.");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError("Bundled content is invalid: " + err);
                EditorApplication.Exit(2);
            }
        }

        public static void BuildWebGL()
        {
            if (!File.Exists(ScenePath)) CreateScene();
            PlayerSettings.productName = "MAGSEL City Scenarios";
            PlayerSettings.companyName = "Exalt24";
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            // GitHub Pages cannot send the Content-Encoding header a compressed build needs.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.template = "PROJECT:FillWindow";

            string outDir = "Builds/WebGL";
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("WebGL build " + report.summary.result + ", " + report.summary.totalSize + " bytes, " + report.summary.totalTime);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
