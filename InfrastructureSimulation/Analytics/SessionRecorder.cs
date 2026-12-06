using System;
using InfraVerseXR.Core;

namespace InfraVerseXR.Analytics
{
    public class SessionRecorder
    {
        public InfrastructureReport BuildReport(
            MissionMetrics metrics,
            EventLogger logger,
            InfrastructureManager infrastructure)
        {
            InfrastructureReport report =
                new InfrastructureReport();

            report.sessionId =
                Guid.NewGuid().ToString("N");

            report.date =
                DateTime.UtcNow.ToString("O");

            report.durationSeconds =
                metrics.ResolutionTime;

            // Mission result
            if (!metrics.IsCompleted)
            {
                report.result = "Failure";

                report.resultMessage =
                    "Infrastructure restoration failed.";
            }
            else if (metrics.WrongAttempts > 0)
            {
                report.result = "PartialSuccess";

                report.resultMessage =
                    "Infrastructure restored with errors.";
            }
            else
            {
                report.result = "Success";

                report.resultMessage =
                    "Infrastructure restored without errors.";
            }

            // Performance metrics
            report.metrics.detectionSeconds =
                metrics.DiagnosisTime;

            report.metrics.recoverySeconds =
                metrics.IsCompleted
                    ? metrics.ResolutionTime
                    : -1;

            report.metrics.diagnosisStopwatchTicks =
                metrics.DiagnosisTicks;

            report.metrics.resolutionStopwatchTicks =
                metrics.ResolutionTicks;

            report.metrics.stopwatchFrequency =
                MissionMetrics.TicksPerSecond;

            report.metrics.errors =
                metrics.WrongAttempts;

            report.metrics.servicesAffected =
                metrics.AffectedServices;

            // Final server states
            foreach (ServerNode server
                in infrastructure.GetAllServers())
            {
                report.servers.Add(
                    new InfrastructureServerReport
                    {
                        id = server.Id,
                        name = server.Name,

                        securityWorst =
                            server.Security.ToString(),

                        securityFinal =
                            server.Security.ToString(),

                        stateFinal =
                            server.State.ToString(),

                        network = server.IsConnected
                            ? "Connected"
                            : "Isolated"
                    });
            }

            // Event history
            foreach (MissionEvent missionEvent
                in logger.GetEvents())
            {
                report.events.Add(
                    new InfrastructureEventReport
                    {
                        tick = -1,

                        t = missionEvent.Timestamp,

                        type = GetEventType(
                            missionEvent.Message),

                        serverId = "",

                        message = missionEvent.Message
                    });
            }

            return report;
        }

        private string GetEventType(string message)
        {
            if (message.StartsWith("[MISSION COMPLETE]"))
                return "End";

            if (message.StartsWith("[MISSION FAILED]"))
                return "End";

            if (message.StartsWith("[ERROR]"))
                return "Error";

            if (message.StartsWith("[WARNING]"))
                return "Warning";

            if (message.StartsWith("[SUCCESS]"))
                return "Success";

            if (message.StartsWith("[MISSION]"))
                return "Mission";

            return "Info";
        }
    }
}