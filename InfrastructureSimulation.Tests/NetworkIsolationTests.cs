using InfraVerseXR.Core;

namespace InfrastructureSimulation.Tests;

public class NetworkIsolationTests
{
    // Test 2 : isoler WEB au tick 1 -> l'infection ne sort pas de WEB.
    [Fact]
    public void IsolatingWebAtTick1_KeepsOtherServersHealthy()
    {
        var s = new TestScenario();
        s.Simulator.Start();
        s.RunUntil(1);

        var result = s.Isolation.Isolate("WEB");
        s.RunUntil(30);

        Assert.True(result.Accepted);
        Assert.Equal(SecurityState.Healthy, s.Server("API").Security);
        Assert.Equal(SecurityState.Healthy, s.Server("DB").Security);
        Assert.Equal(SecurityState.Healthy, s.Server("BACKUP").Security);
    }

    // Test 3 (règle A) : reconnecter WEB encore infecté -> refusé, erreur comptée,
    // WEB reste isolé et API reste sain.
    [Fact]
    public void ReconnectingInfectedWeb_IsRefusedAndCountedAsError()
    {
        var s = new TestScenario();
        s.Simulator.Start();
        s.RunUntil(1);
        s.Isolation.Isolate("WEB");
        s.RunUntil(2);

        var result = s.Isolation.Reconnect("WEB");
        s.RunUntil(30);

        Assert.False(result.Accepted);
        Assert.True(result.IsTechnicianError);
        Assert.Equal(1, s.Isolation.ErrorCount);
        Assert.True(s.Server("WEB").IsIsolated);
        Assert.Equal(SecurityState.Healthy, s.Server("API").Security);
    }

    // Coût du confinement : isoler DB fait tomber API puis WEB (code de M1).
    [Fact]
    public void IsolatingDb_DegradesApiAndWeb()
    {
        var s = new TestScenario();
        s.Simulator.Start();

        s.Isolation.Isolate("DB");

        Assert.Equal(ServerState.Degraded, s.Server("API").State);
        Assert.Equal(ServerState.Degraded, s.Server("WEB").State);
    }

    // Action refusée sans être une erreur : isoler deux fois.
    [Fact]
    public void IsolatingTwice_IsRefusedButNotAnError()
    {
        var s = new TestScenario();
        s.Simulator.Start();
        s.Isolation.Isolate("API");

        var result = s.Isolation.Isolate("API");

        Assert.False(result.Accepted);
        Assert.False(result.IsTechnicianError);
        Assert.Equal(0, s.Isolation.ErrorCount);
    }

    // Reconnecter un serveur sain isolé -> accepté.
    [Fact]
    public void ReconnectingHealthyServer_IsAccepted()
    {
        var s = new TestScenario();
        s.Simulator.Start();
        s.Isolation.Isolate("BACKUP");

        var result = s.Isolation.Reconnect("BACKUP");

        Assert.True(result.Accepted);
        Assert.True(s.Server("BACKUP").IsConnected);
    }
}
