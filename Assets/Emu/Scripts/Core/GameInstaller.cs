using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;
using Emu;

public class GameInstaller : MonoInstaller
{

    [SerializeField]
    GameObject gamePrefab;

    public override void InstallBindings()
    {
        Container.Bind<EmuGameManager>().FromComponentInNewPrefab(gamePrefab).WithGameObjectName("Game").AsSingle().NonLazy();
    }
}
