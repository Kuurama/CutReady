using CutReady.Features.MenuGc.Patches;
using Zenject;

namespace CutReady.Features.MenuGc;

internal sealed class MenuGcInstaller : Installer
{
    public override void InstallBindings()
    {
        Container.BindInterfacesAndSelfTo<MenuCollection>().AsSingle();
        Container.BindInterfacesTo<SongSelectionAffinityPatch>().AsSingle();
    }
}
