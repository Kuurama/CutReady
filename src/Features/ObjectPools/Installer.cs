using CutReady.Features.ObjectPools.Patches;
using Zenject;

namespace CutReady.Features.ObjectPools;

internal sealed class ObjectPoolsInstaller(CutReadyConfig config) : Installer
{
    public override void InstallBindings()
    {
        if (!config.AdaptivePools) return;

        Container.Bind<PoolPreparation>().AsSingle();
        Container.BindInterfacesTo<SpawnControllerAffinityPatch>().AsSingle();
    }
}
