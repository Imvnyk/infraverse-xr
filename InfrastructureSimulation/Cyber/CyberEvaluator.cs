using System.Collections.Generic;
using System.Linq;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;

namespace InfraVerseXR.Cyber
{
    // Décide de la fin de la mission : Succès, Succès partiel ou Échec.
    // C'est le moteur qui décide, pas Unity : même règle dans les tests et la démo.
    public class CyberEvaluator
    {
        private readonly InfrastructureManager infrastructure;
        private readonly BackupRecovery backup;
        private readonly CyberScenarioConfig config;
        private readonly HealthCheck healthCheck = new HealthCheck();   // code de M1

        public CyberEvaluator(
            InfrastructureManager infrastructure,
            BackupRecovery backup,
            CyberScenarioConfig config)
        {
            this.infrastructure = infrastructure;
            this.backup = backup;
            this.config = config;
        }

        // Fin automatique, vérifiée après chaque tick. null = la mission continue.
        public CyberResult? CheckAutomaticEnd(int currentTick, int errorCount)
        {
            ServerNode backupServer = infrastructure.GetServer(BackupRecovery.BackupId);

            if (backupServer.Security == SecurityState.Encrypted)
            {
                return new CyberResult(CyberOutcome.Failure, errorCount,
                    "Échec : la sauvegarde est chiffrée, plus aucune restauration possible.");
            }

            if (currentTick >= config.TimeLimitTicks)
            {
                return Evaluate(errorCount, "Temps écoulé. ");
            }

            return null;
        }

        // Fin manuelle (bouton « Vérifier ») : le moteur contrôle tout.
        public CyberResult Evaluate(int errorCount, string prefix = "")
        {
            if (backup.GetBackupState() == BackupState.Infected)
            {
                return new CyberResult(CyberOutcome.Failure, errorCount,
                    prefix + "Échec : la sauvegarde est perdue.");
            }

            // Serveurs de production : tous sauf BACKUP (qui peut rester hors ligne).
            List<string> problems = infrastructure.GetAllServers()
                .Where(s => s.Id != BackupRecovery.BackupId)
                .Where(s => !healthCheck.IsHealthy(s))   // Running + connecté + sain
                .Select(s => $"{s.Id} ({s.Security}, {s.State}, {(s.IsConnected ? "connecté" : "isolé")})")
                .ToList();

            if (problems.Count > 0)
            {
                return new CyberResult(CyberOutcome.Failure, errorCount,
                    prefix + "Échec : intervention incomplète — " + string.Join(", ", problems) + ".");
            }

            if (errorCount == 0)
            {
                return new CyberResult(CyberOutcome.Success, 0,
                    prefix + "Succès : tout est sain et reconnecté, sauvegarde saine, aucune erreur.");
            }

            return new CyberResult(CyberOutcome.PartialSuccess, errorCount,
                prefix + $"Succès partiel : tout est rétabli, mais avec {errorCount} erreur(s).");
        }
    }
}
