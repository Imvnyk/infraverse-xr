using System;
using System.Collections.Generic;

namespace InfraVerseXR.Cyber
{
    // Rapport de fin de mission, transformé en JSON pour la scène RA de M4.
    // Règles « compatible JsonUtility » (Unity) :
    // - [Serializable] + champs publics (pas de propriétés) ;
    // - états en texte (JsonUtility écrit les enums en nombres) ;
    // - pas de null : -1 = « jamais atteint », "" = « aucun ».
    [Serializable]
    public class CyberReport
    {
        public string schemaVersion = "1.1";   // 1.1 : + rating, metrics.hintsUsed, metrics.score (ajouts seulement)
        public string scenarioId = "CYBER_RANSOMWARE_01";
        public string scenarioType = "Cybersecurity";

        public string result = "";            // Success / PartialSuccess / Failure
        public string resultMessage = "";
        public string rating = "";            // Excellent / Bien / Passable / À revoir / Échec
        public int durationTicks;
        public double durationSeconds;

        public List<CyberServerReport> servers = new List<CyberServerReport>();
        public CyberBackupReport backup = new CyberBackupReport();
        public CyberMetricsReport metrics = new CyberMetricsReport();
        public List<CyberEventReport> events = new List<CyberEventReport>();
    }

    // Un serveur, avant / après : M4 affiche la comparaison en RA.
    [Serializable]
    public class CyberServerReport
    {
        public string id = "";
        public string securityWorst = "";     // pire état atteint pendant la mission
        public string securityFinal = "";     // état à la fin
        public string stateFinal = "";        // Running / Degraded / Offline
        public string network = "";           // Connected / Isolated
    }

    [Serializable]
    public class CyberBackupReport
    {
        public string state = "";             // Exposed / Protected / Infected
    }

    [Serializable]
    public class CyberMetricsReport
    {
        // Temps : en ticks (règles) et en secondes (MissionMetrics de M1). -1 = jamais.
        public int detectionTick = -1;        // premier signalement correct
        public double detectionSeconds = -1;
        public int containmentTick = -1;      // plus aucun serveur infecté connecté
        public double containmentSeconds = -1;
        public int recoveryTick = -1;         // tout rétabli (fin en Succès ou Succès partiel)
        public double recoverySeconds = -1;

        public int errors;                    // erreurs du technicien
        public int serversCompromised;        // serveurs touchés au moins une fois
        public int serversEncrypted;          // serveurs chiffrés au moins une fois
        public int servicesAffected;          // pire nombre de services hors Running

        public int hintsUsed;                 // conseils demandés
        public int score;                     // note sur 100 (voir ScoreCalculator)
    }

    [Serializable]
    public class CyberEventReport
    {
        public int tick;
        public double t;                      // secondes depuis le début (M1)
        public string type = "";              // Alert, Compromised, Isolate, Error, End…
        public string serverId = "";
        public string message = "";
    }
}
