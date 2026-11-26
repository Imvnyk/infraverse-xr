using System;
using InfraVerseXR.Core;

ServerNode web = new ServerNode("WEB", "Web Server");
ServerNode api = new ServerNode("API", "API Server");
ServerNode db = new ServerNode("DB", "Database Server");
ServerNode backup = new ServerNode("BACKUP", "Backup Server");

Console.WriteLine("=== InfraVerse XR ===");
Console.WriteLine();

Console.WriteLine($"{web.Name}: {web.State}");
Console.WriteLine($"{api.Name}: {api.State}");
Console.WriteLine($"{db.Name}: {db.State}");
Console.WriteLine($"{backup.Name}: {backup.State}");

Console.WriteLine("\n=== Simulating Database Failure ===");

db.SetState(ServerState.Offline);

Console.WriteLine($"{db.Name}: {db.State}");

Console.WriteLine("\n=== Restoring Database ===");

db.SetState(ServerState.Running);

Console.WriteLine($"{db.Name}: {db.State}");