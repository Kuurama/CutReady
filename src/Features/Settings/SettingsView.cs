using System.Collections;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components.Settings;
using BeatSaberMarkupLanguage.ViewControllers;
using CutReady.Features.MenuGc;
using HMUI;
using UnityEngine.UI;
using Zenject;

namespace CutReady.Features.Settings;

[ViewDefinition("CutReady.Features.Settings.Settings.bsml")]
internal sealed class SettingsView : BSMLAutomaticViewController
{
    [Inject, UIValue("config")] private readonly CutReadyConfig _config = null!;
    [UIComponent("growth")] private readonly ListSetting _growth = null!;

    private int? _displayedAutoMiB;

    [UIValue("choices")] private IList Choices => MemoryAllowance.Choices;

    [UIValue("allowance")]
    private int Allowance { get => MemoryAllowance.Preset(_config.GcGrowthMiB); set => _config.GcGrowthMiB = value; }

    private void Update()
    {
        if (_displayedAutoMiB is { } shown && _growth && shown != MemoryProbe.AutoMiB())
            _growth.ReceiveValue();
    }

    [UIAction("#post-parse")]
    private void BindHelpTargets()
    {
        // One continuous hover target covers the title, its italic overhang and the info icon.
        foreach (var hint in GetComponentsInChildren<HoverHint>(true))
            if (!hint.TryGetComponent<Graphic>(out _))
                hint.gameObject.AddComponent<Touchable>();
    }

    [UIAction("format-allowance")]
    private string FormatAllowance(int value)
    {
        _displayedAutoMiB = value == 0 ? MemoryProbe.AutoMiB() : null;
        return _displayedAutoMiB switch
        {
            null => $"{value} MiB",
            0 => "Auto (off)",
            var budget => $"Auto ({budget} MiB)"
        };
    }
}
