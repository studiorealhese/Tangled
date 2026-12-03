using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tangled.EditorTools
{
    /// <summary>
    /// Runs automatically when the project is opened. The first time only, it:
    ///   1. creates a URP pipeline asset and assigns it (so URP materials render correctly),
    ///   2. builds the v0.1 playground scene (and rebuilds it when its layout version changes),
    ///   3. builds the Forest_01 scene from its layout JSON and opens it (rebuilt when the JSON changes).
    /// After that it does nothing. Re-run manually from the Tangled menu if needed.
    /// </summary>
    [InitializeOnLoad]
    public static class TangledProjectBootstrap
    {
        private const string SettingsDir = "Assets/Tangled/Settings";
        private const string PipelinePath = SettingsDir + "/Tangled_URP.asset";
        private const string RendererPath = SettingsDir + "/Tangled_URP_Renderer.asset";
        private static readonly string DoneKey = "Tangled.Bootstrap.Layout" + PlaygroundSceneBuilder.LayoutVersion + ".Forest" + ForestSceneBuilder.BuilderVersion;

        static TangledProjectBootstrap()
        {
            EditorApplication.delayCall += RunOnce;
        }

        private static void RunOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += RunOnce; // try again when Unity is idle
                return;
            }

            bool pipelineReady = GraphicsSettings.defaultRenderPipeline != null;
            bool layoutCurrent = PlaygroundSceneBuilder.LayoutIsCurrent();
            bool forestCurrent = ForestSceneBuilder.IsCurrent();
            if (pipelineReady && layoutCurrent && forestCurrent)
            {
                OpenForestIfNothingOpen();
                return;
            }
            if (SessionState.GetBool(DoneKey, false)) return;
            SessionState.SetBool(DoneKey, true);

            if (!pipelineReady) SetupUrp();
            // Build the playground the first time, and rebuild it when the generated layout changes.
            if (!layoutCurrent) PlaygroundSceneBuilder.BuildSilently();
            // The forest scene is the current focus: build it last so it is the scene left open.
            if (!forestCurrent || !layoutCurrent) ForestSceneBuilder.BuildSilently();
            Debug.Log("[Tangled] Setup finished. Forest_01 is open: press Play.");
        }

        /// <summary>If the editor starts on an empty "Untitled" scene, open Forest_01 so the current work is on screen.</summary>
        private static void OpenForestIfNothingOpen()
        {
            var active = EditorSceneManager.GetActiveScene();
            bool untitled = string.IsNullOrEmpty(active.path) && !active.isDirty;
            if (untitled && EditorSceneManager.sceneCount == 1 && File.Exists(ForestSceneBuilder.ScenePath))
                EditorSceneManager.OpenScene(ForestSceneBuilder.ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Tangled/Setup URP Pipeline")]
        public static void SetupUrp()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset existing)
            {
                AssignEverywhere(existing);
                return;
            }

            if (!AssetDatabase.IsValidFolder(SettingsDir)) AssetDatabase.CreateFolder("Assets/Tangled", "Settings");

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (rendererData == null)
                {
                    rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rendererData, RendererPath);
                }
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.supportsHDR = true;
                pipeline.msaaSampleCount = 4;
                pipeline.shadowDistance = 80f;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
                AssetDatabase.SaveAssets();
            }

            AssignEverywhere(pipeline);
            Debug.Log($"[Tangled] URP pipeline assigned: {PipelinePath}");
        }

        private static void AssignEverywhere(RenderPipelineAsset pipeline)
        {
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
        }
    }
}
