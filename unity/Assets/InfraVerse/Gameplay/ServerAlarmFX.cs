using InfraVerseXR.Core;
using InfraVerseXR.Cyber;
using InfraVerseXR.Unity;
using UnityEngine;

namespace InfraVerseXR.Gameplay
{
    // Gyrophare d'une baie : éteint (vert doux) si tout va bien, orange/jaune qui pulse en alerte,
    // rouge qui clignote en état critique. Lit l'état réel dans le moteur (scénario 1 ou 2).
    public class ServerAlarmFX : MonoBehaviour
    {
        public string serverId = "";
        public CyberScenarioBehaviour? cyber;
        public InfrastructureScenarioBehaviour? infrastructure;
        public Renderer? beacon;
        public Light? alarmLight;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock? block;

        private void Update()
        {
            int level = Level();
            float t = Time.time + serverId.Length * 0.37f;   // décalage : les gyrophares ne clignotent pas tous ensemble
            Color c;
            float k;
            if (level >= 2)
            {
                c = new Color(1f, 0.08f, 0.05f);
                k = Mathf.Repeat(t * 2.5f, 1f) < 0.5f ? 1f : 0.12f;
            }
            else if (level == 1)
            {
                c = cyber != null ? new Color(1f, 0.5f, 0.05f) : new Color(1f, 0.85f, 0.1f);
                k = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(t * 3.2f));
            }
            else
            {
                c = new Color(0.15f, 0.9f, 0.35f);
                k = 0.35f;
            }

            if (beacon != null)
            {
                if (block == null) block = new MaterialPropertyBlock();
                beacon.GetPropertyBlock(block);
                block.SetColor(ColorId, c * Mathf.Max(k, 0.3f));
                block.SetColor(EmissionId, c * k * 2f);
                beacon.SetPropertyBlock(block);
            }

            if (alarmLight != null)
            {
                alarmLight.enabled = level > 0;
                alarmLight.color = c;
                alarmLight.intensity = (level >= 2 ? 3f : 1.6f) * k;
            }
        }

        private int Level()
        {
            if (cyber != null)
            {
                CyberSnapshot? snap = cyber.Snapshot;
                if (snap == null) return 0;
                foreach (ServerSnapshot s in snap.Servers)
                {
                    if (s.Id != serverId) continue;
                    if (s.Security == SecurityState.Encrypted) return 2;
                    if (s.Security == SecurityState.Compromised) return 1;
                    return 0;
                }
                return 0;
            }

            if (infrastructure != null)
            {
                foreach (ServerNode n in infrastructure.GetServers())
                {
                    if (n.Id != serverId) continue;
                    if (n.State == ServerState.Offline) return 2;
                    if (n.State == ServerState.Degraded) return 1;
                    return 0;
                }
            }
            return 0;
        }
    }
}
