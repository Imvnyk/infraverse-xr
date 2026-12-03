namespace InfraVerseXR.Cyber
{
    // Réponse du moteur à une action du technicien (bouton dans Unity).
    public class ActionResult
    {
        // true = l'action a été appliquée.
        public bool Accepted { get; }

        // true = action dangereuse : elle compte comme une erreur du technicien.
        // (Une action simplement refusée, ex. "déjà isolé", n'est pas une erreur.)
        public bool IsTechnicianError => ErrorCode != null;

        // Code de l'erreur (voir CyberErrors), null si ce n'est pas une erreur.
        public string? ErrorCode { get; }

        // Texte à afficher par M4.
        public string Message { get; }

        private ActionResult(bool accepted, string? errorCode, string message)
        {
            Accepted = accepted;
            ErrorCode = errorCode;
            Message = message;
        }

        public static ActionResult Ok(string message) =>
            new ActionResult(true, null, message);

        public static ActionResult Refused(string message) =>
            new ActionResult(false, null, message);

        public static ActionResult Error(string errorCode, string message) =>
            new ActionResult(false, errorCode, message);
    }
}
