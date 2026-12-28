using Zenject;

namespace CutReady.Features.FirstCut;

internal sealed class FirstCutInstaller : Installer
{
    public override void InstallBindings()
    {
        if (MenuWarmup.Complete) return;
        Container.BindInterfacesTo<MenuWarmup>().AsSingle();
    }
}
