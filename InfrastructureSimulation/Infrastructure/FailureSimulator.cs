using System;
using InfraVerseXR.Core;

namespace InfraVerseXR.Infrastructure
{
    public class FailureSimulator
    {
        private InfrastructureManager infrastructure;
        private DependencyGraph graph;

        public event Action<string> OnFailure = delegate { };

        public FailureSimulator(
            InfrastructureManager infrastructure,
            DependencyGraph graph)
        {
            this.infrastructure = infrastructure;
            this.graph = graph;
        }

        public void TriggerFailure(string serverId)
        {
            ServerNode server =
                infrastructure.GetServer(serverId);

            if (server.State == ServerState.Offline)
            {
                return;
            }

            server.SetState(ServerState.Offline);

            graph.UpdateStates();

            OnFailure?.Invoke(
                $"[ERROR] {server.Name} is offline."
            );
        }
    }
}