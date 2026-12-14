using System;
using System.Collections.Generic;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;

namespace InfraVerseXR.Cyber
{
    // Fait avancer le ransomware simulé, tick après tick.
    // Pas d'aléatoire : même départ = même résultat.
    public class CyberIncidentSimulator
    {
        private readonly InfrastructureManager infrastructure;
        private readonly DependencyGraph graph;
        private readonly CyberScenarioConfig config;

        // La seule information retenue par serveur :
        // le tick où il a été compromis.
        private readonly Dictionary<string, int> compromisedAtTick =
            new Dictionary<string, int>();

        public int CurrentTick { get; private set; }

        public event Action<CyberEvent> EventRaised = delegate { };

        public CyberIncidentSimulator(
            InfrastructureManager infrastructure,
            DependencyGraph graph,
            CyberScenarioConfig config)
        {
            this.infrastructure = infrastructure;
            this.graph = graph;
            this.config = config;
        }

        // Tick 0 : le patient zéro est compromis.
        public void Start()
        {
            CurrentTick = 0;
            compromisedAtTick.Clear();
            Compromise(config.PatientZero);

            // Alerte 1 (tick 0) : un symptôme, pas la cause.
            Raise(CyberEventType.Alert, config.PatientZero,
                $"ALERTE : connexions sortantes inhabituelles depuis {config.PatientZero}.");
        }

        public void Tick()
        {
            CurrentTick++;

            // Alerte 2 : des fichiers commencent à être renommés en .locked.
            if (CurrentTick == config.LockedFilesAlertTick)
            {
                Raise(CyberEventType.Alert, config.PatientZero,
                    $"ALERTE : fichiers .locked détectés sur {config.PatientZero}.");
            }

            EncryptDueServers();
            Propagate();
        }

        // Après une restauration : le serveur est propre, il ne propage plus rien.
        public void MarkCleaned(string serverId)
        {
            compromisedAtTick.Remove(serverId);
        }

        public int? GetCompromisedAtTick(string serverId) =>
            compromisedAtTick.TryGetValue(serverId, out int tick)
                ? tick
                : null;

        // Compromis depuis assez longtemps -> chiffré, et son service tombe.
        private void EncryptDueServers()
        {
            foreach (var entry in compromisedAtTick)
            {
                ServerNode server = infrastructure.GetServer(entry.Key);

                if (server.Security != SecurityState.Compromised)
                {
                    continue;
                }

                if (CurrentTick - entry.Value < config.EncryptionDelayTicks)
                {
                    continue;
                }

                server.SetSecurityState(SecurityState.Encrypted);
                server.SetState(ServerState.Offline);
                graph.UpdateStates();   // M1 recalcule les services dépendants

                Raise(CyberEventType.Encrypted, server.Id, $"{server.Id} chiffré, service arrêté.");
            }
        }

        // L'infection saute au serveur suivant si les deux sont connectés.
        private void Propagate()
        {
            var order = config.PropagationOrder;
            var toCompromise = new List<string>();

            for (int i = 0; i < order.Count - 1; i++)
            {
                if (!compromisedAtTick.TryGetValue(order[i], out int since))
                {
                    continue;
                }

                if (CurrentTick - since < config.PropagationDelayTicks)
                {
                    continue;
                }

                ServerNode source = infrastructure.GetServer(order[i]);
                ServerNode target = infrastructure.GetServer(order[i + 1]);

                if (!source.IsConnected || !target.IsConnected)
                {
                    continue;   // câble coupé : l'infection ne passe pas
                }

                if (target.Security != SecurityState.Healthy
                    && target.Security != SecurityState.Restored)
                {
                    continue;   // déjà infecté
                }

                toCompromise.Add(target.Id);
            }

            // Appliqué après la boucle : un seul saut par tick et par chemin.
            foreach (string id in toCompromise)
            {
                Compromise(id);
            }
        }

        private void Compromise(string serverId)
        {
            ServerNode server = infrastructure.GetServer(serverId);
            server.SetSecurityState(SecurityState.Compromised);
            compromisedAtTick[serverId] = CurrentTick;

            Raise(CyberEventType.Compromised, server.Id, $"{server.Id} compromis.");
        }

        private void Raise(CyberEventType type, string serverId, string message) =>
            EventRaised(new CyberEvent(CurrentTick, type, serverId, message));
    }
}
