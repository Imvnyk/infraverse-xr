using InfraVerseXR.Core;

namespace InfraVerseXR.Infrastructure
{
    public class HealthCheck
    {
        public bool IsHealthy(ServerNode server)
        {
            return server.State == ServerState.Running
                && server.IsConnected
                && server.Security != SecurityState.Compromised;
        }
    }
}