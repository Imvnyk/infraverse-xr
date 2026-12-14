using System;
using System.Collections.Generic;

namespace InfraVerseXR.Analytics
{
    [Serializable]
    public class InfrastructureReport
    {
        public string schemaVersion = "1.1";   // 1.1 : + rating, metrics.hintsUsed, metrics.score (ajouts seulement)
        public string scenarioId = "INFRA_MAINTENANCE_01";
        public string scenarioType = "InfrastructureMaintenance";

        public string sessionId = "";
        public string date = "";

        public string result = "";
        public string resultMessage = "";
        public string rating = "";

        public double durationSeconds;

        public List<InfrastructureServerReport> servers =
            new List<InfrastructureServerReport>();

        public InfrastructureMetricsReport metrics =
            new InfrastructureMetricsReport();

        public List<InfrastructureEventReport> events =
            new List<InfrastructureEventReport>();
    }

    [Serializable]
    public class InfrastructureServerReport
    {
        public string id = "";
        public string name = "";
        public string securityWorst = "";
        public string securityFinal = "";
        public string stateFinal = "";
        public string network = "";
    }

    [Serializable]
    public class InfrastructureMetricsReport
    {
        public double detectionSeconds = -1;
        public double recoverySeconds = -1;

        public long diagnosisStopwatchTicks;
        public long resolutionStopwatchTicks;
        public long stopwatchFrequency;

        public int errors;
        public int servicesAffected;

        public int hintsUsed;
        public int score;
    }

    [Serializable]
    public class InfrastructureEventReport
    {
        public int tick = -1;
        public double t;

        public string type = "";
        public string serverId = "";
        public string message = "";
    }
}