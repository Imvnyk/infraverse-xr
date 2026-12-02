using System.Text.Encodings.Web;
using System.Text.Json;
using InfraVerseXR.Cyber;

// Options : --tick-seconds 1   --out ../docs/cyber-result.example.json
double tickSeconds = 1;
string outPath = Path.Combine("docs", "cyber-result.example.json");
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--tick-seconds") tickSeconds = double.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture);
    if (args[i] == "--out") outPath = args[i + 1];
}

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine($"=== InfraVerse XR — Scénario 2 : ransomware simulé (1 tick = {tickSeconds} s) ===");

var scenario = CyberScenario.CreateDefault();
scenario.EventRaised += e => Console.WriteLine($"  [t{e.Tick} | {e.Seconds,5:F1}s] {e.Type,-13} {e.Message}");

void ShowServers()
{
    var snap = scenario.GetSnapshot();
    var line = string.Join("  ", snap.Servers.Select(s =>
        $"{s.Id}:{s.Security}/{s.State}{(s.IsConnected ? "" : "/isolé")}"));
    Console.WriteLine($"tick {snap.Tick,2} | {line} | sauvegarde : {snap.Backup}");
}

void Act(string label, ActionResult r) =>
    Console.WriteLine($"  > {label} -> {(r.Accepted ? "accepté" : r.IsTechnicianError ? "ERREUR " + r.ErrorCode : "refusé")}");

scenario.Start();
ShowServers();

// Le technicien observe les alertes jusqu'au tick 6, puis applique la procédure.
while (scenario.GetSnapshot().Tick < 6)
{
    Thread.Sleep(TimeSpan.FromSeconds(tickSeconds));
    scenario.Tick();
    ShowServers();
}

Console.WriteLine("\n--- Intervention du technicien ---");
Act("Signaler WEB", scenario.FlagCompromised("WEB"));
Act("Signaler API", scenario.FlagCompromised("API"));
Act("Isoler WEB", scenario.Isolate("WEB"));
Act("Isoler API", scenario.Isolate("API"));
Act("Protéger la sauvegarde", scenario.ProtectBackup());
Act("Restaurer WEB", scenario.Restore("WEB"));
Act("Restaurer API", scenario.Restore("API"));
Act("Reconnecter API", scenario.Reconnect("API"));
Act("Reconnecter WEB", scenario.Reconnect("WEB"));
ShowServers();

var result = scenario.Verify();
Console.WriteLine($"\nRésultat : {result.Outcome} — {result.Message}");

// Export JSON (dans Unity, M4 utilisera JsonUtility.ToJson(report, true)).
var json = JsonSerializer.Serialize(scenario.BuildReport(), new JsonSerializerOptions
{
    IncludeFields = true,
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // garde les accents lisibles
});
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
File.WriteAllText(outPath, json + Environment.NewLine);
Console.WriteLine($"JSON écrit : {Path.GetFullPath(outPath)}");
