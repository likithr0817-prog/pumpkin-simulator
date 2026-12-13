using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PumpkinSim.EditorTools
{
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        static readonly string[] Scenes = { "MainMenu", "NormalMode", "RealisticMode" };

        static ProjectSetup() { EditorApplication.delayCall += FirstRun; }

        static void FirstRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists("Assets/Scenes/MainMenu.unity")) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += FirstRun; return; }
            SetUp();
        }

        [MenuItem("Pumpkin Simulator/Set Up Project")]
        public static void SetUp()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var nature = Shader.Find("Pumpkin/Nature");
            var sky = Shader.Find("Skybox/Procedural");
            if (nature == null || sky == null) { Debug.LogError("Shaders not ready. Run Pumpkin Simulator > Set Up Project again."); return; }
            foreach (var d in new[] { "Assets/Resources", "Assets/Scenes", "Assets/Settings" }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.productName = "Pumpkin Simulator";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            // Small 16:9 start size that fits any monitor; Display.Apply() then uses the real monitor size at runtime.
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PumpkinURP.asset");
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, "Assets/Settings/PumpkinRenderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.shadowDistance = 55f;
                pipeline.shadowCascadeCount = 2;
                pipeline.msaaSampleCount = 4;
                AssetDatabase.CreateAsset(pipeline, "Assets/Settings/PumpkinURP.asset");
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current);

            var natureMat = Material("Assets/Resources/Nature.mat", nature);
            natureMat.enableInstancing = true;
            var skyMat = Material("Assets/Resources/Sky.mat", sky);
            skyMat.SetFloat("_AtmosphereThickness", 0.75f);
            skyMat.SetFloat("_Exposure", 1.1f);

            var list = new EditorBuildSettingsScene[Scenes.Length];
            for (int i = 0; i < Scenes.Length; i++)
            {
                string path = "Assets/Scenes/" + Scenes[i] + ".unity";
                if (!File.Exists(path))
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    var cam = new GameObject("Main Camera") { tag = "MainCamera" };
                    cam.AddComponent<Camera>().backgroundColor = Color.black;
                    cam.AddComponent<AudioListener>();
                    // Saved with fog on so builds keep the fog shader variants.
                    RenderSettings.fog = Scenes[i] != "RealisticMode";
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    EditorSceneManager.SaveScene(scene, path);
                }
                list[i] = new EditorBuildSettingsScene(path, true);
            }
            EditorBuildSettings.scenes = list;
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            Debug.Log("Pumpkin Simulator is ready. Press Play.");
        }

        static Material Material(string path, Shader shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            return m;
        }

        [MenuItem("Pumpkin Simulator/Build Windows Game")]
        public static void BuildWindows()
        {
            SetUp();
            var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, "Builds/Windows/PumpkinSimulator.exe",
                                                   BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder("Builds/Windows/PumpkinSimulator.exe");
            else Debug.LogError("Build failed. Check the Console for the first red error.");
        }
    }
}
