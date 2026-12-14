using InfraVerseXR.Analytics;
using System;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;

namespace InfraVerseXR.Missions
{
    public class InfrastructureMission
    {
        private InfrastructureManager infrastructure;
        private FailureSimulator simulator;
        private RecoveryManager recovery;

        public MissionState State { get; private set; }

        // Serveur qui tombe en panne au démarrage (DB par défaut, comme dans le cahier des charges).
        public string FailedServerId { get; }

        public MissionMetrics Metrics { get; private set; }
        public int WrongAttempts => Metrics.WrongAttempts; 

        public event Action<string> OnMissionMessage =
            delegate { };

        public InfrastructureMission(
            InfrastructureManager infrastructure,
            FailureSimulator simulator,
            RecoveryManager recovery,
            string failedServerId = "DB")
        {
            this.infrastructure = infrastructure;
            this.simulator = simulator;
            this.recovery = recovery;

            if (!infrastructure.Contains(failedServerId))
            {
                throw new ArgumentException(
                    "Unknown server: " + failedServerId,
                    nameof(failedServerId));
            }

            FailedServerId = failedServerId;

            State = MissionState.Ready;
            Metrics = new MissionMetrics();
        }

public void StartMission()
{
    if (State != MissionState.Ready)
    {
        return;
    }

    Metrics.Start();

    simulator.TriggerFailure(FailedServerId);

    int affectedServices = 0;

    foreach (ServerNode server in
        infrastructure.GetAllServers())
    {
        if (server.State != ServerState.Running)
        {
            affectedServices++;
        }
    }

    Metrics.RecordAffectedServices(affectedServices);

    State = MissionState.IncidentDetected;

    OnMissionMessage.Invoke(
        "[MISSION] Investigate the infrastructure failure.");
}

public bool DiagnoseServer(string serverId)
{
    if (State != MissionState.IncidentDetected &&
        State != MissionState.Diagnosing)
    {
        return false;
    }

    // Identifiant inconnu (faute de frappe, bouton mal câblé) : refusé, sans compter d'erreur.
    if (!infrastructure.Contains(serverId))
    {
        OnMissionMessage.Invoke(
            $"[WARNING] Unknown server: {serverId}.");

        return false;
    }

    State = MissionState.Diagnosing;

    if (serverId != FailedServerId)
    {
        Metrics.RecordWrongAttempt();

        OnMissionMessage.Invoke(
            $"[WARNING] Incorrect diagnosis: {serverId} is not the root cause.");

        return false;
    }

    Metrics.RecordDiagnosis();

    State = MissionState.Recovering;

    OnMissionMessage.Invoke(
        $"[SUCCESS] Root cause identified: {serverId}.");

    return true;
}

        public bool RecoverInfrastructure()
{
    if (State != MissionState.Recovering)
    {
        return false;
    }

    bool restored = recovery.RestoreServer(FailedServerId);

    HealthCheck healthCheck = new HealthCheck();

    foreach (ServerNode server in
        infrastructure.GetAllServers())
    {
        if (!healthCheck.IsHealthy(server))
        {
            restored = false;
        }
    }

    Metrics.Finish(restored);

    if (restored)
    {
        State = MissionState.Completed;

        OnMissionMessage.Invoke(
            "[MISSION COMPLETE] Infrastructure restored.");

        return true;
    }

    State = MissionState.Failed;

    OnMissionMessage.Invoke(
        "[MISSION FAILED] Recovery unsuccessful.");

    return false;
}
    }
}