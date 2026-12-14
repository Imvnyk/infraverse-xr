using System;
using InfraVerseXR.Core;

namespace InfraVerseXR.Infrastructure
{
    public class RecoveryManager
    {
        private readonly InfrastructureManager infrastructure;

        private readonly DependencyGraph graph;

        private readonly HealthCheck healthCheck =
            new HealthCheck();

        public event Action<string> OnRecovery =
            delegate { };

        public RecoveryManager(
            InfrastructureManager infrastructure,
            DependencyGraph graph)
        {
            this.infrastructure = infrastructure;
            this.graph = graph;
        }

        // Normal infrastructure restoration
        public bool RestoreServer(string serverId)
        {
            ServerNode server =
                infrastructure.GetServer(serverId);

            if (!server.IsConnected)
            {
                OnRecovery(
                    "[ERROR] Server is disconnected."
                );

                return false;
            }

            if (!healthCheck.IsSecure(server))
            {
                OnRecovery(
                    "[ERROR] Secure restoration required."
                );

                return false;
            }

            server.SetState(ServerState.Recovering);

            OnRecovery(
                $"[INFO] Recovering {server.Name}..."
            );

            server.SetState(ServerState.Running);

            graph.UpdateStates();

            bool success = healthCheck.IsHealthy(server);

            if (success)
            {
                OnRecovery(
                    $"[SUCCESS] {server.Name} restored."
                );
            }

            return success;
        }

        // Server isolation
        public void IsolateServer(string serverId)
        {
            ServerNode server =
                infrastructure.GetServer(serverId);

            server.Isolate();

            graph.UpdateStates();

            OnRecovery(
                $"[INFO] {server.Name} isolated."
            );
        }

        // Secure restoration while isolated
        public bool RestoreIsolatedServer(
            string serverId,
            bool backupVerified,
            bool threatRemoved)
        {
            ServerNode server =
                infrastructure.GetServer(serverId);

            if (!server.IsIsolated)
            {
                OnRecovery(
                    "[ERROR] Isolate the server first."
                );

                return false;
            }

            if (!backupVerified)
            {
                OnRecovery(
                    "[ERROR] Backup verification required."
                );

                return false;
            }

            if (!threatRemoved)
            {
                OnRecovery(
                    "[ERROR] Security remediation required."
                );

                return false;
            }

            server.SetState(ServerState.Recovering);

            OnRecovery(
                $"[INFO] Secure restoration of {server.Name}..."
            );

            server.SetSecurityState(
                SecurityState.Restored
            );

            server.SetState(ServerState.Running);

            graph.UpdateStates();

            OnRecovery(
                $"[SUCCESS] {server.Name} restored while isolated."
            );

            return true;
        }

        // Secure reconnection
        public bool ReconnectServer(string serverId)
        {
            ServerNode server =
                infrastructure.GetServer(serverId);

            if (!healthCheck.IsReadyForReconnection(server))
            {
                OnRecovery(
                    "[ERROR] Server is not ready for reconnection."
                );

                return false;
            }

            server.Connect();

            graph.UpdateStates();

            OnRecovery(
                $"[INFO] {server.Name} reconnected."
            );

            return healthCheck.IsHealthy(server);
        }
    }
}