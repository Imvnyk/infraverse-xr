namespace InfraVerseXR.Cyber
{
    // Action conseillée au technicien (bouton « Conseil » dans Unity).
    public enum CyberHintAction
    {
        Flag,           // signaler un serveur compromis
        Isolate,        // couper ses câbles
        ProtectBackup,  // mettre BACKUP hors ligne
        Restore,        // restaurer depuis la sauvegarde
        Reconnect,      // rebrancher un serveur sain
        Verify,         // tout est rétabli : terminer la mission
        Wait,           // rien d'utile à faire pour l'instant
        None            // mission terminée ou pas commencée
    }

    public class CyberHint
    {
        public CyberHintAction Action { get; }

        // Serveur concerné, "" si aucun.
        public string ServerId { get; }

        // Phrase à afficher : quoi faire, et pourquoi.
        public string Message { get; }

        public CyberHint(CyberHintAction action, string serverId, string message)
        {
            Action = action;
            ServerId = serverId;
            Message = message;
        }

        public override string ToString() => Message;
    }
}
