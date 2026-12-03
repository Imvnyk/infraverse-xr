using InfraVerseXR.Core;
using InfraVerseXR.Cyber;
using InfraVerseXR.Infrastructure;

namespace InfrastructureSimulation.Tests;

// Monte le scénario 2 comme Program.cs de M1 : 4 serveurs, WEB -> API -> DB.
public class TestScenario
{
    public InfrastructureManager Infrastructure { get; } = new();
    public DependencyGraph Graph { get; }
    public RecoveryManager Recovery { get; }
    public CyberIncidentSimulator Simulator { get; }
    public NetworkIsolation Isolation { get; }
    public BackupRecovery Backup { get; }

    public TestScenario(CyberScenarioConfig? config = null)
    {
        Infrastructure.AddServer(new ServerNode("WEB", "Web Server"));
        Infrastructure.AddServer(new ServerNode("API", "API Server"));
        Infrastructure.AddServer(new ServerNode("DB", "Database Server"));
        Infrastructure.AddServer(new ServerNode("BACKUP", "Backup Server"));

        Graph = new DependencyGraph(Infrastructure);
        Graph.AddDependency("WEB", "API");
        Graph.AddDependency("API", "DB");

        Recovery = new RecoveryManager(Infrastructure, Graph);
        Simulator = new CyberIncidentSimulator(Infrastructure, Graph, config ?? new CyberScenarioConfig());
        Isolation = new NetworkIsolation(Infrastructure, Recovery, Simulator);
        Backup = new BackupRecovery(Infrastructure, Recovery, Simulator);
    }

    public ServerNode Server(string id) => Infrastructure.GetServer(id);

    public void RunUntil(int tick)
    {
        while (Simulator.CurrentTick < tick)
        {
            Simulator.Tick();
        }
    }
}
