using UnityEngine;

namespace InfraVerseXR.Gameplay
{
    // Compteur d'images par seconde (F3 pour afficher / masquer).
    // Vert ≥ 50 ips · orange ≥ 30 · rouge en dessous.
    public class PerformanceHUD : MonoBehaviour
    {
        public bool visible = false;
        public KeyCode toggleKey = KeyCode.F3;

        private float smoothed = 60f;
        private GUIStyle? style;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) smoothed = Mathf.Lerp(smoothed, 1f / dt, 0.05f);
        }

        private void OnGUI()
        {
            Event e = Event.current;
            if (e != null && e.type == EventType.KeyDown && e.keyCode == toggleKey)
            {
                visible = !visible;
                e.Use();
            }
            if (!visible) return;

            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = smoothed >= 50f ? new Color(0.4f, 1f, 0.5f) : smoothed >= 30f ? new Color(1f, 0.7f, 0.2f) : new Color(1f, 0.3f, 0.3f);
            var r = new Rect(Screen.width / 2f - 80f, 6f, 160f, 28f);
            GUI.Box(r, GUIContent.none);
            GUI.Label(r, $"{smoothed:F0} ips  ({1000f / Mathf.Max(smoothed, 1f):F1} ms)", style);
        }
    }
}
