using Mirror;
using NetworkMessaging;
using UnityEngine;
using Zenject;

public class MessageManager : MonoBehaviour
{
    [Inject] private INetworkMessageService _messageService;

    private void Start()
    {
       
        _messageService.ClientSubscribed += OnClientSubscribedToMessage;
        
        _messageService.Subscribe<Message>(OnMessageReceived);
    }
    
    private void OnClientSubscribedToMessage(NetworkConnectionToClient conn, ushort messageTypeId)
    {
        if (!NetworkServer.active)
        {
            return;
        }

        if (messageTypeId != NetworkMessageId<Message>.Id)
        {
            return;
        }

        _messageService.SendToSubscribers(new Message
        {
            Text = "Hello Client!" 
            
        });
    }
    
    private void OnMessageReceived(Message message)
    {
        Debug.Log($"Message: {message.Text}");
    }
    
    private void OnDestroy()
    {
        _messageService.ClientSubscribed -= OnClientSubscribedToMessage;
        _messageService.Unsubscribe<Message>();
    }
}
