using System.Diagnostics;

namespace InfraVerseXR.Analytics
{
    public class MissionMetrics
    {
        private Stopwatch timer = new Stopwatch();

        public double DiagnosisTime { get; private set; }

        public double ResolutionTime { get; private set; }

        public int WrongAttempts { get; private set; }

        public int AffectedServices { get; private set; }

        public bool IsCompleted { get; private set; }

        public void Start()
        {
            DiagnosisTime = 0;
            ResolutionTime = 0;
            WrongAttempts = 0;
            AffectedServices = 0;
            IsCompleted = false;

            timer.Restart();
        }

        public void RecordWrongAttempt()
        {
            WrongAttempts++;
        }

        public void RecordDiagnosis()
        {
            DiagnosisTime = timer.Elapsed.TotalSeconds;
        }

        public void RecordAffectedServices(int count)
        {
            AffectedServices = count;
        }

        public void Finish(bool success)
        {
            timer.Stop();

            ResolutionTime = timer.Elapsed.TotalSeconds;

            IsCompleted = success;
        }
    }
}