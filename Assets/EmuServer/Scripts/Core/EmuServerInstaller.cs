using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;
using Emu;

public class EmuServerInstaller : MonoInstaller
{

    [SerializeField]
    GameObject gamePrefab;

    public override void InstallBindings()
    {
        Container.Bind<EmuConfig>().FromIFactory(x => x.To<EmuConfigFactory>().AsSingle());
        Container.Bind<CommandLineArguments>().AsSingle().NonLazy();
        Container.Bind<NetworkDataManager>().To<ServerNetworkDataManager>().FromNewComponentOnNewGameObject().WithGameObjectName("NetworkDataManager").AsSingle().NonLazy();
        Container.Bind<PeerConnectionManager>().FromNewComponentOnNewGameObject().WithGameObjectName("PeerConnectionManager").AsSingle().NonLazy();
        Container.Bind<EmuGameManager>().FromComponentInNewPrefab(gamePrefab).WithGameObjectName("Game").AsSingle().NonLazy();
        Container.Bind<EmuAudioStreamingWorkflow>().AsSingle().NonLazy();
        Container.Bind<IEmuVideoSource>().To<LibRetroVideoSource>().FromNewComponentOnNewGameObject().WithGameObjectName("SceneVideoSource").AsSingle().NonLazy();
        Container.Bind<ServerGameWorkflow>().FromNewComponentOnNewGameObject().WithGameObjectName("ServerGameWorkflow").AsSingle().NonLazy();
    }
}
