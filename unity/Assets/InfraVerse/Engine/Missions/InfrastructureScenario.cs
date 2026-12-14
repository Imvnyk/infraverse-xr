using System;
using System.Collections.Generic;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;
using InfraVerseXR.Analytics;

namespace InfraVerseXR.Missions
{
    public class InfrastructureScenario
    {
        private readonly InfrastructureManager infrastructure;
        private readonly InfrastructureMission mission;
        private readonly EventLogger logger;

        private InfrastructureReport? finalReport;

        private int hintsUsed;

        public event Action<string> OnMessage =
            delegate { };

        public event Action OnStateChanged =
            delegate { };

        public event Action<InfrastructureReport> OnFinished =
            delegate { };

        public MissionState State => mission.State;

        public MissionMetrics Metrics => mission.Metrics;

        public int ErrorCount => Metrics.WrongAttempts;

        public int HintsUsed => hintsUsed;

        public string FailedServerId => mission.FailedServerId;

        public bool IsFinished =>
            State == MissionState.Completed ||
            State == MissionState.Failed;

        // failedServerId : serveur en panne au démarrage (WEB, API, DB ou BACKUP ; DB par défaut).
        public InfrastructureScenario(string failedServerId = "DB")
        {
            infrastructure = new InfrastructureManager();

            infrastructure.AddServer(
                new ServerNode("WEB", "Web Server"));

            infrastructure.AddServer(
                new ServerNode("API", "API Server"));

            infrastructure.AddServer(
                new ServerNode("DB", "Database Server"));

            infrastructure.AddServer(
                new ServerNode("BACKUP", "Backup Server"));

            DependencyGraph graph =
                new DependencyGraph(infrastructure);

            graph.AddDependency("WEB", "API");
            graph.AddDependency("API", "DB");

            FailureSimulator simulator =
                new FailureSimulator(
                    infrastructure, graph);

            RecoveryManager recovery =
                new RecoveryManager(
                    infrastructure, graph);

            mission = new InfrastructureMission(
                infrastructure,
                simulator,
                recovery,
                failedServerId
            );

            logger = new EventLogger(mission.Metrics);

            simulator.OnFailure += HandleMessage;
            recovery.OnRecovery += HandleMessage;
            mission.OnMissionMessage += HandleMessage;
        }

        public void Start()
        {
            if (State != MissionState.Ready)
                return;

            logger.Start();

            HandleMessage("[INFO] Mission started.");

            mission.StartMission();

            OnStateChanged.Invoke();
        }

        public bool Diagnose(string serverId)
        {
            if (State != MissionState.IncidentDetected &&
                State != MissionState.Diagnosing)
                return false;

            bool result =
                mission.DiagnoseServer(serverId);

            OnStateChanged.Invoke();

            return result;
        }

        public bool Recover()
        {
            if (State != MissionState.Recovering)
                return false;

            bool result =
                mission.RecoverInfrastructure();

            OnStateChanged.Invoke();

            if (IsFinished)
            {
                OnFinished.Invoke(BuildReport());
            }

            return result;
        }

        // Bouton « Conseil » : chaque conseil coûte des points dans la note finale.
        public InfrastructureHint RequestHint()
        {
            InfrastructureHint hint = PeekHint();

            if (State == MissionState.Ready || IsFinished)
            {
                return hint;
            }

            hintsUsed++;
            HandleMessage("[HINT] " + hint.Message);
            return hint;
        }

        // Aperçu du conseil, sans le compter.
        public InfrastructureHint PeekHint()
        {
            switch (State)
            {
                case MissionState.Ready:
                    return new InfrastructureHint("", "Démarrez d'abord la mission.");

                case MissionState.IncidentDetected:
                case MissionState.Diagnosing:
                    return new InfrastructureHint(FailedServerId,
                        "Cherchez le serveur Offline : c'est la cause. Les serveurs Degraded ne sont que des victimes, " +
                        "ils dépendent de lui. Diagnostiquez " + FailedServerId + ".");

                case MissionState.Recovering:
                    return new InfrastructureHint(FailedServerId,
                        "La cause est identifiée : lancez la restauration. Les services dépendants repartiront d'eux-mêmes.");

                default:
                    return new InfrastructureHint("", "La mission est terminée : consultez le rapport.");
            }
        }

        // Note sur 100 (voir ScoreCalculator) : définitive une fois la mission terminée.
        public int Score => ScoreCalculator.Compute(
            Metrics.IsCompleted, ErrorCount, hintsUsed, SessionRecorder.DiagnosisTimePenalty(Metrics));

        public IReadOnlyList<ServerNode> GetServers()
        {
            return infrastructure.GetAllServers();
        }

        public IReadOnlyList<MissionEvent> GetEvents()
        {
            return logger.GetEvents();
        }

        public InfrastructureReport BuildReport()
        {
            if (!IsFinished)
            {
                throw new InvalidOperationException(
                    "The mission is not finished.");
            }

            if (finalReport == null)
            {
                SessionRecorder recorder =
                    new SessionRecorder();

                finalReport = recorder.BuildReport(
                    mission.Metrics,
                    logger,
                    infrastructure,
                    hintsUsed
                );
            }

            return finalReport;
        }

        private void HandleMessage(string message)
        {
            logger.Log(message);

            OnMessage.Invoke(message);
        }
    }
}