using CutReady.Features.FirstCut;
using CutReady.Features.MenuGc;
using CutReady.Features.ObjectPools;
using CutReady.Features.Settings;
using IPA;
using IPA.Config.Stores;
using IPA.Logging;
using SiraUtil.Zenject;
using IPAConfig = IPA.Config.Config;

namespace CutReady;

[Plugin(RuntimeOptions.SingleStartInit)]
public sealed class Plugin
{
    [Init]
    public Plugin(Zenjector zenjector, Logger logger, IPAConfig config)
    {
        zenjector.UseLogger(logger);
        var settings = config.Generated<CutReadyConfig>();
        zenjector.Install(Location.App, container => container.BindInstance(settings));

        zenjector.Install<SettingsInstaller>(Location.Menu);
        zenjector.Install<FirstCutInstaller>(Location.Menu);
        zenjector.Install<MenuGcInstaller>(Location.Menu);
        zenjector.Install<ObjectPoolsInstaller>(Location.StandardPlayer);
    }
}
