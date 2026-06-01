using NetworkMessaging;
using Zenject;

public class NetworkServiceInstaller : MonoInstaller
{
    public override void InstallBindings()
    {
        Container.BindInterfacesAndSelfTo<NetworkMessageService>().AsSingle();
    }
}
