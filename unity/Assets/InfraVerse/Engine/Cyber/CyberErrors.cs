namespace InfraVerseXR.Cyber
{
    // Erreurs du technicien : chacune compte, et fait passer
    // un Succès en Succès partiel. Liste livrée à M4 pour l'affichage.
    public static class CyberErrors
    {
        // Signaler un serveur sain.
        public const string FalsePositive = "FALSE_POSITIVE";

        // Restaurer un serveur encore connecté.
        public const string RestoreNotIsolated = "RESTORE_NOT_ISOLATED";

        // Restaurer alors que la sauvegarde est infectée.
        public const string RestoreNoBackup = "RESTORE_NO_BACKUP";

        // Reconnecter un serveur encore infecté (refusé, règle A).
        public const string ReconnectInfected = "RECONNECT_INFECTED";
    }
}
