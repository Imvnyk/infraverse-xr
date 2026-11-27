using System;
using InfraVerseXR.Core;

InfrastructureManager infrastructure =
    new InfrastructureManager();

infrastructure.AddServer(
    new ServerNode("WEB", "Web Server")
);

infrastructure.AddServer(
    new ServerNode("API", "API Server")
);

infrastructure.AddServer(
    new ServerNode("DB", "Database Server")
);

infrastructure.AddServer(
    new ServerNode("BACKUP", "Backup Server")
);

Console.WriteLine("=== InfraVerse XR ===");

foreach (ServerNode server in infrastructure.GetAllServers())
{
    Console.WriteLine($"{server.Name}: {server.State}");
}

Console.WriteLine("\n=== Database Failure ===");

infrastructure.GetServer("DB").SetState(ServerState.Offline);

foreach (ServerNode server in infrastructure.GetAllServers())
{
    Console.WriteLine($"{server.Name}: {server.State}");
}