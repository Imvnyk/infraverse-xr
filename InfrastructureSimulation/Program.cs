using System.IO;
using System.Text.Json;
using System;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;
using InfraVerseXR.Missions;
using InfraVerseXR.Analytics;

// Initialize infrastructure
InfrastructureManager infrastructure = new InfrastructureManager();

// Create servers
infrastructure.AddServer(new ServerNode("WEB", "Web Server"));
infrastructure.AddServer(new ServerNode("API", "API Server"));
infrastructure.AddServer(new ServerNode("DB", "Database Server"));
infrastructure.AddServer(new ServerNode("BACKUP", "Backup Server"));

// Configure dependencies
DependencyGraph graph = new DependencyGraph(infrastructure);

graph.AddDependency("WEB", "API");
graph.AddDependency("API", "DB");

// Initialize failure simulator
FailureSimulator failureSimulator =
    new FailureSimulator(infrastructure, graph);

// Initialize recovery manager
RecoveryManager recoveryManager =
    new RecoveryManager(infrastructure, graph);

// Initialize mission
InfrastructureMission mission =
    new InfrastructureMission(
        infrastructure,
        failureSimulator,
        recoveryManager
    );

// Initialize event logger
EventLogger logger = new EventLogger(mission.Metrics);

// Display and record messages
void HandleMessage(string message)
{
    Console.WriteLine(message);
    logger.Log(message);
}

// Subscribe to events
failureSimulator.OnFailure += HandleMessage;
recoveryManager.OnRecovery += HandleMessage;
mission.OnMissionMessage += HandleMessage;

// Display infrastructure status
void DisplayServers()
{
    Console.WriteLine("\n=== INFRASTRUCTURE STATUS ===");

    foreach (ServerNode server in infrastructure.GetAllServers())
    {
        Console.WriteLine(
            $"{server.Id} | {server.Name} | " +
            $"{server.State} | {server.Security}"
        );
    }
}

// Start application
Console.WriteLine("=== InfraVerse XR ===");
Console.WriteLine("Press ENTER to start the mission.");

Console.ReadLine();

// Start event history
logger.Start();
logger.Log("[INFO] Mission started.");

// Start mission and shared timer
mission.StartMission();

DisplayServers();

// Diagnosis phase
while (
    mission.State == MissionState.IncidentDetected ||
    mission.State == MissionState.Diagnosing
)
{
    Console.WriteLine("\nIdentify the failed server:");
    Console.WriteLine("WEB / API / DB / BACKUP");

    Console.Write("Your choice: ");

    string choice = (Console.ReadLine() ?? "")
        .Trim()
        .ToUpperInvariant();

    mission.DiagnoseServer(choice);
}

// Recovery phase
if (mission.State == MissionState.Recovering)
{
    Console.WriteLine(
        "\nPress ENTER to restore the infrastructure."
    );

    Console.ReadLine();

    mission.RecoverInfrastructure();
}

// Final infrastructure status
DisplayServers();

// Performance report
Console.WriteLine("\n=== PERFORMANCE REPORT ===");

Console.WriteLine(
    $"Diagnosis time: {mission.Metrics.DiagnosisTime:F2}s"
);

Console.WriteLine(
    $"Resolution time: {mission.Metrics.ResolutionTime:F2}s"
);

Console.WriteLine(
    $"Wrong attempts: {mission.Metrics.WrongAttempts}"
);

Console.WriteLine(
    $"Affected services: {mission.Metrics.AffectedServices}"
);

Console.WriteLine(
    $"Mission completed: {mission.Metrics.IsCompleted}"
);

// Event history
Console.WriteLine("\n=== EVENT HISTORY ===");

foreach (MissionEvent missionEvent in logger.GetEvents())
{
    Console.WriteLine(
        $"[{missionEvent.Timestamp:F2}s] {missionEvent.Message}"
    );
}
// Build intervention report
SessionRecorder recorder = new SessionRecorder();

InfrastructureReport report =
    recorder.BuildReport(
        mission.Metrics,
        logger,
        infrastructure
    );

// Serialize report
JsonSerializerOptions options =
    new JsonSerializerOptions
    {
        IncludeFields = true,
        WriteIndented = true
    };

string json =
    JsonSerializer.Serialize(report, options);

// Create sessions folder
string folder = Path.Combine(
    Directory.GetCurrentDirectory(),
    "Sessions"
);

Directory.CreateDirectory(folder);

// Export report
string sessionPath = Path.Combine(
    folder,
    $"session_{report.sessionId}.json"
);

File.WriteAllText(sessionPath, json);

Console.WriteLine("\n=== SESSION EXPORT ===");

Console.WriteLine(
    $"Session successfully exported: {sessionPath}"
);

Console.WriteLine(
    $"Intervention result: {report.result}"
);