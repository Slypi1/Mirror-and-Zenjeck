using System;
using Mirror;

namespace NetworkMessaging
{
    public interface INetworkMessageService
    {
        void Subscribe<T>(Action<T> handler) where T : struct, NetworkMessage;
        void Unsubscribe<T>() where T : struct, NetworkMessage;
        void SendToSubscribers<T>(T message, int channelId = Channels.Reliable)
            where T : struct, NetworkMessage;
        
        event Action<NetworkConnectionToClient, ushort> ClientSubscribed;
    }
}
