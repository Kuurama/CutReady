using System;
using BeatSaberMarkupLanguage.MenuButtons;
using Zenject;

namespace CutReady.Features.Settings;

internal sealed class SettingsMenuButton(MenuButtons buttons, SettingsFlowCoordinator flow)
    : IInitializable, IDisposable
{
    private readonly MenuButton _button = new("CutReady",
        "Warm up Beat Saber for your first cut and smooth out song browsing.", flow.Present);

    public void Initialize() => buttons.RegisterButton(_button);

    public void Dispose() => buttons.UnregisterButton(_button);
}
