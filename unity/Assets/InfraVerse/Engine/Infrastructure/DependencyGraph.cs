using System.Collections.Generic;
using InfraVerseXR.Core;

namespace InfraVerseXR.Infrastructure
{
    public class DependencyGraph
    {
        private InfrastructureManager infrastructure;

        private Dictionary<string, List<string>> dependencies =
            new Dictionary<string, List<string>>();

        public DependencyGraph(
            InfrastructureManager infrastructure)
        {
            this.infrastructure = infrastructure;
        }

        public void AddDependency(
            string serverId, string dependencyId)
        {
            if (!dependencies.ContainsKey(serverId))
            {
                dependencies[serverId] = new List<string>();
            }

            dependencies[serverId].Add(dependencyId);
        }

        public void UpdateStates()
        {
            foreach (ServerNode server in infrastructure.GetAllServers())
            {
                if (server.State == ServerState.Degraded)
                {
                    server.SetState(ServerState.Running);
                }
            }

            bool changed;

            do
            {
                changed = false;

                foreach (var entry in dependencies)
                {
                    ServerNode server =
                        infrastructure.GetServer(entry.Key);

                    if (server.State != ServerState.Running)
                    {
                        continue;
                    }

                    foreach (string dependencyId in entry.Value)
                    {
                        ServerNode dependency =
                            infrastructure.GetServer(dependencyId);

                        if (dependency.State != ServerState.Running
                            || !dependency.IsConnected)
                        {
                            server.SetState(ServerState.Degraded);
                            changed = true;
                            break;
                        }
                    }
                }
            }
            while (changed);
        }
    }
}