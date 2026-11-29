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
    ///   2. builds the v0.1 playground scene and opens it.
    /// After that it does nothing. Re-run manually from the Tangled menu if needed.
    /// </summary>
    [InitializeOnLoad]
    public static class TangledProjectBootstrap
    {
        private const string SettingsDir = "Assets/Tangled/Settings";
        private const string PipelinePath = SettingsDir + "/Tangled_URP.asset";
        private const string RendererPath = SettingsDir + "/Tangled_URP_Renderer.asset";
        private const string DoneKey = "Tangled.Bootstrap.v01.Done";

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

            bool sceneExists = File.Exists(PlaygroundSceneBuilder.ScenePath);
            if (GraphicsSettings.defaultRenderPipeline != null && sceneExists) return;
            if (SessionState.GetBool(DoneKey, false)) return;
            SessionState.SetBool(DoneKey, true);

            SetupUrp();
            if (!sceneExists)
            {
                PlaygroundSceneBuilder.BuildSilently();
            }
            else if (EditorSceneManager.GetActiveScene().path != PlaygroundSceneBuilder.ScenePath)
            {
                EditorSceneManager.OpenScene(PlaygroundSceneBuilder.ScenePath);
            }
            Debug.Log("[Tangled] First-time setup finished. Press Play to try the v0.1 playground.");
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
                pipeline.shadowDistance = 40f;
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
