using System.Collections.Generic;
using System.Diagnostics;

namespace InfraVerseXR.Analytics
{
    public class EventLogger
    {
        private Stopwatch timer = new Stopwatch();

        private List<MissionEvent> events =
            new List<MissionEvent>();

        public void Start()
        {
            events.Clear();
            timer.Restart();
        }

        public void Log(string message)
        {
            MissionEvent missionEvent = new MissionEvent(
                timer.Elapsed.TotalSeconds,
                message
            );

            events.Add(missionEvent);
        }

        public IReadOnlyList<MissionEvent> GetEvents()
        {
            return events.AsReadOnly();
        }

        public void Stop()
        {
            timer.Stop();
        }
    }
}