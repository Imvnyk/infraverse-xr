using InfraVerseXR.Core;
using InfraVerseXR.Cyber;
using InfraVerseXR.Infrastructure;

namespace InfrastructureSimulation.Tests;

public class CyberIncidentSimulatorTests
{
    // Même infrastructure que Program.cs de M1.
    private static (InfrastructureManager, CyberIncidentSimulator) CreateScenario()
    {
        var infrastructure = new InfrastructureManager();
        infrastructure.AddServer(new ServerNode("WEB", "Web Server"));
        infrastructure.AddServer(new ServerNode("API", "API Server"));
        infrastructure.AddServer(new ServerNode("DB", "Database Server"));
        infrastructure.AddServer(new ServerNode("BACKUP", "Backup Server"));

        var graph = new DependencyGraph(infrastructure);
        graph.AddDependency("WEB", "API");
        graph.AddDependency("API", "DB");

        var simulator = new CyberIncidentSimulator(
            infrastructure, graph, new CyberScenarioConfig());

        return (infrastructure, simulator);
    }

    private static void RunUntil(CyberIncidentSimulator simulator, int tick)
    {
        while (simulator.CurrentTick < tick)
        {
            simulator.Tick();
        }
    }

    // Test 1 : sans action, BACKUP est compromis au tick 15 et chiffré au tick 19.
    [Fact]
    public void WithoutAction_BackupIsEncryptedAtTick19()
    {
        var (infrastructure, simulator) = CreateScenario();
        simulator.Start();

        RunUntil(simulator, 18);
        Assert.Equal(15, simulator.GetCompromisedAtTick("BACKUP"));
        Assert.Equal(SecurityState.Compromised, infrastructure.GetServer("BACKUP").Security);

        simulator.Tick(); // tick 19
        Assert.Equal(SecurityState.Encrypted, infrastructure.GetServer("BACKUP").Security);
    }

    // Calendrier calculé à la main (étape 01).
    [Theory]
    [InlineData("WEB", 0)]
    [InlineData("API", 5)]
    [InlineData("DB", 10)]
    [InlineData("BACKUP", 15)]
    public void WithoutAction_EachServerIsCompromisedOnSchedule(string id, int expectedTick)
    {
        var (_, simulator) = CreateScenario();
        simulator.Start();

        RunUntil(simulator, 20);

        Assert.Equal(expectedTick, simulator.GetCompromisedAtTick(id));
    }

    // Alertes progressives : tick 0 (connexions sortantes), tick 2 (fichiers .locked).
    [Fact]
    public void Alerts_AreRaisedAtTick0AndTick2()
    {
        var (_, simulator) = CreateScenario();
        var alerts = new List<CyberEvent>();
        simulator.EventRaised += e =>
        {
            if (e.Message.StartsWith("ALERTE")) alerts.Add(e);
        };

        simulator.Start();
        RunUntil(simulator, 3);

        Assert.Equal(2, alerts.Count);
        Assert.Equal(0, alerts[0].Tick);
        Assert.Contains("connexions sortantes", alerts[0].Message);
        Assert.Equal(2, alerts[1].Tick);
        Assert.Contains(".locked", alerts[1].Message);
    }
}
