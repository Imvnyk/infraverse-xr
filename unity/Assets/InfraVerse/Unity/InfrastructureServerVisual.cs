using UnityEngine;
using InfraVerseXR.Core;

namespace InfraVerseXR.Unity
{
    public class InfrastructureServerVisual : MonoBehaviour
    {
        [Header("Server configuration")]
        [SerializeField]
        private string serverId = "DB";

        [SerializeField]
        private InfrastructureScenarioBehaviour? scenario = null;

        [SerializeField]
        private Renderer? serverRenderer;

        [Tooltip("Autres pièces colorées comme le serveur (barres d'état, LED…). Facultatif.")]
        [SerializeField]
        private Renderer[] extraRenderers = new Renderer[0];

        [Header("Status colors")]
        [SerializeField]
        private Color runningColor = Color.green;

        [SerializeField]
        private Color degradedColor = Color.yellow;

        [SerializeField]
        private Color offlineColor = Color.red;

        [SerializeField]
        private Color recoveringColor = Color.blue;

        private Material? serverMaterial;

        private readonly System.Collections.Generic.List<Material> extraMaterials =
            new System.Collections.Generic.List<Material>();

        public string ServerId => serverId;

        private void Awake()
        {
            if (serverRenderer == null)
            {
                serverRenderer = GetComponent<Renderer>();
            }

            if (serverRenderer != null)
            {
                serverMaterial = serverRenderer.material;
            }

            foreach (Renderer r in extraRenderers)
            {
                if (r != null)
                {
                    extraMaterials.Add(r.material);
                }
            }
        }

        private void OnEnable()
        {
            if (scenario != null)
            {
                scenario.onStateChanged.AddListener(
                    RefreshVisual
                );
            }
        }

        private void Start()
        {
            RefreshVisual();
        }

        private void OnDisable()
        {
            if (scenario != null)
            {
                scenario.onStateChanged.RemoveListener(
                    RefreshVisual
                );
            }
        }

        public void RefreshVisual()
        {
            if (scenario == null || serverMaterial == null)
                return;

            foreach (ServerNode server in scenario.GetServers())
            {
                if (server.Id == serverId)
                {
                    UpdateColor(server.State);
                    return;
                }
            }
        }

        private void UpdateColor(ServerState state)
        {
            Color color =
                state == ServerState.Running ? runningColor
                : state == ServerState.Degraded ? degradedColor
                : state == ServerState.Offline ? offlineColor
                : recoveringColor;

            Paint(serverMaterial, color);

            foreach (Material m in extraMaterials)
            {
                Paint(m, color);
            }
        }

        // Couleur + émission (si le shader en a une) : les voyants « brillent ».
        private static void Paint(Material? material, Color color)
        {
            if (material == null)
                return;

            material.color = color;

            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", color * 0.8f);
            }
        }

        private void OnDestroy()
        {
            if (serverMaterial != null)
            {
                Destroy(serverMaterial);
            }

            foreach (Material m in extraMaterials)
            {
                Destroy(m);
            }
        }
    }
}