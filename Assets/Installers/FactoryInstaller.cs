using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class FactoryInstaller : MonoInstaller
{
    [SerializeField] private ResourceCatalog _resourceCatalog;

    public override void InstallBindings()
    {
        Container.Bind<ResourceCatalog>().FromInstance(_resourceCatalog);

        Container.BindInterfacesAndSelfTo<Inventory>().AsSingle();
    }
}
