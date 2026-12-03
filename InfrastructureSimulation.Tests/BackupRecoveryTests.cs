using InfraVerseXR.Core;
using InfraVerseXR.Cyber;

namespace InfrastructureSimulation.Tests;

public class BackupRecoveryTests
{
    // Test 4 (sans Verify, qui arrive à l'étape 06) : bon parcours au tick 6.
    // WEB (chiffré) et API (compromis) sont isolés, la sauvegarde protégée,
    // puis on restaure et on reconnecte API avant WEB (WEB a besoin d'API).
    [Fact]
    public void FullPath_EndsWithEverythingCleanAndConnected()
    {
        var s = new TestScenario();
        s.Simulator.Start();
        s.RunUntil(6);

        Assert.True(s.Isolation.Isolate("WEB").Accepted);
        Assert.True(s.Isolation.Isolate("API").Accepted);
        Assert.True(s.Backup.ProtectBackup().Accepted);
        Assert.True(s.Backup.Restore("WEB").Accepted);
        Assert.True(s.Backup.Restore("API").Accepted);
        Assert.True(s.Isolation.Reconnect("API").Accepted);
        Assert.True(s.Isolation.Reconnect("WEB").Accepted);

        s.RunUntil(40);

        foreach (var id in new[] { "WEB", "API", "DB" })
        {
            var server = s.Server(id);
            Assert.True(server.Security is SecurityState.Healthy or SecurityState.Restored, id);
            Assert.True(server.IsConnected, id);
            Assert.Equal(ServerState.Running, server.State);
        }
        Assert.Equal(BackupState.Protected, s.Backup.GetBackupState());
    }

    // Test 5 : sauvegarde protégée trop tard (BACKUP chiffré au tick 19)
    // -> protection refusée, restauration impossible (erreur).
    [Fact]
    public void BackupProtectedTooLate_RestoreIsImpossible()
    {
        var s = new TestScenario();
        s.Simulator.Start();
        s.RunUntil(20);

        var protect = s.Backup.ProtectBackup();
        s.Isolation.Isolate("WEB");
        var restore = s.Backup.Restore("WEB");

        Assert.False(protect.Accepted);
        Assert.Equal(BackupState.Infected, s.Backup.GetBackupState());
        Assert.False(restore.Accepted);
        Assert.Equal(CyberErrors.RestoreNoBackup, restore.ErrorCode);
    }

    // Restaurer avant d'isoler = toujours une erreur.
    [Fact]
    public void RestoreBeforeIsolate_IsAnError()
    {
        var s = new TestScenario();
        s.Simulator.Start();

        var result = s.Backup.Restore("WEB");

        Assert.False(result.Accepted);
        Assert.True(result.IsTechnicianError);
        Assert.Equal(CyberErrors.RestoreNotIsolated, result.ErrorCode);
    }

    // Après restauration, le serveur reste isolé jusqu'à la reconnexion.
    [Fact]
    public void RestoredServer_StaysIsolatedUntilReconnected()
    {
        var s = new TestScenario();
        s.Simulator.Start();
        s.Isolation.Isolate("WEB");

        s.Backup.Restore("WEB");

        Assert.Equal(SecurityState.Restored, s.Server("WEB").Security);
        Assert.True(s.Server("WEB").IsIsolated);
    }

    // Sauvegarde protégée : l'infection ne l'atteint plus.
    [Fact]
    public void ProtectedBackup_IsNeverInfected()
    {
        var s = new TestScenario();
        s.Simulator.Start();
        s.Backup.ProtectBackup();

        s.RunUntil(30);

        Assert.Equal(SecurityState.Encrypted, s.Server("DB").Security);
        Assert.Equal(SecurityState.Healthy, s.Server("BACKUP").Security);
        Assert.Equal(BackupState.Protected, s.Backup.GetBackupState());
    }

    // Restaurer un serveur sain = refusé, sans erreur.
    [Fact]
    public void RestoringHealthyServer_IsRefusedWithoutError()
    {
        var s = new TestScenario();
        s.Simulator.Start();
        s.Isolation.Isolate("DB");

        var result = s.Backup.Restore("DB");

        Assert.False(result.Accepted);
        Assert.False(result.IsTechnicianError);
    }
}
