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

        public int WrongAttempts { get; private set; }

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
            WrongAttempts = 0;
        }

        public void StartMission()
        {
            if (State != MissionState.Ready)
            {
                return;
            }

            simulator.TriggerFailure("DB");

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
                WrongAttempts++;

                OnMissionMessage.Invoke(
                    "[WARNING] Incorrect diagnosis.");

                return false;
            }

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