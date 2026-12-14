namespace InfraVerseXR.Analytics
{
    public class MissionEvent
    {
        public double Timestamp { get; private set; }

        public string Message { get; private set; }

        public MissionEvent(double timestamp, string message)
        {
            Timestamp = timestamp;
            Message = message;
        }
    }
}