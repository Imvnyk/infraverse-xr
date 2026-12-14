using System;
using System.Collections.Generic;

namespace InfraVerseXR.Cyber
{
    // Contrat pour M4 (Unity) : la SEULE porte d'entrée du moteur cyber.
    // Identifiants des serveurs : "WEB", "API", "DB", "BACKUP" (noms des prefabs de M2).
    // Les noms ci-dessous ne doivent plus changer : M4 code contre eux.
    public interface ICyberScenario
    {
        // Alertes et journal, à afficher par M4.
        event Action<CyberEvent> EventRaised;

        void Start();                                    // tick 0 : WEB compromis (rappeler Start = rejouer)
        void Tick();                                     // appelé par Unity toutes les ~5 s

        ActionResult FlagCompromised(string serverId);  // J3 (prêt)
        ActionResult Isolate(string serverId);          // J2 (prêt)
        ActionResult Reconnect(string serverId);        // J2 (prêt)
        ActionResult ProtectBackup();                    // J3 (prêt)
        ActionResult Restore(string serverId);          // J3 (prêt)
        CyberResult Verify();                            // J3 (prêt) : termine la mission
        CyberHint RequestHint();                         // conseil : prochaine bonne action (compté dans la note)

        CyberSnapshot GetSnapshot();                     // états des 4 serveurs, pour les couleurs
        bool IsFinished { get; }
        CyberResult? Result { get; }                     // null tant que la mission continue
        int ErrorCount { get; }                          // erreurs du technicien (voir CyberErrors)
        int HintsUsed { get; }                           // conseils demandés

        IReadOnlyList<CyberEvent> Events { get; }        // journal complet (J4)
        CyberReport BuildReport();                       // rapport pour le JSON de la RA (J4)
    }
}
