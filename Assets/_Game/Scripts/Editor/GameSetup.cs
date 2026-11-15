using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// Makes the game's only scene. The game builds itself from code when a scene loads (Maeda.Game), so the scene
    /// holds just the camera and the 2D global light, taken from the template's sample scene when it is there.
    /// Command line: Unity -batchmode -quit -projectPath . -executeMethod Maeda.EditorTools.GameSetup.CommandLine
    /// </summary>
    public static class GameSetup
    {
        public const string MainScene = "Assets/_Game/Scenes/Main.unity";
        static readonly string[] TemplateScenes = { "Assets/Scenes/SampleScene.unity", "Assets/_Game/Scenes/SampleScene.unity" };

        [MenuItem("Maeda/Create Main Scene", priority = 3)]
        public static void CreateMainScene()
        {
            Directory.CreateDirectory("Assets/_Game/Scenes");
            if (!File.Exists(MainScene))
            {
                string template = null;
                foreach (var t in TemplateScenes) if (File.Exists(t)) { template = t; break; }
                if (template != null) AssetDatabase.CopyAsset(template, MainScene);
                else
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                    EditorSceneManager.SaveScene(scene, MainScene);
                }
                AssetDatabase.Refresh();
            }

            var opened = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 1.95f;
                cam.transform.position = new Vector3(4.22f, 1.95f, -10f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(0x16, 0x50, 0x30, 0xFF);
            }
            EditorSceneManager.MarkSceneDirty(opened);
            EditorSceneManager.SaveScene(opened);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Maeda] Main scene ready: " + MainScene + (cam != null ? " (camera set)" : " (no camera: the game adds one)"));
        }

        public static void CommandLine()
        {
            CreateMainScene();
            ProjectSetup.ApplyProjectSettings();
            EditorApplication.Exit(0);
        }
    }
}
