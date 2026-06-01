using System;
using Mirror;

namespace NetworkMessaging
{
    public class NetworkMessageNetworkManager : NetworkManager
    {
        public static event Action ServerStarted;
        public static event Action ClientStarted;

        public override void OnStartServer()
        {
            base.OnStartServer();
            ServerStarted?.Invoke();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ClientStarted?.Invoke();
        }
    }
}
