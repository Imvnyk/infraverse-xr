using System;
using System.Collections.Generic;

namespace InfraVerseXR.Core
{
    public class InfrastructureManager
    {
        private List<ServerNode> servers =
            new List<ServerNode>();

        public void AddServer(ServerNode server)
        {
            servers.Add(server);
        }

        public ServerNode GetServer(string id)
        {
            foreach (ServerNode server in servers)
            {
                if (server.Id == id)
                {
                    return server;
                }
            }

            throw new KeyNotFoundException(
                "Server not found: " + id
            );
        }

        public IReadOnlyList<ServerNode> GetAllServers()
        {
            return servers.AsReadOnly();
        }
    }
}