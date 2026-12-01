using System;
using InfraVerseXR.Core;

namespace InfraVerseXR.Infrastructure
{
    public class RecoveryManager
    {
        private InfrastructureManager infrastructure;
        private DependencyGraph graph;
        private HealthCheck healthCheck;

        public event Action<string> OnRecovery = delegate { };

        public RecoveryManager(
            InfrastructureManager infrastructure,
            DependencyGraph graph)
        {
            this.infrastructure = infrastructure;
            this.graph = graph;
            healthCheck = new HealthCheck();
        }

        public bool RestoreServer(string serverId)
        {
            ServerNode server =
                infrastructure.GetServer(serverId);

            if (!server.IsConnected ||
                server.Security == SecurityState.Compromised)
            {
                OnRecovery?.Invoke(
                    $"[WARNING] Cannot restore {server.Name}.");

                return false;
            }

            server.SetState(ServerState.Recovering);

            OnRecovery?.Invoke(
                $"[INFO] Recovering {server.Name}...");

            server.SetState(ServerState.Running);

            graph.UpdateStates();

            if (healthCheck.IsHealthy(server))
            {
                OnRecovery?.Invoke(
                    $"[SUCCESS] {server.Name} restored.");

                return true;
            }

            OnRecovery?.Invoke(
                $"[ERROR] Recovery validation failed for {server.Name}.");

            return false;
        }
    }
}