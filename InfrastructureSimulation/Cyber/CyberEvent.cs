namespace InfraVerseXR.Cyber
{
    // Un événement du scénario cyber, repéré par son numéro de tick.
    // Le temps en secondes viendra de MissionMetrics (M1), pas d'ici.
    public class CyberEvent
    {
        public int Tick { get; }

        public string Message { get; }

        public CyberEvent(int tick, string message)
        {
            Tick = tick;
            Message = message;
        }

        public override string ToString() => $"[t{Tick}] {Message}";
    }
}
