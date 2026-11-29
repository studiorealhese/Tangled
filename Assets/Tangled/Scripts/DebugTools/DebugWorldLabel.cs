using UnityEngine;

namespace Tangled.DebugTools
{
    /// <summary>Draws a small developer label above an object in Play mode (placeholder signage).</summary>
    public class DebugWorldLabel : MonoBehaviour
    {
        [SerializeField] private string text = "Label";
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.2f, 0f);

        private GUIStyle _style;

        public string Text { get => text; set => text = value; }

        private void OnGUI()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(transform.position + offset);
            if (sp.z <= 0f) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
                _style.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
            }
            GUI.Label(new Rect(sp.x - 100, Screen.height - sp.y - 10, 200, 20), text, _style);
        }
    }
}
