namespace InfraVerseXR.Cyber
{
    // Type d'un événement : M4 choisit l'affichage (icône, couleur) selon le type.
    public enum CyberEventType
    {
        Alert,          // symptôme visible par le technicien
        Compromised,    // un serveur est infecté
        Encrypted,      // un serveur est chiffré, son service tombe
        Flag,           // le technicien signale un serveur
        Isolate,        // câbles coupés
        Reconnect,      // câbles rebranchés
        ProtectBackup,  // sauvegarde mise hors ligne
        Restore,        // serveur restauré depuis la sauvegarde
        Refused,        // action refusée (sans erreur)
        Error,          // erreur du technicien (comptée)
        End,            // fin de la mission
        Hint            // conseil demandé par le technicien (ajouté à la fin : l'ordre ne change pas)
    }

    // Un événement du scénario cyber.
    // Tick = pas de simulation (règles) ; Seconds = temps réel (MissionMetrics de M1).
    public class CyberEvent
    {
        public int Tick { get; }

        public double Seconds { get; }

        public CyberEventType Type { get; }

        // Serveur concerné, "" si aucun.
        public string ServerId { get; }

        public string Message { get; }

        public CyberEvent(int tick, CyberEventType type, string serverId, string message, double seconds = 0)
        {
            Tick = tick;
            Type = type;
            ServerId = serverId;
            Message = message;
            Seconds = seconds;
        }

        // Copie avec le temps réel ajouté (la façade le connaît, pas les composants).
        public CyberEvent WithSeconds(double seconds) =>
            new CyberEvent(Tick, Type, ServerId, Message, seconds);

        public override string ToString() => $"[t{Tick}] {Message}";
    }
}
