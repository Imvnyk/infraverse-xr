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

void DisplayServers()
{
    foreach (ServerNode server in infrastructure.GetAllServers())
    {
        Console.WriteLine($"{server.Name}: {server.State}");
    }
}

Console.WriteLine("=== InfraVerse XR ===");

DisplayServers();

Console.WriteLine("\n=== Database Failure ===");

infrastructure.GetServer("DB")
    .SetState(ServerState.Offline);

graph.UpdateStates();

DisplayServers();

Console.WriteLine("\n=== Database Recovery ===");

infrastructure.GetServer("DB")
    .SetState(ServerState.Running);

graph.UpdateStates();

DisplayServers();