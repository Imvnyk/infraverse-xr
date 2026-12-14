using System.Collections.Generic;

namespace InfraVerseXR.Cyber
{
    // Valeurs du scénario 2 (docs/scenario-cyber.md).
    // Le moteur lit ces valeurs : aucun nombre écrit en dur ailleurs.
    // `set` et pas `init` : `init` ne compile pas dans Unity (netstandard2.1).
    public class CyberScenarioConfig
    {
        // Premier serveur infecté, au tick 0.
        public string PatientZero { get; set; } = "WEB";

        // Ordre de propagation : l'infection saute d'un serveur au suivant.
        public IReadOnlyList<string> PropagationOrder { get; set; } =
            new[] { "WEB", "API", "DB", "BACKUP" };

        // Nombre de ticks entre deux sauts de propagation.
        public int PropagationDelayTicks { get; set; } = 5;

        // Nombre de ticks entre « compromis » et « chiffré ».
        public int EncryptionDelayTicks { get; set; } = 4;

        // Tick de la 2e alerte (fichiers .locked sur le patient zéro).
        public int LockedFilesAlertTick { get; set; } = 2;

        // Au-delà, la mission est terminée (échec si un serveur est encore infecté).
        public int TimeLimitTicks { get; set; } = 70;
    }
}
