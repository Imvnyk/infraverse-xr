using System;
using System.Collections.Generic;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;

namespace InfraVerseXR.Cyber
{
    // Protéger la sauvegarde et restaurer un serveur.
    // Le travail réel est fait par le RecoveryManager de M1 ;
    // ici on vérifie les règles du scénario et on répond clairement à M4.
    public class BackupRecovery
    {
        public const string BackupId = "BACKUP";

        private readonly InfrastructureManager infrastructure;
        private readonly RecoveryManager recovery;
        private readonly CyberIncidentSimulator simulator;

        public event Action<CyberEvent> EventRaised = delegate { };

        public BackupRecovery(
            InfrastructureManager infrastructure,
            RecoveryManager recovery,
            CyberIncidentSimulator simulator)
        {
            this.infrastructure = infrastructure;
            this.recovery = recovery;
            this.simulator = simulator;
        }

        public BackupState GetBackupState()
        {
            ServerNode backup = infrastructure.GetServer(BackupId);

            if (!IsClean(backup))
            {
                return BackupState.Infected;
            }

            return backup.IsIsolated ? BackupState.Protected : BackupState.Exposed;
        }

        // Mettre BACKUP hors ligne : la propagation vers lui devient impossible
        // (le simulateur ne propage qu'entre serveurs connectés).
        public ActionResult ProtectBackup() =>
            Respond(CheckAndProtect(), CyberEventType.ProtectBackup, BackupId);

        private ActionResult CheckAndProtect()
        {
            ServerNode backup = infrastructure.GetServer(BackupId);

            if (!IsClean(backup))
            {
                return ActionResult.Refused(
                    $"Trop tard : la sauvegarde est déjà {backup.Security}.");
            }

            if (backup.IsIsolated)
            {
                return ActionResult.Refused("La sauvegarde est déjà protégée.");
            }

            recovery.IsolateServer(BackupId);   // code de M1

            return ActionResult.Ok("Sauvegarde protégée : hors ligne.");
        }

        // Restaurer depuis la sauvegarde : seulement si le serveur est isolé
        // et si la sauvegarde est saine. Il reste isolé jusqu'à la reconnexion.
        public ActionResult Restore(string serverId) =>
            Respond(CheckAndRestore(serverId), CyberEventType.Restore, serverId);

        private ActionResult CheckAndRestore(string serverId)
        {
            ServerNode? server = Find(serverId);
            if (server == null)
            {
                return ActionResult.Refused($"Serveur inconnu : {serverId}.");
            }

            if (IsClean(server))
            {
                return ActionResult.Refused(
                    $"{server.Id} est sain : rien à restaurer.");
            }

            if (!server.IsIsolated)
            {
                return ActionResult.Error(
                    CyberErrors.RestoreNotIsolated,
                    $"Isolez {server.Id} avant de le restaurer. Erreur comptée.");
            }

            if (!IsClean(infrastructure.GetServer(BackupId)))
            {
                return ActionResult.Error(
                    CyberErrors.RestoreNoBackup,
                    "La sauvegarde est perdue : restauration impossible. Erreur comptée.");
            }

            // Code de M1 : Restored + Running, le serveur reste isolé.
            recovery.RestoreIsolatedServer(server.Id, backupVerified: true, threatRemoved: true);
            simulator.MarkCleaned(server.Id);

            return ActionResult.Ok(
                $"{server.Id} restauré depuis la sauvegarde. Il reste isolé : reconnectez-le.");
        }

        private static bool IsClean(ServerNode server) =>
            server.Security == SecurityState.Healthy
            || server.Security == SecurityState.Restored;

        private ServerNode? Find(string serverId)
        {
            try
            {
                return infrastructure.GetServer(serverId);
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }

        // Accepté -> type de l'action ; sinon Refused ou Error.
        private ActionResult Respond(ActionResult result, CyberEventType actionType, string serverId)
        {
            CyberEventType type = result.Accepted ? actionType
                : result.IsTechnicianError ? CyberEventType.Error
                : CyberEventType.Refused;

            EventRaised(new CyberEvent(simulator.CurrentTick, type, serverId, result.Message));
            return result;
        }
    }
}
