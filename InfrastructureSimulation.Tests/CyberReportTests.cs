using System.Text.Json;
using InfraVerseXR.Cyber;

namespace InfrastructureSimulation.Tests;

// Test 10 : le rapport JSON pour la RA.
public class CyberReportTests
{
    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    private static CyberScenario PlayGoodPath()
    {
        var scenario = CyberScenario.CreateDefault();
        scenario.Start();
        while (scenario.GetSnapshot().Tick < 6) scenario.Tick();

        scenario.FlagCompromised("WEB");
        scenario.FlagCompromised("API");
        scenario.Isolate("WEB");
        scenario.Isolate("API");
        scenario.ProtectBackup();
        scenario.Restore("WEB");
        scenario.Restore("API");
        scenario.Reconnect("API");
        scenario.Reconnect("WEB");
        scenario.Verify();
        return scenario;
    }

    [Fact]
    public void GoodPath_Report_HasAllFieldsAndComputedMetrics()
    {
        var report = PlayGoodPath().BuildReport();

        // Aller-retour JSON : tous les champs survivent (comme JsonUtility, via les champs publics).
        string json = JsonSerializer.Serialize(report, Json);
        var back = JsonSerializer.Deserialize<CyberReport>(json, Json)!;

        Assert.Equal("1.0", back.schemaVersion);
        Assert.Equal("Success", back.result);
        Assert.Equal(4, back.servers.Count);
        Assert.Equal("Protected", back.backup.state);

        var web = back.servers.Single(s => s.id == "WEB");
        Assert.Equal("Encrypted", web.securityWorst);   // avant : chiffré au tick 4
        Assert.Equal("Restored", web.securityFinal);    // après : restauré
        Assert.Equal("Connected", web.network);

        Assert.Equal(6, back.metrics.detectionTick);
        Assert.Equal(6, back.metrics.containmentTick);
        Assert.Equal(6, back.metrics.recoveryTick);
        Assert.Equal(0, back.metrics.errors);
        Assert.Equal(2, back.metrics.serversCompromised);   // WEB, API
        Assert.Equal(1, back.metrics.serversEncrypted);     // WEB
        Assert.True(back.metrics.servicesAffected >= 1);
        Assert.Contains("\"type\":\"Alert\"", json);         // états et types en texte
    }

    [Fact]
    public void Report_EventTimes_AreNonDecreasing()
    {
        var events = PlayGoodPath().BuildReport().events;

        Assert.NotEmpty(events);
        for (int i = 1; i < events.Count; i++)
        {
            Assert.True(events[i].tick >= events[i - 1].tick);
            Assert.True(events[i].t >= events[i - 1].t);
        }
        Assert.Equal("End", events[^1].type);
    }

    [Fact]
    public void NoAction_Report_IsFailureWithUnreachedTimes()
    {
        var scenario = CyberScenario.CreateDefault();
        scenario.Start();
        while (!scenario.IsFinished) scenario.Tick();

        var report = scenario.BuildReport();

        Assert.Equal("Failure", report.result);
        Assert.Equal(-1, report.metrics.detectionTick);
        Assert.Equal(-1, report.metrics.containmentTick);
        Assert.Equal(-1, report.metrics.recoveryTick);
        Assert.Equal(4, report.metrics.serversCompromised);
        Assert.Equal("Infected", report.backup.state);
    }
}
