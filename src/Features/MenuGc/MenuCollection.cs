using System;
using HMUI;
using SiraUtil.Logging;
using UnityEngine;
using UnityEngine.Scripting;
using Zenject;

namespace CutReady.Features.MenuGc;

/// <summary>
/// A collection window belongs to a visible song table. Any other change to Unity's global GC mode
/// ends our ownership, even if another plugin switches it back to disabled later.
/// </summary>
internal sealed class MenuCollection(GameScenesManager scenes, CutReadyConfig config, SiraLog log)
    : IInitializable, ITickable, IDisposable
{
    private const double SampleSeconds = 0.05;
    private readonly CollectionWindow _window = new();
    private bool _initialized;
    private double _nextSample;
    private float _position;
    private TableView? _table;

    public void Initialize()
    {
        scenes.transitionDidStartEvent += OnTransition;
        GarbageCollector.GCModeChanged += OnModeChanged;
        _initialized = true;
    }

    public void Tick()
    {
        if (_table is null) return;

        var now = Time.realtimeSinceStartupAsDouble;
        if (now < _nextSample) return;

        _nextSample = now + SampleSeconds;
        if (!config.GcAtRest || scenes.isInTransition || !_table || !_table.isActiveAndEnabled || !_table.scrollView)
        {
            Resume();
            return;
        }

        var position = _table.scrollView.position;
        if (!Mathf.Approximately(position, _position))
        {
            _position = position;
            _window.RecordActivity(now);
        }

        var decision = _window.Evaluate(now, GC.GetTotalMemory(false), GrowthAllowanceMiB());
        if (decision == CollectionDecision.Defer) return;

        Resume();
        if (decision == CollectionDecision.LimitReached)
            log.Debug("Resumed automatic collection at the song browsing limit.");
    }

    public void Dispose()
    {
        _initialized = false;
        scenes.transitionDidStartEvent -= OnTransition;
        GarbageCollector.GCModeChanged -= OnModeChanged;
        Resume();
    }

    public void OnSelection(TableView table)
    {
        if (!_initialized || !config.GcAtRest || scenes.isInTransition) return;
        if (!table || !table.isActiveAndEnabled || !table.scrollView) return;

        var now = Time.realtimeSinceStartupAsDouble;
        if (_table is not null && _table != table) Resume();
        if (_table is not null)
        {
            _window.RecordActivity(now);
            return;
        }

        if (GarbageCollector.GCMode != GarbageCollector.Mode.Enabled) return;

        var allowance = GrowthAllowanceMiB();
        if (allowance == 0) return;
        if (!_window.TryStart(now, GC.GetTotalMemory(false), GC.CollectionCount(0), allowance)) return;

        _position = table.scrollView.position;
        _nextSample = now + SampleSeconds;
        _table = table;
        GarbageCollector.GCMode = GarbageCollector.Mode.Disabled;
    }

    private int GrowthAllowanceMiB() => MemoryAllowance.Preset(config.GcGrowthMiB) switch
    {
        0 => MemoryProbe.AutoMiB(),
        var preset => preset
    };

    private void OnTransition(GameScenesManager.SceneTransitionType type, float duration) => Resume();

    private void OnModeChanged(GarbageCollector.Mode mode)
    {
        if (mode != GarbageCollector.Mode.Disabled) _table = null;
    }

    private void Resume()
    {
        if (_table is null) return;

        _table = null;
        if (GarbageCollector.GCMode == GarbageCollector.Mode.Disabled)
            GarbageCollector.GCMode = GarbageCollector.Mode.Enabled;
    }
}
