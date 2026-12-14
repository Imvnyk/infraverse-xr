using InfraVerseXR.Core;

namespace InfraVerseXR.Infrastructure
{
    public class HealthCheck
    {
        public bool IsHealthy(ServerNode server)
        {
            return server.State == ServerState.Running
                && server.IsConnected
                && IsSecure(server);
        }

        public bool IsSecure(ServerNode server)
        {
            return server.Security == SecurityState.Healthy
                || server.Security == SecurityState.Restored;
        }

        public bool IsIsolated(ServerNode server)
        {
            return !server.IsConnected;
        }

        public bool IsReadyForReconnection(ServerNode server)
        {
            return server.State == ServerState.Running
                && server.IsIsolated
                && IsSecure(server);
        }
    }
}