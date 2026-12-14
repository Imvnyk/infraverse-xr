using InfraVerseXR.Core;
using InfraVerseXR.Cyber;
using InfraVerseXR.Unity;
using UnityEngine;

namespace InfraVerseXR.Gameplay
{
    // Paquets de données qui circulent sur un câble entre deux serveurs.
    //   Scénario 2 : cyan = trafic sain ; orange/rouge = l'infection peut passer ; arrêt = un des deux est isolé.
    //   Scénario 1 : vert = la dépendance répond ; jaune = service dégradé ; arrêt = dépendance hors service.
    public class DataFlowFX : MonoBehaviour
    {
        public CyberScenarioBehaviour? cyber;
        public InfrastructureScenarioBehaviour? infrastructure;
        public string fromId = "";
        public string toId = "";
        public Vector3 start;
        public Vector3 end;
        public Renderer[] packets = new Renderer[0];
        public float speed = 1.6f;   // m/s

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock? block;

        private void Update()
        {
            bool active;
            Color c;
            Evaluate(out active, out c);

            float length = Mathf.Max(0.1f, Vector3.Distance(start, end));
            for (int i = 0; i < packets.Length; i++)
            {
                Renderer r = packets[i];
                if (r == null) continue;
                if (r.enabled != active) r.enabled = active;
                if (!active) continue;

                float u = Mathf.Repeat(Time.time * speed / length + (float)i / packets.Length, 1f);
                r.transform.position = Vector3.Lerp(start, end, u);

                if (block == null) block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                block.SetColor(ColorId, c);
                block.SetColor(EmissionId, c * 2.2f);
                r.SetPropertyBlock(block);
            }
        }

        private void Evaluate(out bool active, out Color c)
        {
            active = false;
            c = Color.cyan;

            if (cyber != null)
            {
                CyberSnapshot? snap = cyber.Snapshot;
                if (snap == null) return;
                ServerSnapshot? a = null, b = null;
                foreach (ServerSnapshot s in snap.Servers)
                {
                    if (s.Id == fromId) a = s;
                    if (s.Id == toId) b = s;
                }
                if (a == null || b == null) return;
                active = a.IsConnected && b.IsConnected;
                bool infected = Infected(a.Security) || Infected(b.Security);
                bool encrypted = a.Security == SecurityState.Encrypted || b.Security == SecurityState.Encrypted;
                c = encrypted ? new Color(1f, 0.1f, 0.05f) : infected ? new Color(1f, 0.5f, 0.05f) : new Color(0.2f, 0.85f, 1f);
                return;
            }

            if (infrastructure != null)
            {
                ServerNode? a = null, b = null;
                foreach (ServerNode n in infrastructure.GetServers())
                {
                    if (n.Id == fromId) a = n;
                    if (n.Id == toId) b = n;
                }
                if (a == null || b == null) return;
                active = a.State != ServerState.Offline && b.State != ServerState.Offline && a.IsConnected && b.IsConnected;
                bool degraded = a.State == ServerState.Degraded || b.State == ServerState.Degraded;
                c = degraded ? new Color(1f, 0.85f, 0.1f) : new Color(0.25f, 1f, 0.45f);
            }
        }

        private static bool Infected(SecurityState s) =>
            s == SecurityState.Compromised || s == SecurityState.Encrypted;
    }
}
