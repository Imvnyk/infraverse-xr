using System;
using System.Collections.Generic;
using System.Linq;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;

namespace InfraVerseXR.Cyber
{
    // LA FAÇADE : la seule classe que M4 (Unity) appelle.
    // Elle relie les morceaux du moteur et compte les erreurs du technicien.
    public class CyberScenario : ICyberScenario
    {
        private readonly InfrastructureManager infrastructure;
        private readonly CyberIncidentSimulator simulator;
        private readonly NetworkIsolation isolation;
        private readonly BackupRecovery backup;
        private readonly CyberEvaluator evaluator;
        private readonly HashSet<string> flagged = new HashSet<string>();

        private bool started;

        public event Action<CyberEvent> EventRaised = delegate { };

        public int ErrorCount { get; private set; }

        public CyberResult? Result { get; private set; }

        public bool IsFinished => Result != null;

        public CyberScenario(
            InfrastructureManager infrastructure,
            DependencyGraph graph,
            CyberScenarioConfig? config = null)
        {
            config ??= new CyberScenarioConfig();
            this.infrastructure = infrastructure;

            var recovery = new RecoveryManager(infrastructure, graph);   // code de M1
            simulator = new CyberIncidentSimulator(infrastructure, graph, config);
            isolation = new NetworkIsolation(infrastructure, recovery, simulator);
            backup = new BackupRecovery(infrastructure, recovery, simulator);
            evaluator = new CyberEvaluator(infrastructure, backup, config);

            // Tous les événements remontent par une seule porte.
            simulator.EventRaised += e => EventRaised(e);
            isolation.EventRaised += e => EventRaised(e);
            backup.EventRaised += e => EventRaised(e);
        }

        // Scénario 2 prêt à jouer : 4 serveurs, WEB -> API -> DB (comme Program.cs de M1).
        public static CyberScenario CreateDefault(CyberScenarioConfig? config = null)
        {
            var infrastructure = new InfrastructureManager();
            infrastructure.AddServer(new ServerNode("WEB", "Web Server"));
            infrastructure.AddServer(new ServerNode("API", "API Server"));
            infrastructure.AddServer(new ServerNode("DB", "Database Server"));
            infrastructure.AddServer(new ServerNode("BACKUP", "Backup Server"));

            var graph = new DependencyGraph(infrastructure);
            graph.AddDependency("WEB", "API");
            graph.AddDependency("API", "DB");

            return new CyberScenario(infrastructure, graph, config);
        }

        public void Start()
        {
            started = true;
            ErrorCount = 0;
            Result = null;
            flagged.Clear();
            simulator.Start();
        }

        public void Tick()
        {
            if (!started || IsFinished)
            {
                return;
            }

            simulator.Tick();

            CyberResult? end = evaluator.CheckAutomaticEnd(simulator.CurrentTick, ErrorCount);
            if (end != null)
            {
                Finish(end);
            }
        }

        // Signaler un serveur comme compromis. Signaler un serveur sain = faux positif.
        public ActionResult FlagCompromised(string serverId) => Act(() =>
        {
            ServerNode? server = infrastructure.GetAllServers().FirstOrDefault(s => s.Id == serverId);
            if (server == null)
            {
                return ActionResult.Refused($"Serveur inconnu : {serverId}.");
            }

            if (flagged.Contains(server.Id))
            {
                return ActionResult.Refused($"{server.Id} est déjà signalé.");
            }

            if (server.Security == SecurityState.Healthy || server.Security == SecurityState.Restored)
            {
                return ActionResult.Error(CyberErrors.FalsePositive,
                    $"{server.Id} n'est pas compromis. Erreur comptée.");
            }

            flagged.Add(server.Id);
            return ActionResult.Ok($"{server.Id} signalé comme compromis.");
        });

        public ActionResult Isolate(string serverId) => Act(() => isolation.Isolate(serverId));

        public ActionResult Reconnect(string serverId) => Act(() => isolation.Reconnect(serverId));

        public ActionResult ProtectBackup() => Act(() => backup.ProtectBackup());

        public ActionResult Restore(string serverId) => Act(() => backup.Restore(serverId));

        // Bouton « Vérifier » : termine la mission, le moteur donne le résultat.
        public CyberResult Verify()
        {
            if (Result != null)
            {
                return Result;
            }

            CyberResult result = evaluator.Evaluate(ErrorCount);
            Finish(result);
            return result;
        }

        public CyberSnapshot GetSnapshot()
        {
            List<ServerSnapshot> servers = infrastructure.GetAllServers()
                .Select(s => new ServerSnapshot(s.Id, s.State, s.Security, s.IsConnected))
                .ToList();

            return new CyberSnapshot(simulator.CurrentTick, servers, backup.GetBackupState());
        }

        // Règles communes à toutes les actions : mission en cours + comptage des erreurs.
        private ActionResult Act(Func<ActionResult> action)
        {
            if (!started)
            {
                return ActionResult.Refused("La mission n'a pas commencé.");
            }

            if (IsFinished)
            {
                return ActionResult.Refused("La mission est terminée.");
            }

            ActionResult result = action();

            if (result.IsTechnicianError)
            {
                ErrorCount++;
            }

            return result;
        }

        private void Finish(CyberResult result)
        {
            Result = result;
            EventRaised(new CyberEvent(simulator.CurrentTick, "FIN — " + result.Message));
        }
    }
}
