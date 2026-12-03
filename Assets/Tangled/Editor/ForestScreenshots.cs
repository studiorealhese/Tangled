using System.IO;
using Tangled.CameraSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tangled.EditorTools
{
    /// <summary>
    /// Captures Forest_01 through its fixed camera at 16:9 (1920x1080) and 4:3 (1440x1080) into
    /// &lt;project&gt;/Screenshots. Menu: Tangled > Capture Forest Screenshots.
    /// Batch mode (renders with the GPU, so don't pass -nographics):
    ///   Unity.exe -batchmode -projectPath &lt;path&gt; -executeMethod Tangled.EditorTools.ForestScreenshots.CaptureBatch -logFile log.txt -quit
    /// </summary>
    public static class ForestScreenshots
    {
        [MenuItem("Tangled/Capture Forest Screenshots")]
        public static void Capture() => CaptureInternal();

        public static void CaptureBatch()
        {
            try
            {
                TangledProjectBootstrap.SetupUrp();
                if (!ForestSceneBuilder.IsCurrent()) ForestSceneBuilder.BuildSilently();
                CaptureInternal();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Tangled] Screenshot capture failed: " + e);
                EditorApplication.Exit(1);
            }
        }

        private static void CaptureInternal()
        {
            if (EditorSceneManager.GetActiveScene().path != ForestSceneBuilder.ScenePath)
                EditorSceneManager.OpenScene(ForestSceneBuilder.ScenePath, OpenSceneMode.Single);
            var fixedCam = Object.FindAnyObjectByType<FixedAngleCamera>();
            if (fixedCam == null) { Debug.LogError("[Tangled] No FixedAngleCamera in Forest_01."); return; }
            var cam = fixedCam.GetComponent<Camera>();
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
            Directory.CreateDirectory(dir);
            Shot(cam, fixedCam, 1920, 1080, Path.Combine(dir, "Forest_01_16x9.png"));
            Shot(cam, fixedCam, 1440, 1080, Path.Combine(dir, "Forest_01_4x3.png"));
            Debug.Log($"[Tangled] Screenshots saved to {dir} (camera rotation {cam.transform.eulerAngles}).");
        }

        private static void Shot(Camera cam, FixedAngleCamera fixedCam, int w, int h, string path)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            fixedCam.Apply();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = prev;
            cam.ResetAspect();
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            Debug.Log($"[Tangled] Saved {path} (ortho size {cam.orthographicSize:0.###}).");
        }
    }
}
