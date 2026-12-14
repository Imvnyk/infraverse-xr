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

        // Variante sans exception, pour les identifiants venant de l'interface (boutons, saisie).
        public bool TryGetServer(string id, out ServerNode? server)
        {
            foreach (ServerNode candidate in servers)
            {
                if (candidate.Id == id)
                {
                    server = candidate;
                    return true;
                }
            }

            server = null;
            return false;
        }

        public bool Contains(string id)
        {
            return TryGetServer(id, out _);
        }

        // Tous les serveurs reviennent à Running / Healthy / connecté.
        public void ResetAll()
        {
            foreach (ServerNode server in servers)
            {
                server.Reset();
            }
        }

        public IReadOnlyList<ServerNode> GetAllServers()
        {
            return servers.AsReadOnly();
        }
    }
}