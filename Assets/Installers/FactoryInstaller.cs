using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class FactoryInstaller : MonoInstaller
{
    [SerializeField] private ResourceCatalog _resourceCatalog;
    [SerializeField] private RecipeCatalog _recipeCatalog;

    public override void InstallBindings()
    {
        Container.Bind<ResourceCatalog>().FromInstance(_resourceCatalog);
        Container.Bind<RecipeCatalog>().FromInstance(_recipeCatalog);

        Container.BindInterfacesAndSelfTo<Inventory>().AsSingle();
        Container.Bind<ProductionPlanner>().AsSingle();
        Container.BindInterfacesAndSelfTo<PlanExecutor>().AsSingle().NonLazy();
    }
}
