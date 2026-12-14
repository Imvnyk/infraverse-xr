using System.Collections.Generic;
using InfraVerseXR.Core;

namespace InfraVerseXR.Cyber
{
    // Photo de l'infrastructure à un tick donné : M4 s'en sert pour les couleurs et les câbles.
    public class CyberSnapshot
    {
        public int Tick { get; }
        public IReadOnlyList<ServerSnapshot> Servers { get; }
        public BackupState Backup { get; }        // orange / bleu / rouge

        public CyberSnapshot(int tick, IReadOnlyList<ServerSnapshot> servers, BackupState backup)
        {
            Tick = tick;
            Servers = servers;
            Backup = backup;
        }
    }

    public class ServerSnapshot
    {
        public string Id { get; }
        public ServerState State { get; }         // Running / Degraded / Offline / Recovering
        public SecurityState Security { get; }    // Healthy / Compromised / Encrypted / Restored
        public bool IsConnected { get; }          // false = câble coupé

        public ServerSnapshot(string id, ServerState state, SecurityState security, bool isConnected)
        {
            Id = id;
            State = state;
            Security = security;
            IsConnected = isConnected;
        }
    }
}
