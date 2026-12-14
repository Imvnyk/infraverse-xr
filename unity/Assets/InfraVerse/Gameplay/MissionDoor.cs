using System;
using UnityEngine;

namespace InfraVerseXR.Gameplay
{
    // Porte coulissante entre la salle de la mission 1 et celle de la mission 2.
    // Verrouillée (voyant rouge) tant que la mission 1 n'est pas réussie ; ensuite [E] l'ouvre.
    public class MissionDoor : MonoBehaviour
    {
        public Transform? leftPanel, rightPanel;
        public Renderer? statusLight;
        public Light? statusLamp;
        public TextMesh? label;
        public Transform? player;
        public float slide = 1.25f;
        public float interactRange = 3.6f;

        public bool IsUnlocked { get; private set; }
        public bool IsOpen { get; private set; }
        public bool PlayerNear => player != null && Vector3.Distance(Flat(player.position), Flat(transform.position)) < interactRange;

        public event Action? Opened;

        private Vector3 leftClosed, rightClosed;
        private float openAmount;
        private MaterialPropertyBlock? block;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            if (leftPanel != null) leftClosed = leftPanel.localPosition;
            if (rightPanel != null) rightClosed = rightPanel.localPosition;
            SetLabel("MISSION 2 · CYBERSÉCURITÉ\nACCÈS VERROUILLÉ");
        }

        public void Unlock()
        {
            IsUnlocked = true;
            SetLabel("MISSION 2 · CYBERSÉCURITÉ\n[E] Ouvrir la porte");
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            SetLabel("MISSION 2 · CYBERSÉCURITÉ");
            Opened?.Invoke();
        }

        private void Update()
        {
            if (IsUnlocked && !IsOpen && PlayerNear && GameInput.Pressed(GameKey.Use)) Open();

            openAmount = Mathf.MoveTowards(openAmount, IsOpen ? 1f : 0f, Time.deltaTime / 1.1f);
            float e = Mathf.SmoothStep(0f, 1f, openAmount);
            if (leftPanel != null) leftPanel.localPosition = leftClosed + Vector3.left * slide * e;
            if (rightPanel != null) rightPanel.localPosition = rightClosed + Vector3.right * slide * e;

            Color c = !IsUnlocked ? new Color(1f, 0.1f, 0.05f) : new Color(0.1f, 1f, 0.35f);
            float k = !IsUnlocked ? 0.55f + 0.45f * Mathf.Sin(Time.time * 2f) : (IsOpen ? 1f : 0.6f + 0.4f * Mathf.Sin(Time.time * 5f));
            if (statusLight != null)
            {
                if (block == null) block = new MaterialPropertyBlock();
                statusLight.GetPropertyBlock(block);
                block.SetColor(ColorId, c);
                block.SetColor(EmissionId, c * 2f * k);
                statusLight.SetPropertyBlock(block);
            }
            if (statusLamp != null)
            {
                statusLamp.color = c;
                statusLamp.intensity = 1.4f * k;
            }
        }

        private void SetLabel(string text)
        {
            if (label != null) label.text = text;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
