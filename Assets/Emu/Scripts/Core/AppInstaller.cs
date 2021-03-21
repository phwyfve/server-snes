using Zenject;
using UnityEngine;
using Emu;
using Microsoft.MixedReality.WebRTC.Unity;

public class AppInstaller : MonoInstaller
{

    [SerializeField]
    GameObject menuPrefab;

    [SerializeField]
    GameObject streamingPrefab;

    [SerializeField]
    GameObject loadGamePrefab;

    public override void InstallBindings()
    {

        // Disable screen dimming on tablet/phone devices
        if (SystemInfo.deviceType == DeviceType.Handheld)
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        Container.Bind<EmuConfig>().FromIFactory(x => x.To<EmuConfigFactory>().AsSingle());
        Container.Bind<NetworkDataManager>().FromNewComponentOnNewGameObject().WithGameObjectName("NetworkDataManager").AsSingle().NonLazy();
        Container.Bind<Player>().FromNewComponentOnNewGameObject().WithGameObjectName("Player").AsSingle().NonLazy();
        Container.Bind<PeerConnection>().FromComponentInNewPrefab(streamingPrefab).WithGameObjectName("Streaming").AsSingle().NonLazy();
        Container.Bind<MenuWorkflow>().FromComponentInNewPrefab(menuPrefab).WithGameObjectName("Menu").AsSingle().NonLazy();
        Container.Bind<LoadGameWorkflow>().FromComponentInNewPrefab(loadGamePrefab).WithGameObjectName("Loading").AsSingle().NonLazy();
        Container.Bind<EmuClientWorkflow>().FromNewComponentOnNewGameObject().WithGameObjectName("AppWorkflow").AsSingle().NonLazy();
        Container.Bind<RemoteGameWorkflow>().FromNewComponentOnNewGameObject().WithGameObjectName("RemoteGameWorkflow").AsSingle().NonLazy();
    }
}
