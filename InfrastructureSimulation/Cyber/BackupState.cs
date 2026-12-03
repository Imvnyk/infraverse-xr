namespace InfraVerseXR.Cyber
{
    // État de la sauvegarde, pour l'affichage de M4.
    public enum BackupState
    {
        Exposed,     // orange : branchée, l'infection peut l'atteindre
        Protected,   // bleu   : hors ligne, l'infection ne l'atteint plus
        Infected     // rouge  : compromise ou chiffrée, inutilisable
    }
}
