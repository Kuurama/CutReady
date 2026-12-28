using HMUI;
using Zenject;

namespace CutReady.Features.Settings;

internal sealed class SettingsFlowCoordinator : FlowCoordinator
{
    [Inject] private readonly MainFlowCoordinator _main = null!;
    [Inject] private readonly SettingsView _view = null!;

    public void Present()
    {
        if (_main.isInTransition || _main.YoungestChildFlowCoordinatorOrSelf() != _main) return;

        _main.PresentFlowCoordinator(this);
    }

    protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
    {
        if (!firstActivation) return;

        SetTitle("CutReady");
        showBackButton = true;
        ProvideInitialViewControllers(_view);
    }

    protected override void BackButtonWasPressed(ViewController topView) => _main.DismissFlowCoordinator(this);
}
