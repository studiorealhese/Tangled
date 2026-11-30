using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Tangled.EditorTools
{
    /// <summary>
    /// Sets the Game view to a fixed 1920x1080 (16:9) resolution, the reference composition for Tangled.
    /// Unity has no public API for this, so it uses reflection and fails quietly (with a hint) if
    /// a future Unity version changes the internals. You can always pick 1920x1080 in the Game view's
    /// resolution dropdown by hand.
    /// </summary>
    public static class GameViewResolution
    {
        private const int Width = 1920, Height = 1080;
        private const string Label = "Tangled 1920x1080";

        [MenuItem("Tangled/Set Game View to 1920x1080 (16:9)")]
        public static void SetTo1080p()
        {
            try
            {
                Assembly editor = typeof(Editor).Assembly;
                Type sizesType = editor.GetType("UnityEditor.GameViewSizes");
                Type sizeType = editor.GetType("UnityEditor.GameViewSize");
                Type sizeKind = editor.GetType("UnityEditor.GameViewSizeType");
                Type gameViewType = editor.GetType("UnityEditor.GameView");
                if (sizesType == null || sizeType == null || sizeKind == null || gameViewType == null)
                    throw new Exception("Game view types not found");

                Type singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                object instance = singleton.GetProperty("instance").GetValue(null);
                object group = sizesType.GetProperty("currentGroup").GetValue(instance);
                Type groupType = group.GetType();

                int count = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
                int index = -1;
                for (int i = 0; i < count; i++)
                {
                    object size = groupType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                    int w = (int)sizeType.GetProperty("width").GetValue(size);
                    int h = (int)sizeType.GetProperty("height").GetValue(size);
                    string kind = sizeType.GetProperty("sizeType").GetValue(size).ToString();
                    if (w == Width && h == Height && kind == "FixedResolution") { index = i; break; }
                }

                if (index < 0)
                {
                    object fixedKind = Enum.Parse(sizeKind, "FixedResolution");
                    object newSize = Activator.CreateInstance(sizeType, fixedKind, Width, Height, Label);
                    groupType.GetMethod("AddCustomSize").Invoke(group, new[] { newSize });
                    index = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null) - 1;
                }

                EditorWindow gameView = EditorWindow.GetWindow(gameViewType, false, null, false);
                PropertyInfo selected = gameViewType.GetProperty("selectedSizeIndex",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                selected.SetValue(gameView, index);
                gameView.Repaint();
                Debug.Log("[Tangled] Game view set to 1920x1080 (16:9).");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Tangled] Couldn't set the Game view resolution automatically (" + e.Message +
                                 "). Pick 1920x1080 from the Game view's resolution dropdown instead.");
            }
        }
    }
}
