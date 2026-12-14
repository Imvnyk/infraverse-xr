using System;
using System.Text;
using InfraVerseXR.Core;
using InfraVerseXR.Cyber;
using InfraVerseXR.Unity;
using UnityEngine;

namespace InfraVerseXR.Gameplay
{
    // Mur de supervision (NOC) : état en direct des deux scénarios, lu dans le moteur.
    public class SupervisionScreen : MonoBehaviour
    {
        public TextMesh? text;
        public CyberScenarioBehaviour? cyber;
        public InfrastructureScenarioBehaviour? infrastructure;
        public float refreshSeconds = 0.25f;

        private float next;

        private void Update()
        {
            if (text == null || Time.time < next) return;
            next = Time.time + refreshSeconds;

            var sb = new StringBuilder();
            sb.Append("<b>SUPERVISION · INFRAVERSE XR</b>            ").Append(DateTime.Now.ToString("HH:mm:ss")).Append("\n\n");

            if (cyber != null && cyber.Snapshot != null)
            {
                CyberSnapshot snap = cyber.Snapshot;
                int limit = cyber.Scenario != null ? cyber.Scenario.Config.TimeLimitTicks : 70;
                sb.Append("<color=#66e0ff><b>SCÉNARIO 2 · RANSOMWARE SIMULÉ</b></color>   tick ").Append(snap.Tick).Append('/').Append(limit)
                  .Append("   erreurs ").Append(cyber.ErrorCount).Append("   conseils ").Append(cyber.HintsUsed).Append('\n');
                foreach (ServerSnapshot s in snap.Servers)
                {
                    sb.Append(s.Id).Append(" <color=").Append(CyberColor(s.Security)).Append(">■ ").Append(CyberFr(s.Security)).Append("</color>")
                      .Append(s.IsConnected ? "" : " <color=#ff8080>(isolé)</color>").Append("    ");
                }
                sb.Append("\nSauvegarde : <color=").Append(BackupColor(snap.Backup)).Append('>').Append(BackupFr(snap.Backup)).Append("</color>");
                if (cyber.Result != null)
                    sb.Append("     <b>").Append(cyber.Result.Outcome).Append("</b> — note ").Append(cyber.Score).Append("/100");
                sb.Append("\n\n");
            }

            if (infrastructure != null)
            {
                sb.Append("<color=#ffcc55><b>SCÉNARIO 1 · PANNE D'INFRASTRUCTURE</b></color>   état ").Append(infrastructure.State)
                  .Append("   erreurs ").Append(infrastructure.ErrorCount).Append("   conseils ").Append(infrastructure.HintsUsed).Append('\n');
                foreach (ServerNode n in infrastructure.GetServers())
                {
                    sb.Append(n.Id).Append(" <color=").Append(StateColor(n.State)).Append(">■ ").Append(n.State).Append("</color>    ");
                }
                if (infrastructure.IsFinished) sb.Append("\n<b>Terminé</b> — note ").Append(infrastructure.Score).Append("/100");
            }

            text.text = sb.ToString();
        }

        private static string CyberColor(SecurityState s) =>
            s == SecurityState.Encrypted ? "#ff4040" : s == SecurityState.Compromised ? "#ffa030" : "#60ff80";

        private static string CyberFr(SecurityState s) =>
            s == SecurityState.Encrypted ? "Chiffré" : s == SecurityState.Compromised ? "Compromis"
            : s == SecurityState.Restored ? "Restauré" : "Sain";

        private static string BackupColor(BackupState b) =>
            b == BackupState.Infected ? "#ff4040" : b == BackupState.Protected ? "#5aa0ff" : "#ffa030";

        private static string BackupFr(BackupState b) =>
            b == BackupState.Infected ? "infectée" : b == BackupState.Protected ? "protégée (hors ligne)" : "exposée";

        private static string StateColor(ServerState s) =>
            s == ServerState.Offline ? "#ff4040" : s == ServerState.Degraded ? "#ffe040" : "#60ff80";
    }
}
