namespace InfraVerseXR.Core
{
    public class ServerNode
    {
        public string Id { get; private set; }

        public string Name { get; private set; }

        public ServerState State { get; private set; }

        public SecurityState Security { get; private set; }

        public bool IsConnected { get; private set; }

        public bool IsIsolated => !IsConnected;

        public ServerNode(string id, string name)
        {
            Id = id;
            Name = name;
            State = ServerState.Running;
            Security = SecurityState.Healthy;
            IsConnected = true;
        }

        public void SetState(ServerState newState)
        {
            State = newState;
        }

        public void SetSecurityState(SecurityState newState)
        {
            Security = newState;
        }

        public void Disconnect()
        {
            IsConnected = false;
        }

        public void Connect()
        {
            if (Security == SecurityState.Healthy ||
                Security == SecurityState.Restored)
            {
                IsConnected = true;
            }
        }

        public void Isolate()
        {
            Disconnect();
        }

        // Remet le serveur dans son état de départ (pour rejouer une mission).
        public void Reset()
        {
            State = ServerState.Running;
            Security = SecurityState.Healthy;
            IsConnected = true;
        }
    }
}