using System.Collections.Generic;
using System.Linq;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;

namespace InfraVerseXR.Cyber
{
    // Le « tuteur » du scénario 2 : regarde l'état actuel et propose la prochaine bonne action,
    // dans l'ordre de la procédure : signaler → isoler → protéger → restaurer → reconnecter → vérifier.
    // Suivre tous ses conseils mène toujours au Succès (testé).
    public class CyberAdvisor
    {
        private readonly InfrastructureManager infrastructure;
        private readonly BackupRecovery backup;
        private readonly CyberScenarioConfig config;
        private readonly HealthCheck healthCheck = new HealthCheck();   // code de M1

        public CyberAdvisor(
            InfrastructureManager infrastructure,
            BackupRecovery backup,
            CyberScenarioConfig config)
        {
            this.infrastructure = infrastructure;
            this.backup = backup;
            this.config = config;
        }

        public CyberHint Advise(ICollection<string> flagged)
        {
            List<ServerNode> production = ProductionServers();

            if (backup.GetBackupState() == BackupState.Infected)
            {
                return new CyberHint(CyberHintAction.Verify, "",
                    "La sauvegarde est perdue : plus aucune restauration possible. Terminez avec « Vérifier » et analysez le rapport.");
            }

            // 1. Signaler : nommer l'incident avant d'agir.
            ServerNode? toFlag = InOrder(production).FirstOrDefault(s => IsInfected(s) && !flagged.Contains(s.Id));
            if (toFlag != null)
            {
                return new CyberHint(CyberHintAction.Flag, toFlag.Id,
                    $"Signalez {toFlag.Id} : il est {Fr(toFlag.Security)}. Le signalement déclenche la réponse à incident.");
            }

            // 2. Isoler : couper la propagation.
            ServerNode? toIsolate = InOrder(production).FirstOrDefault(s => IsInfected(s) && s.IsConnected);
            if (toIsolate != null)
            {
                return new CyberHint(CyberHintAction.Isolate, toIsolate.Id,
                    $"Isolez {toIsolate.Id} : tant qu'il est branché, l'infection peut sauter au serveur suivant.");
            }

            // 3. Protéger la sauvegarde avant de s'en servir.
            if (backup.GetBackupState() == BackupState.Exposed)
            {
                return new CyberHint(CyberHintAction.ProtectBackup, BackupRecovery.BackupId,
                    "Protégez la sauvegarde (hors ligne) : c'est elle qui permet de restaurer, il ne faut pas la perdre.");
            }

            // 4. Restaurer les serveurs isolés encore infectés.
            ServerNode? toRestore = InOrder(production).FirstOrDefault(s => IsInfected(s) && s.IsIsolated);
            if (toRestore != null)
            {
                return new CyberHint(CyberHintAction.Restore, toRestore.Id,
                    $"Restaurez {toRestore.Id} depuis la sauvegarde : il est isolé, la restauration est sans risque.");
            }

            // 5. Reconnecter dans l'ordre des dépendances (DB → API → WEB) : seulement un serveur prêt.
            ServerNode? toReconnect = InOrder(production).Reverse()
                .FirstOrDefault(s => s.IsIsolated && healthCheck.IsReadyForReconnection(s));
            if (toReconnect != null)
            {
                return new CyberHint(CyberHintAction.Reconnect, toReconnect.Id,
                    $"Reconnectez {toReconnect.Id} : il est sain. Rebranchez d'abord les serveurs dont les autres dépendent.");
            }

            // 6. Tout est rétabli.
            if (production.All(healthCheck.IsHealthy))
            {
                return new CyberHint(CyberHintAction.Verify, "",
                    "Tous les serveurs sont sains et reconnectés : appuyez sur « Vérifier » pour terminer.");
            }

            return new CyberHint(CyberHintAction.Wait, "",
                "Observez les alertes : aucune action utile pour l'instant.");
        }

        private List<ServerNode> ProductionServers() =>
            infrastructure.GetAllServers().Where(s => s.Id != BackupRecovery.BackupId).ToList();

        // Ordre de propagation de la configuration (WEB, API, DB) : on traite d'abord la source.
        private IEnumerable<ServerNode> InOrder(List<ServerNode> servers) =>
            servers.OrderBy(s =>
            {
                int i = IndexOf(config.PropagationOrder, s.Id);
                return i < 0 ? int.MaxValue : i;
            });

        private static int IndexOf(IReadOnlyList<string> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == id) return i;
            }
            return -1;
        }

        private static bool IsInfected(ServerNode s) =>
            s.Security == SecurityState.Compromised || s.Security == SecurityState.Encrypted;

        private static string Fr(SecurityState state) =>
            state == SecurityState.Encrypted ? "chiffré" : "compromis";
    }
}
