using Zenject;

namespace CutReady.Features.Settings;

internal sealed class SettingsInstaller : Installer
{
    public override void InstallBindings()
    {
        Container.Bind<SettingsView>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<SettingsFlowCoordinator>().FromNewComponentOnNewGameObject().AsSingle();
        Container.BindInterfacesTo<SettingsMenuButton>().AsSingle();
    }
}
