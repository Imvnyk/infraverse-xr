using InfraVerseXR.Core;
using InfraVerseXR.Cyber;
using UnityEngine;

namespace InfraVerseXR.Unity
{
    // Couleur d'un serveur du scénario 2, d'après le moteur (équivalent de InfrastructureServerVisual pour M4).
    // À mettre sur chaque serveur : WEB, API, DB, BACKUP. Aucune ligne de code à écrire dans la scène.
    //   Sécurité : vert = sain / restauré · orange = compromis · rouge = chiffré
    //   Service arrêté ou dégradé : couleur assombrie
    //   Câble (optionnel) : normal = connecté · rouge sombre = isolé
    //   BACKUP (optionnel) : indicateur orange = exposée · bleu = protégée · rouge = infectée
    public class CyberServerVisual : MonoBehaviour
    {
        [Header("Serveur")]
        [SerializeField] private string serverId = "WEB";
        [SerializeField] private CyberScenarioBehaviour? scenario = null;

        [Tooltip("Parties colorées selon l'état (écran, LED, châssis…). Vide = Renderer de cet objet.")]
        [SerializeField] private Renderer[] statusRenderers = new Renderer[0];

        [Tooltip("Câble réseau de ce serveur (facultatif).")]
        [SerializeField] private Renderer? cableRenderer = null;

        [Tooltip("Indicateur de la sauvegarde (facultatif, seulement sur BACKUP).")]
        [SerializeField] private Renderer? backupIndicator = null;

        [Header("Couleurs")]
        [SerializeField] private Color healthyColor = new Color(0.20f, 0.85f, 0.35f);
        [SerializeField] private Color compromisedColor = new Color(1.00f, 0.55f, 0.10f);
        [SerializeField] private Color encryptedColor = new Color(0.90f, 0.12f, 0.12f);
        [SerializeField] private Color cableConnectedColor = new Color(0.75f, 0.78f, 0.82f);
        [SerializeField] private Color cableIsolatedColor = new Color(0.35f, 0.05f, 0.05f);
        [SerializeField] private Color backupExposedColor = new Color(1.00f, 0.55f, 0.10f);
        [SerializeField] private Color backupProtectedColor = new Color(0.20f, 0.50f, 1.00f);
        [SerializeField] private Color backupInfectedColor = new Color(0.90f, 0.12f, 0.12f);

        [Tooltip("Facteur de luminosité quand le service est arrêté ou dégradé.")]
        [Range(0f, 1f)]
        [SerializeField] private float offlineDimming = 0.35f;

        // Propriété de couleur selon le shader (URP Lit : _BaseColor ; Standard : _Color).
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private MaterialPropertyBlock? block;

        public string ServerId => serverId;

        private void Awake()
        {
            block = new MaterialPropertyBlock();

            if (statusRenderers.Length == 0)
            {
                Renderer? own = GetComponent<Renderer>();
                if (own != null)
                {
                    statusRenderers = new[] { own };
                }
            }

            if (scenario == null)
            {
                scenario = FindAnyObjectByType<CyberScenarioBehaviour>();
            }
        }

        private void OnEnable()
        {
            if (scenario != null)
            {
                scenario.onStateChanged.AddListener(Refresh);
            }
        }

        private void OnDisable()
        {
            if (scenario != null)
            {
                scenario.onStateChanged.RemoveListener(Refresh);
            }
        }

        private void Start() => Refresh();

        public void Refresh()
        {
            CyberSnapshot? snapshot = scenario != null ? scenario.Snapshot : null;
            if (snapshot == null)
            {
                return;
            }

            foreach (ServerSnapshot server in snapshot.Servers)
            {
                if (server.Id != serverId)
                {
                    continue;
                }

                Color color = SecurityColor(server.Security);
                if (server.State != ServerState.Running)
                {
                    color = Color.Lerp(Color.black, color, offlineDimming);
                }

                foreach (Renderer r in statusRenderers)
                {
                    Paint(r, color, true);
                }

                if (cableRenderer != null)
                {
                    Paint(cableRenderer, server.IsConnected ? cableConnectedColor : cableIsolatedColor, false);
                }

                break;
            }

            if (backupIndicator != null)
            {
                Paint(backupIndicator, BackupColor(snapshot.Backup), true);
            }
        }

        private Color SecurityColor(SecurityState state) =>
            state == SecurityState.Encrypted ? encryptedColor
            : state == SecurityState.Compromised ? compromisedColor
            : healthyColor;

        private Color BackupColor(BackupState state) =>
            state == BackupState.Infected ? backupInfectedColor
            : state == BackupState.Protected ? backupProtectedColor
            : backupExposedColor;

        // MaterialPropertyBlock : pas de copie de matériau, pas de fuite mémoire.
        private void Paint(Renderer target, Color color, bool emissive)
        {
            if (target == null || block == null)
            {
                return;
            }

            target.GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            if (emissive)
            {
                block.SetColor(EmissionId, color * 0.8f);
            }
            target.SetPropertyBlock(block);
        }
    }
}
