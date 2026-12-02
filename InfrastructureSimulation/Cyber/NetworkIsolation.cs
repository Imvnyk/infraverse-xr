using System;
using System.Collections.Generic;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;

namespace InfraVerseXR.Cyber
{
    // Isoler / reconnecter un serveur.
    // Le travail réel est fait par le RecoveryManager de M1 ;
    // ici on vérifie les règles du scénario et on répond clairement à M4.
    public class NetworkIsolation
    {
        private readonly InfrastructureManager infrastructure;
        private readonly RecoveryManager recovery;
        private readonly CyberIncidentSimulator simulator;   // pour le numéro du tick

        public int ErrorCount { get; private set; }

        public event Action<CyberEvent> EventRaised = delegate { };

        public NetworkIsolation(
            InfrastructureManager infrastructure,
            RecoveryManager recovery,
            CyberIncidentSimulator simulator)
        {
            this.infrastructure = infrastructure;
            this.recovery = recovery;
            this.simulator = simulator;
        }

        // Couper les câbles : l'infection ne passe plus,
        // mais les serveurs qui dépendent de lui tombent (coût du confinement).
        public ActionResult Isolate(string serverId)
        {
            ServerNode? server = Find(serverId);
            if (server == null)
            {
                return Respond(ActionResult.Refused($"Serveur inconnu : {serverId}."));
            }

            if (server.IsIsolated)
            {
                return Respond(ActionResult.Refused($"{server.Id} est déjà isolé."));
            }

            recovery.IsolateServer(server.Id);   // code de M1 (+ recalcul des dépendances)

            return Respond(ActionResult.Ok($"{server.Id} isolé : câbles coupés."));
        }

        // Rebrancher : seulement si le serveur est sain (Healthy / Restored).
        // Reconnecter un serveur encore infecté = erreur du technicien.
        public ActionResult Reconnect(string serverId)
        {
            ServerNode? server = Find(serverId);
            if (server == null)
            {
                return Respond(ActionResult.Refused($"Serveur inconnu : {serverId}."));
            }

            if (server.IsConnected)
            {
                return Respond(ActionResult.Refused($"{server.Id} est déjà connecté."));
            }

            if (server.Security != SecurityState.Healthy
                && server.Security != SecurityState.Restored)
            {
                ErrorCount++;
                return Respond(ActionResult.Error(
                    $"Reconnexion refusée : {server.Id} est encore infecté ({server.Security}). Erreur comptée."));
            }

            recovery.ReconnectServer(server.Id);   // code de M1

            if (!server.IsConnected)
            {
                return Respond(ActionResult.Refused(
                    $"{server.Id} n'est pas prêt à être reconnecté (service : {server.State})."));
            }

            return Respond(ActionResult.Ok($"{server.Id} reconnecté."));
        }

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

        // Chaque action laisse une trace dans le journal, avec son tick.
        private ActionResult Respond(ActionResult result)
        {
            EventRaised(new CyberEvent(simulator.CurrentTick, result.Message));
            return result;
        }
    }
}
