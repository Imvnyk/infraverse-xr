using System;

namespace InfraVerseXR.Analytics
{
    // Note sur 100, commune aux deux scénarios (affichée en fin de mission et dans la scène RA).
    // Règle simple et publique, pour que le technicien comprenne sa note :
    //   100 − 15 par erreur − 5 par conseil demandé − pénalité de lenteur (au plus 30).
    //   Échec = 0.
    public static class ScoreCalculator
    {
        public const int ErrorPenalty = 15;
        public const int HintPenalty = 5;
        public const int MaxTimePenalty = 30;

        public static int Compute(bool success, int errors, int hintsUsed, int timePenalty)
        {
            if (!success)
            {
                return 0;
            }

            int penalty = errors * ErrorPenalty
                + hintsUsed * HintPenalty
                + Math.Min(Math.Max(timePenalty, 0), MaxTimePenalty);

            return Math.Max(0, 100 - penalty);
        }

        // Appréciation lisible, à côté de la note.
        public static string Rating(bool success, int score)
        {
            if (!success) return "Échec";
            if (score >= 90) return "Excellent";
            if (score >= 70) return "Bien";
            if (score >= 50) return "Passable";
            return "À revoir";
        }
    }
}
