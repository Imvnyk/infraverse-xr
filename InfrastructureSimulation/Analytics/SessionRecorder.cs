using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using InfraVerseXR.Core;

namespace InfraVerseXR.Analytics
{
    public class SessionRecorder
    {
        public string ExportSession(
            string scenario,
            MissionMetrics metrics,
            EventLogger logger,
            InfrastructureManager infrastructure)
        {
            string sessionId = Guid.NewGuid().ToString("N");

            var session = new
            {
                sessionId = sessionId,

                scenario = scenario,

                date = DateTime.UtcNow.ToString("O"),

                completed = metrics.IsCompleted,

                metrics = new
                {
                    diagnosisTimeSeconds =
                        metrics.DiagnosisTime,

                    resolutionTimeSeconds =
                        metrics.ResolutionTime,

                    diagnosisTicks =
                        metrics.DiagnosisTicks,

                    resolutionTicks =
                        metrics.ResolutionTicks,

                    stopwatchFrequency =
                        MissionMetrics.TicksPerSecond,

                    wrongAttempts =
                        metrics.WrongAttempts,

                    affectedServices =
                        metrics.AffectedServices
                },

                servers = infrastructure
                    .GetAllServers()
                    .Select(server => new
                    {
                        id = server.Id,

                        name = server.Name,

                        state = server.State.ToString(),

                        security = server.Security.ToString(),

                        isConnected = server.IsConnected,

                        isIsolated = server.IsIsolated
                    })
                    .ToArray(),

                events = logger
                    .GetEvents()
                    .Select(missionEvent => new
                    {
                        timestampSeconds =
                            missionEvent.Timestamp,

                        message =
                            missionEvent.Message
                    })
                    .ToArray()
            };

            JsonSerializerOptions options =
                new JsonSerializerOptions
                {
                    WriteIndented = true
                };

            string json =
                JsonSerializer.Serialize(session, options);

            string folder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "Sessions"
            );

            Directory.CreateDirectory(folder);

            string fileName =
                $"session_{sessionId}.json";

            string filePath =
                Path.Combine(folder, fileName);

            File.WriteAllText(filePath, json);

            return filePath;
        }
    }
}
