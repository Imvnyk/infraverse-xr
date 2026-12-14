using System;
using System.Collections.Generic;
using System.Linq;
using InfraVerseXR.Analytics;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;

namespace InfraVerseXR.Cyber
{
    // LA FAÇADE : la seule classe que M4 (Unity) appelle.
    // Elle relie les morceaux du moteur, compte les erreurs,
    // garde le journal et calcule les métriques du rapport.
    public class CyberScenario : ICyberScenario
    {
        private readonly InfrastructureManager infrastructure;
        private readonly DependencyGraph graph;
        private readonly CyberScenarioConfig config;
        private readonly CyberIncidentSimulator simulator;
        private readonly NetworkIsolation isolation;
        private readonly BackupRecovery backup;
        private readonly CyberEvaluator evaluator;
        private readonly CyberAdvisor advisor;

        // Temps réel, erreurs, diagnostic, services affectés : MissionMetrics de M1.
        private readonly MissionMetrics metrics = new MissionMetrics();

        private readonly HashSet<string> flagged = new HashSet<string>();
        private readonly List<CyberEvent> journal = new List<CyberEvent>();

        // Suivi pour le rapport (avant / après, pire moment).
        private readonly Dictionary<string, SecurityState> worstSecurity = new Dictionary<string, SecurityState>();
        private readonly HashSet<string> everCompromised = new HashSet<string>();
        private readonly HashSet<string> everEncrypted = new HashSet<string>();
        private int maxServicesAffected;
        private int detectionTick = -1;
        private double detectionSeconds = -1;
        private int containmentTick = -1;
        private double containmentSeconds = -1;
        private int recoveryTick = -1;
        private double recoverySeconds = -1;

        private int hintsUsed;
        private bool started;

        public event Action<CyberEvent> EventRaised = delegate { };

        public int ErrorCount => metrics.WrongAttempts;

        public int HintsUsed => hintsUsed;

        public bool IsStarted => started;

        public CyberScenarioConfig Config => config;

        public CyberResult? Result { get; private set; }

        public bool IsFinished => Result != null;

        public IReadOnlyList<CyberEvent> Events => journal.AsReadOnly();

        public CyberScenario(
            InfrastructureManager infrastructure,
            DependencyGraph graph,
            CyberScenarioConfig? config = null)
        {
            config ??= new CyberScenarioConfig();
            this.infrastructure = infrastructure;
            this.graph = graph;
            this.config = config;

            var recovery = new RecoveryManager(infrastructure, graph);   // code de M1
            simulator = new CyberIncidentSimulator(infrastructure, graph, config);
            isolation = new NetworkIsolation(infrastructure, recovery, simulator);
            backup = new BackupRecovery(infrastructure, recovery, simulator);
            evaluator = new CyberEvaluator(infrastructure, backup, config);
            advisor = new CyberAdvisor(infrastructure, backup, config);

            // Tous les événements remontent par une seule porte.
            simulator.EventRaised += Record;
            isolation.EventRaised += Record;
            backup.EventRaised += Record;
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

        // Démarre la mission. Rappeler Start() rejoue une mission neuve sur la même infrastructure :
        // tous les serveurs reviennent à Running / Healthy / connecté.
        public void Start()
        {
            infrastructure.ResetAll();
            graph.UpdateStates();

            started = true;
            hintsUsed = 0;
            Result = null;
            flagged.Clear();
            journal.Clear();
            worstSecurity.Clear();
            everCompromised.Clear();
            everEncrypted.Clear();
            maxServicesAffected = 0;
            detectionTick = containmentTick = recoveryTick = -1;
            detectionSeconds = containmentSeconds = recoverySeconds = -1;

            metrics.Start();          // chrono de M1 : t = 0
            simulator.Start();
            Track();
        }

        public void Tick()
        {
            if (!started || IsFinished)
            {
                return;
            }

            simulator.Tick();
            Track();

            CyberResult? end = evaluator.CheckAutomaticEnd(simulator.CurrentTick, ErrorCount);
            if (end != null)
            {
                Finish(end);
            }
        }

        // Signaler un serveur comme compromis. Signaler un serveur sain = faux positif.
        public ActionResult FlagCompromised(string serverId) => Act(() =>
        {
            ActionResult result = CheckAndFlag(serverId);

            CyberEventType type = result.Accepted ? CyberEventType.Flag
                : result.IsTechnicianError ? CyberEventType.Error
                : CyberEventType.Refused;
            Record(new CyberEvent(simulator.CurrentTick, type, serverId, result.Message));

            return result;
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

        // Bouton « Conseil » : la prochaine bonne action. Chaque conseil coûte des points (ScoreCalculator).
        public CyberHint RequestHint()
        {
            if (!started)
            {
                return new CyberHint(CyberHintAction.None, "", "Démarrez d'abord la mission.");
            }

            if (IsFinished)
            {
                return new CyberHint(CyberHintAction.None, "", "La mission est terminée : consultez le rapport.");
            }

            CyberHint hint = advisor.Advise(flagged);
            hintsUsed++;
            Record(new CyberEvent(simulator.CurrentTick, CyberEventType.Hint, hint.ServerId, "CONSEIL — " + hint.Message));
            return hint;
        }

        // Aperçu du conseil, sans le compter (pour un tutoriel ou un mode « formateur »).
        public CyberHint PeekHint() =>
            !started || IsFinished
                ? new CyberHint(CyberHintAction.None, "", "")
                : advisor.Advise(flagged);

        // Note actuelle (définitive une fois la mission terminée).
        public int Score => ScoreCalculator.Compute(
            Result != null && Result.Outcome != CyberOutcome.Failure,
            ErrorCount, hintsUsed, TimePenalty());

        public CyberSnapshot GetSnapshot()
        {
            List<ServerSnapshot> servers = infrastructure.GetAllServers()
                .Select(s => new ServerSnapshot(s.Id, s.State, s.Security, s.IsConnected))
                .ToList();

            return new CyberSnapshot(simulator.CurrentTick, servers, backup.GetBackupState());
        }

        // Rapport pour le JSON de la RA : tout vient du journal et du suivi, rien d'inventé.
        public CyberReport BuildReport()
        {
            var report = new CyberReport
            {
                result = Result != null ? Result.Outcome.ToString() : "InProgress",
                resultMessage = Result != null ? Result.Message : "",
                rating = Result != null
                    ? ScoreCalculator.Rating(Result.Outcome != CyberOutcome.Failure, Score)
                    : "",
                durationTicks = simulator.CurrentTick,
                durationSeconds = IsFinished ? metrics.ResolutionTime : metrics.ElapsedSeconds,
            };

            foreach (ServerNode server in infrastructure.GetAllServers())
            {
                report.servers.Add(new CyberServerReport
                {
                    id = server.Id,
                    securityWorst = WorstOf(server.Id).ToString(),
                    securityFinal = server.Security.ToString(),
                    stateFinal = server.State.ToString(),
                    network = server.IsConnected ? "Connected" : "Isolated",
                });
            }

            report.backup.state = backup.GetBackupState().ToString();

            report.metrics.detectionTick = detectionTick;
            report.metrics.detectionSeconds = detectionSeconds;
            report.metrics.containmentTick = containmentTick;
            report.metrics.containmentSeconds = containmentSeconds;
            report.metrics.recoveryTick = recoveryTick;
            report.metrics.recoverySeconds = recoverySeconds;
            report.metrics.errors = ErrorCount;
            report.metrics.serversCompromised = everCompromised.Count;
            report.metrics.serversEncrypted = everEncrypted.Count;
            report.metrics.servicesAffected = metrics.AffectedServices;
            report.metrics.hintsUsed = hintsUsed;
            report.metrics.score = Result != null ? Score : 0;

            foreach (CyberEvent e in journal)
            {
                report.events.Add(new CyberEventReport
                {
                    tick = e.Tick,
                    t = e.Seconds,
                    type = e.Type.ToString(),
                    serverId = e.ServerId,
                    message = e.Message,
                });
            }

            return report;
        }

        private ActionResult CheckAndFlag(string serverId)
        {
            if (!infrastructure.TryGetServer(serverId, out ServerNode? server) || server == null)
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

            // Premier signalement correct = temps de détection.
            if (detectionTick < 0)
            {
                metrics.RecordDiagnosis();   // M1
                detectionTick = simulator.CurrentTick;
                detectionSeconds = metrics.DiagnosisTime;
            }

            return ActionResult.Ok($"{server.Id} signalé comme compromis.");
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
                metrics.RecordWrongAttempt();   // M1
            }

            Track();
            return result;
        }

        // Chaque événement : horodaté par le chrono de M1, gardé dans le journal, puis transmis.
        private void Record(CyberEvent e)
        {
            CyberEvent stamped = e.WithSeconds(metrics.ElapsedSeconds);
            journal.Add(stamped);

            if (e.Type == CyberEventType.Compromised) everCompromised.Add(e.ServerId);
            if (e.Type == CyberEventType.Encrypted) everEncrypted.Add(e.ServerId);

            EventRaised(stamped);
        }

        // Après chaque tick et chaque action : pire état, services affectés, confinement.
        private void Track()
        {
            foreach (ServerNode server in infrastructure.GetAllServers())
            {
                if (Severity(server.Security) > Severity(WorstOf(server.Id)))
                {
                    worstSecurity[server.Id] = server.Security;
                }
            }

            int affected = infrastructure.GetAllServers()
                .Count(s => s.Id != BackupRecovery.BackupId && s.State != ServerState.Running);
            if (affected > maxServicesAffected)
            {
                maxServicesAffected = affected;
                metrics.RecordAffectedServices(affected);   // M1
            }

            bool infectedStillConnected = infrastructure.GetAllServers()
                .Any(s => s.IsConnected && Severity(s.Security) > 0);
            if (containmentTick < 0 && !infectedStillConnected)
            {
                containmentTick = simulator.CurrentTick;
                containmentSeconds = metrics.ElapsedSeconds;
            }
        }

        private void Finish(CyberResult result)
        {
            Result = result;
            metrics.Finish(result.Outcome != CyberOutcome.Failure);   // M1 : arrête le chrono

            if (result.Outcome != CyberOutcome.Failure)
            {
                recoveryTick = simulator.CurrentTick;
                recoverySeconds = metrics.ResolutionTime;
            }

            Record(new CyberEvent(simulator.CurrentTick, CyberEventType.End, "", "FIN — " + result.Message));
        }

        // Lenteur : au-delà du tick de référence (6, le bon parcours), 2 points par tick avant le confinement.
        private int TimePenalty()
        {
            const int referenceTick = 6;
            int tick = containmentTick >= 0 ? containmentTick : simulator.CurrentTick;
            return 2 * Math.Max(0, tick - referenceTick);
        }

        private SecurityState WorstOf(string serverId) =>
            worstSecurity.TryGetValue(serverId, out SecurityState state) ? state : SecurityState.Healthy;

        // Healthy / Restored = 0 (sain), Compromised = 1, Encrypted = 2.
        private static int Severity(SecurityState state) =>
            state == SecurityState.Encrypted ? 2
            : state == SecurityState.Compromised ? 1
            : 0;
    }
}
