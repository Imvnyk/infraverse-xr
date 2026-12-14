namespace InfraVerseXR.Cyber
{
    // Résultat final de la mission (calculé à J3 par Verify()).
    public enum CyberOutcome
    {
        Success,          // tout sain et reconnecté, sauvegarde saine, 0 erreur
        PartialSuccess,   // même état final, au moins 1 erreur
        Failure           // sauvegarde chiffrée, ou limite de temps dépassée avec un serveur infecté
    }

    public class CyberResult
    {
        public CyberOutcome Outcome { get; }
        public int ErrorCount { get; }
        public string Message { get; }

        public CyberResult(CyberOutcome outcome, int errorCount, string message)
        {
            Outcome = outcome;
            ErrorCount = errorCount;
            Message = message;
        }
    }
}
