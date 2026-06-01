using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using Zenject;

namespace NetworkMessaging
{
    public class NetworkMessageService : INetworkMessageService, IInitializable, IDisposable
    {
     
        private readonly Dictionary<ushort, HashSet<int>> _serverSubscriptions = new();
        private readonly Dictionary<ushort, Action> _reregisterActions = new();

        public event Action<NetworkConnectionToClient, ushort> ClientSubscribed;
        
        public void Initialize()
        {
            NetworkMessageNetworkManager.ServerStarted += OnServerStarted;
            NetworkMessageNetworkManager.ClientStarted += OnClientStarted;
            NetworkServer.OnDisconnectedEvent          += OnServerClientDisconnected;
            NetworkClient.OnConnectedEvent             += OnClientConnected;
        }

        public void Dispose()
        {
            NetworkMessageNetworkManager.ServerStarted -= OnServerStarted;
            NetworkMessageNetworkManager.ClientStarted -= OnClientStarted;
            NetworkServer.OnDisconnectedEvent          -= OnServerClientDisconnected;
            NetworkClient.OnConnectedEvent             -= OnClientConnected;
        }
        
        public void OnServerStarted()
        {
            _serverSubscriptions.Clear();
            
            NetworkServer.RegisterHandler<NetworkSubscribeMessage>(OnServerReceiveSubscribe, false);
            NetworkServer.RegisterHandler<NetworkUnsubscribeMessage>(OnServerReceiveUnsubscribe, false);
        }
        
        public void OnClientStarted()
        {
            foreach (Action reregister in _reregisterActions.Values)
                reregister.Invoke();

            if (NetworkClient.isConnected)
            {
                SendPendingSubscriptions();
            }
        }
        

        private void OnServerReceiveSubscribe(NetworkConnectionToClient conn, NetworkSubscribeMessage msg)
        {
            if (!_serverSubscriptions.TryGetValue(msg.MessageTypeId, out HashSet<int> subscribers))
            {
                subscribers = new HashSet<int>();
                _serverSubscriptions[msg.MessageTypeId] = subscribers;
            }

            subscribers.Add(conn.connectionId);
            ClientSubscribed?.Invoke(conn, msg.MessageTypeId);
        }

        private void OnServerReceiveUnsubscribe(NetworkConnectionToClient conn, NetworkUnsubscribeMessage msg)
        {
            if (_serverSubscriptions.TryGetValue(msg.MessageTypeId, out HashSet<int> subscribers))
            {
                subscribers.Remove(conn.connectionId);
            }
        }

        private void OnServerClientDisconnected(NetworkConnectionToClient conn)
        {
            foreach (HashSet<int> subscribers in _serverSubscriptions.Values)
            {
                subscribers.Remove(conn.connectionId);
            }
        }

        public void SendToSubscribers<T>(T message, int channelId = Channels.Reliable)
            where T : struct, NetworkMessage
        {
            if (!NetworkServer.active)
            {
                return;
            }

            ushort msgTypeId = NetworkMessageId<T>.Id;

            if (!_serverSubscriptions.TryGetValue(msgTypeId, out HashSet<int> subscribers)
                || subscribers.Count == 0)
            {
                return;
            }

            int[] connectionIds = new int[subscribers.Count];
            
            subscribers.CopyTo(connectionIds);

            foreach (int connectionId in connectionIds)
            {
                if (NetworkServer.connections.TryGetValue(connectionId, out NetworkConnectionToClient conn))
                    conn.Send(message, channelId);
            }
        }
        

        public void Subscribe<T>(Action<T> handler) where T : struct, NetworkMessage
        {
            ushort msgTypeId = NetworkMessageId<T>.Id;
            
            _reregisterActions[msgTypeId] = () => NetworkClient.ReplaceHandler<T>(handler, false);

            if (NetworkClient.active)
            {
                NetworkClient.ReplaceHandler<T>(handler, false);

                if (NetworkClient.isConnected)
                {
                    NetworkClient.Send(new NetworkSubscribeMessage {MessageTypeId = msgTypeId});
                }
            }
        }

        public void Unsubscribe<T>() where T : struct, NetworkMessage
        {
            ushort msgTypeId = NetworkMessageId<T>.Id;
            
            _reregisterActions.Remove(msgTypeId);
            NetworkClient.UnregisterHandler<T>();

            if (NetworkClient.isConnected)
            {
                NetworkClient.Send(new NetworkUnsubscribeMessage
                {
                    MessageTypeId = msgTypeId
                });
            }
        }
        
        private void OnClientConnected()
        {
            if (NetworkServer.active)
            {
                return;
            }

            foreach (Action reregister in _reregisterActions.Values)
            {
                reregister.Invoke();
            }

            SendPendingSubscriptions();
        }

        private void SendPendingSubscriptions()
        {
            foreach (ushort typeId in _reregisterActions.Keys)
            {
                NetworkClient.Send(new NetworkSubscribeMessage
                {
                    MessageTypeId = typeId
                });
            }
        }
    }
}
