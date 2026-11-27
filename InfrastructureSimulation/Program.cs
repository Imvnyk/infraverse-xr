using InfraVerseXR.Analytics;
using System;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;
using InfraVerseXR.Missions;

InfrastructureManager infrastructure =
    new InfrastructureManager();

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
    new FailureSimulator(infrastructure, graph);

RecoveryManager recovery =
    new RecoveryManager(infrastructure, graph);

InfrastructureMission mission =
    new InfrastructureMission(
        infrastructure,
        simulator,
        recovery);

EventLogger logger = new EventLogger();

void HandleMessage(string message)
{
    Console.WriteLine(message);
    logger.Log(message);
}

simulator.OnFailure += HandleMessage;
recovery.OnRecovery += HandleMessage;
mission.OnMissionMessage += HandleMessage;

void DisplayServers()
{
    foreach (ServerNode server in
        infrastructure.GetAllServers())
    {
        Console.WriteLine($"{server.Name}: {server.State}");
    }
}

Console.WriteLine("=== InfraVerse XR ===");
Console.WriteLine("Press ENTER to start the mission.");

Console.ReadLine();

logger.Start();

logger.Log("[INFO] Mission started.");

mission.StartMission();
logger.Stop();

DisplayServers();

while (mission.State == MissionState.IncidentDetected ||
       mission.State == MissionState.Diagnosing)
{
    Console.WriteLine("\nWhich server caused the failure?");
    Console.WriteLine("WEB / API / DB / BACKUP");

    string choice = (Console.ReadLine() ?? "")
        .Trim().ToUpperInvariant();

    mission.DiagnoseServer(choice);
}

Console.WriteLine("\nPress ENTER to restore the database.");

Console.ReadLine();

mission.RecoverInfrastructure();

DisplayServers();

Console.WriteLine($"\nMission status: {mission.State}");
Console.WriteLine($"Wrong attempts: {mission.WrongAttempts}");

Console.WriteLine("\n=== PERFORMANCE REPORT ===");

Console.WriteLine(
    $"Diagnosis time: {mission.Metrics.DiagnosisTime:F2} seconds");

Console.WriteLine(
    $"Resolution time: {mission.Metrics.ResolutionTime:F2} seconds");

Console.WriteLine(
    $"Wrong attempts: {mission.Metrics.WrongAttempts}");

Console.WriteLine(
    $"Affected services: {mission.Metrics.AffectedServices}");

Console.WriteLine(
    $"Mission completed: {mission.Metrics.IsCompleted}");

Console.WriteLine("\n=== EVENT HISTORY ===");

foreach (MissionEvent missionEvent in logger.GetEvents())
{
    Console.WriteLine(
        $"[{missionEvent.Timestamp:F2}s] {missionEvent.Message}"
    );
}