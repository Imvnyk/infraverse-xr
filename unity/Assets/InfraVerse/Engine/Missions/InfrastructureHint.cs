namespace InfraVerseXR.Missions
{
    // Conseil pour le technicien du scénario 1 (bouton « Conseil » dans Unity).
    public class InfrastructureHint
    {
        // Serveur concerné, "" si aucun.
        public string ServerId { get; }

        public string Message { get; }

        public InfrastructureHint(string serverId, string message)
        {
            ServerId = serverId;
            Message = message;
        }

        public override string ToString() => Message;
    }
}
