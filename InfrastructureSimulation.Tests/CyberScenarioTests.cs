using InfraVerseXR.Cyber;

namespace InfrastructureSimulation.Tests;

// Le scénario complet, joué par la façade, comme M4 le fera depuis Unity.
public class CyberScenarioTests
{
    private static void RunUntil(CyberScenario scenario, int tick)
    {
        while (scenario.GetSnapshot().Tick < tick && !scenario.IsFinished)
        {
            scenario.Tick();
        }
    }

    // Le bon parcours, au tick 6 : signaler, isoler, protéger, restaurer, reconnecter.
    private static void PlayGoodPath(CyberScenario scenario)
    {
        RunUntil(scenario, 6);
        scenario.FlagCompromised("WEB");
        scenario.FlagCompromised("API");
        scenario.Isolate("WEB");
        scenario.Isolate("API");
        scenario.ProtectBackup();
        scenario.Restore("WEB");
        scenario.Restore("API");
        scenario.Reconnect("API");   // API avant WEB : WEB a besoin d'API
        scenario.Reconnect("WEB");
    }

    // Test 4 : bon parcours, 0 erreur -> Succès.
    [Fact]
    public void GoodPath_WithoutError_IsSuccess()
    {
        var scenario = CyberScenario.CreateDefault();
        scenario.Start();
        PlayGoodPath(scenario);

        var result = scenario.Verify();

        Assert.Equal(CyberOutcome.Success, result.Outcome);
        Assert.Equal(0, result.ErrorCount);
        Assert.True(scenario.IsFinished);
    }

    // Test 7 : un faux positif, puis le bon parcours -> Succès partiel.
    [Fact]
    public void FalsePositiveThenGoodPath_IsPartialSuccess()
    {
        var scenario = CyberScenario.CreateDefault();
        scenario.Start();

        var flag = scenario.FlagCompromised("DB");   // DB est encore sain au tick 0
        PlayGoodPath(scenario);
        var result = scenario.Verify();

        Assert.Equal(CyberErrors.FalsePositive, flag.ErrorCode);
        Assert.Equal(CyberOutcome.PartialSuccess, result.Outcome);
        Assert.Equal(1, result.ErrorCount);
    }

    // Test 5 : personne n'agit -> BACKUP chiffré au tick 19 -> fin automatique, Échec.
    [Fact]
    public void NoAction_EndsAutomaticallyAtTick19_WithFailure()
    {
        var scenario = CyberScenario.CreateDefault();
        scenario.Start();

        RunUntil(scenario, 100);

        Assert.True(scenario.IsFinished);
        Assert.Equal(19, scenario.GetSnapshot().Tick);
        Assert.Equal(CyberOutcome.Failure, scenario.Result!.Outcome);
    }

    // Test 6 : sauvegarde protégée mais serveurs jamais réparés -> délai dépassé, Échec.
    [Fact]
    public void TimeLimitWithInfectedServer_IsFailure()
    {
        var scenario = CyberScenario.CreateDefault();
        scenario.Start();
        scenario.ProtectBackup();

        RunUntil(scenario, 100);

        Assert.True(scenario.IsFinished);
        Assert.Equal(70, scenario.GetSnapshot().Tick);
        Assert.Equal(CyberOutcome.Failure, scenario.Result!.Outcome);
    }

    // « Vérifier » trop tôt : intervention incomplète -> Échec.
    [Fact]
    public void VerifyTooEarly_IsFailure()
    {
        var scenario = CyberScenario.CreateDefault();
        scenario.Start();
        scenario.Isolate("WEB");

        var result = scenario.Verify();

        Assert.Equal(CyberOutcome.Failure, result.Outcome);
    }

    // Une fois la mission finie, plus aucune action n'est acceptée.
    [Fact]
    public void ActionsAfterTheEnd_AreRefused()
    {
        var scenario = CyberScenario.CreateDefault();
        scenario.Start();
        scenario.Verify();

        var result = scenario.Isolate("WEB");

        Assert.False(result.Accepted);
        Assert.False(result.IsTechnicianError);
    }

    // Les erreurs de toutes les actions sont comptées au même endroit.
    [Fact]
    public void Errors_FromAllActions_AreCounted()
    {
        var scenario = CyberScenario.CreateDefault();
        scenario.Start();

        scenario.FlagCompromised("DB");   // FALSE_POSITIVE
        scenario.Restore("WEB");          // RESTORE_NOT_ISOLATED
        scenario.Isolate("WEB");
        scenario.Reconnect("WEB");        // RECONNECT_INFECTED
        scenario.Isolate("WEB");          // refusé (déjà isolé), pas une erreur

        Assert.Equal(3, scenario.ErrorCount);
    }

    // Les alertes, le journal et la fin passent tous par EventRaised.
    [Fact]
    public void Events_AreForwardedThroughTheFacade()
    {
        var scenario = CyberScenario.CreateDefault();
        var messages = new List<string>();
        scenario.EventRaised += e => messages.Add(e.Message);

        scenario.Start();
        scenario.Isolate("WEB");
        scenario.Verify();

        Assert.Contains(messages, m => m.StartsWith("ALERTE"));
        Assert.Contains(messages, m => m.Contains("isolé"));
        Assert.Contains(messages, m => m.StartsWith("FIN"));
    }

    // Test 9 : identifiant inconnu -> refusé, sans erreur, sans plantage.
    [Theory]
    [InlineData("XYZ")]
    [InlineData("")]
    [InlineData("web")]   // les identifiants sont sensibles à la casse
    public void UnknownServerId_IsRefusedWithoutErrorOrCrash(string id)
    {
        var scenario = CyberScenario.CreateDefault();
        scenario.Start();

        var results = new[]
        {
            scenario.FlagCompromised(id),
            scenario.Isolate(id),
            scenario.Reconnect(id),
            scenario.Restore(id),
        };

        Assert.All(results, r => Assert.False(r.Accepted));
        Assert.All(results, r => Assert.False(r.IsTechnicianError));
        Assert.Equal(0, scenario.ErrorCount);
    }

    // Une action avant Start() est refusée, sans plantage.
    [Fact]
    public void ActionBeforeStart_IsRefused()
    {
        var scenario = CyberScenario.CreateDefault();

        var result = scenario.Isolate("WEB");

        Assert.False(result.Accepted);
        Assert.False(result.IsTechnicianError);
    }
}
