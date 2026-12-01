using System.Collections.Generic;

namespace InfraVerseXR.Analytics
{
    public class EventLogger
    {
        private readonly MissionMetrics metrics;

        private readonly List<MissionEvent> events =
            new List<MissionEvent>();

        public EventLogger(MissionMetrics metrics)
        {
            this.metrics = metrics;
        }

        public void Start()
        {
            events.Clear();
        }

        public void Log(string message)
        {
            events.Add(new MissionEvent(
                metrics.ElapsedSeconds,
                message
            ));
        }

        public IReadOnlyList<MissionEvent> GetEvents()
        {
            return events.AsReadOnly();
        }
    }
}