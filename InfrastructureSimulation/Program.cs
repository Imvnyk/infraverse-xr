using System;
using InfraVerseXR.Core;
using InfraVerseXR.Infrastructure;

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

simulator.OnFailure += message =>
{
    Console.WriteLine(message);
};

recovery.OnRecovery += message =>
{
    Console.WriteLine(message);
};

void DisplayServers()
{
    foreach (ServerNode server in infrastructure.GetAllServers())
    {
        Console.WriteLine($"{server.Name}: {server.State}");
    }
}

Console.WriteLine("=== InfraVerse XR ===");

DisplayServers();

Console.WriteLine("\n=== Incident Detected ===");

simulator.TriggerFailure("DB");

DisplayServers();

Console.WriteLine("\n=== Recovery Operation ===");

recovery.RestoreServer("DB");

DisplayServers();