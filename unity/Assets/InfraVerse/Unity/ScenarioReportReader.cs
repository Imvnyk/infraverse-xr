using System;
using System.IO;
using System.Linq;
using InfraVerseXR.Analytics;
using InfraVerseXR.Cyber;
using UnityEngine;

namespace InfraVerseXR.Unity
{
    // Pour la scène RA (M4) : relit les rapports JSON écrits en fin de mission.
    //   CyberReport? cyber = ScenarioReportReader.LoadCyber();
    //   InfrastructureReport? infra = ScenarioReportReader.LoadLatestInfrastructure();
    // Les deux rapports partagent les champs principaux : result, rating, durationSeconds,
    // servers[], metrics.errors, metrics.score, events[].
    public static class ScenarioReportReader
    {
        public const string CyberFileName = "cyber-result.json";
        public const string InfraFilePattern = "infra-result-*.json";

        public static string Folder => Application.persistentDataPath;

        // Rapport du scénario 2 (ransomware). null s'il n'existe pas encore ou s'il est illisible.
        public static CyberReport? LoadCyber(string fileName = CyberFileName) =>
            Load<CyberReport>(Path.Combine(Folder, fileName));

        // Dernier rapport du scénario 1 (un fichier par session).
        public static InfrastructureReport? LoadLatestInfrastructure()
        {
            string? latest = LatestInfrastructurePath();
            return latest == null ? null : Load<InfrastructureReport>(latest);
        }

        public static string? LatestInfrastructurePath()
        {
            if (!Directory.Exists(Folder))
            {
                return null;
            }

            return new DirectoryInfo(Folder)
                .GetFiles(InfraFilePattern)
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Select(f => f.FullName)
                .FirstOrDefault();
        }

        public static T? Load<T>(string path) where T : class
        {
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<T>(File.ReadAllText(path));
            }
            catch (Exception exception) when (exception is IOException || exception is ArgumentException)
            {
                Debug.LogWarning($"[InfraVerse] Rapport illisible ({path}) : {exception.Message}");
                return null;
            }
        }
    }
}
