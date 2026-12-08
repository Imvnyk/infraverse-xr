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
            if (serverMaterial == null)
                return;

            switch (state)
            {
                case ServerState.Running:
                    serverMaterial.color = runningColor;
                    break;

                case ServerState.Degraded:
                    serverMaterial.color = degradedColor;
                    break;

                case ServerState.Offline:
                    serverMaterial.color = offlineColor;
                    break;

                case ServerState.Recovering:
                    serverMaterial.color = recoveringColor;
                    break;
            }
        }

        private void OnDestroy()
        {
            if (serverMaterial != null)
            {
                Destroy(serverMaterial);
            }
        }
    }
}