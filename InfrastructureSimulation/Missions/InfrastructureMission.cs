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

        public MissionMetrics Metrics { get; private set; }
        public int WrongAttempts => Metrics.WrongAttempts; 

        public event Action<string> OnMissionMessage =
            delegate { };

        public InfrastructureMission(
            InfrastructureManager infrastructure,
            FailureSimulator simulator,
            RecoveryManager recovery)
        {
            this.infrastructure = infrastructure;
            this.simulator = simulator;
            this.recovery = recovery;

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

    simulator.TriggerFailure("DB");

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

    State = MissionState.Diagnosing;

    if (serverId != "DB")
    {
        Metrics.RecordWrongAttempt();

        OnMissionMessage.Invoke(
            "[WARNING] Incorrect diagnosis.");

        return false;
    }

    Metrics.RecordDiagnosis();

    State = MissionState.Recovering;

    OnMissionMessage.Invoke(
        "[SUCCESS] Root cause identified.");

    return true;
}

        public bool RecoverInfrastructure()
{
    if (State != MissionState.Recovering)
    {
        return false;
    }

    bool restored = recovery.RestoreServer("DB");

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