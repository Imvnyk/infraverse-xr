using System.Diagnostics;

namespace InfraVerseXR.Analytics
{
    public class MissionMetrics
    {
        private readonly Stopwatch timer =
            new Stopwatch();

        public double ElapsedSeconds =>
            timer.Elapsed.TotalSeconds;

        public long ElapsedTicks =>
            timer.ElapsedTicks;

        public static long TicksPerSecond =>
            Stopwatch.Frequency;

        public double DiagnosisTime { get; private set; }

        public double ResolutionTime { get; private set; }

        public long DiagnosisTicks { get; private set; }

        public long ResolutionTicks { get; private set; }

        public int WrongAttempts { get; private set; }

        public int AffectedServices { get; private set; }

        public bool IsCompleted { get; private set; }

        public void Start()
        {
            DiagnosisTime = 0;
            ResolutionTime = 0;

            DiagnosisTicks = 0;
            ResolutionTicks = 0;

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
            DiagnosisTicks = ElapsedTicks;

            DiagnosisTime =
                (double)DiagnosisTicks / TicksPerSecond;
        }

        public void RecordAffectedServices(int count)
        {
            AffectedServices = count;
        }

        public void Finish(bool success)
        {
            timer.Stop();

            ResolutionTicks = ElapsedTicks;

            ResolutionTime =
                (double)ResolutionTicks / TicksPerSecond;

            IsCompleted = success;
        }
    }
}