namespace InfraVerseXR.Cyber
{
    // Réponse du moteur à une action du technicien (bouton dans Unity).
    public class ActionResult
    {
        // true = l'action a été appliquée.
        public bool Accepted { get; }

        // true = action dangereuse : elle compte comme une erreur du technicien.
        // (Une action simplement refusée, ex. "déjà isolé", n'est pas une erreur.)
        public bool IsTechnicianError { get; }

        // Texte à afficher par M4.
        public string Message { get; }

        private ActionResult(bool accepted, bool isTechnicianError, string message)
        {
            Accepted = accepted;
            IsTechnicianError = isTechnicianError;
            Message = message;
        }

        public static ActionResult Ok(string message) =>
            new ActionResult(true, false, message);

        public static ActionResult Refused(string message) =>
            new ActionResult(false, false, message);

        public static ActionResult Error(string message) =>
            new ActionResult(false, true, message);
    }
}
