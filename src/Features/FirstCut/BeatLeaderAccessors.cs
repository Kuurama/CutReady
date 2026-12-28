using System;
using System.Collections.Generic;
using IPA.Loader;
using IPA.Utilities;
using UnityEngine;
using UnityEngine.UI;
using SwingCounter = SaberSwingRatingCounter;

namespace CutReady.Features.FirstCut;

/// <summary>
/// BeatLeader uses BSIPA's GetField and SetField. Populate their shared cache without
/// loading BeatLeader, creating a game object or reading a player's swing data.
/// </summary>
internal static class BeatLeaderAccessors
{
    internal const string PluginId = "BeatLeader";

    internal static IEnumerable<Action> Resolve()
    {
        if (PluginManager.GetPluginFromId(PluginId) is null) yield break;

        // Pre-swing history.
        yield return static () =>
            FieldAccessor<SaberMovementData, BladeMovementDataElement[]>.GetAccessor(nameof(SaberMovementData._data));
        yield return static () =>
            FieldAccessor<SaberMovementData, int>.GetAccessor(nameof(SaberMovementData._nextAddIndex));
        yield return static () =>
            FieldAccessor<SaberMovementData, int>.GetAccessor(nameof(SaberMovementData._validCount));

        // Follow-through, including both sides of the note plane.
        yield return static () => FieldAccessor<SwingCounter, bool>.GetAccessor(nameof(SwingCounter._notePlaneWasCut));
        yield return static () => FieldAccessor<SwingCounter, bool>.GetAccessor(nameof(SwingCounter._rateAfterCut));
        yield return static () => FieldAccessor<SwingCounter, Plane>.GetAccessor(nameof(SwingCounter._notePlane));
        yield return static () =>
            FieldAccessor<SwingCounter, Vector3>.GetAccessor(nameof(SwingCounter._cutPlaneNormal));
        yield return static () => FieldAccessor<SwingCounter, Vector3>.GetAccessor(nameof(SwingCounter._cutTopPos));
        yield return static () => FieldAccessor<SwingCounter, Vector3>.GetAccessor(nameof(SwingCounter._cutBottomPos));
        yield return static () =>
            FieldAccessor<SwingCounter, Vector3>.GetAccessor(nameof(SwingCounter._afterCutTopPos));
        yield return static () =>
            FieldAccessor<SwingCounter, Vector3>.GetAccessor(nameof(SwingCounter._afterCutBottomPos));

        // Scoring and recording.
        yield return static () =>
            FieldAccessor<GoodCutScoringElement, CutScoreBuffer>.GetAccessor(
                nameof(GoodCutScoringElement._cutScoreBuffer));
        yield return static () =>
            FieldAccessor<CutScoreBuffer, SwingCounter>.GetAccessor(nameof(CutScoreBuffer._saberSwingRatingCounter));
        yield return static () =>
            FieldAccessor<SwingCounter, ISaberMovementData>.GetAccessor(nameof(SwingCounter._saberMovementData));

        // Replay playback.
        yield return static () => FieldAccessor<SwingCounter, float>.GetAccessor(nameof(SwingCounter._beforeCutRating));
        yield return static () => FieldAccessor<SwingCounter, float>.GetAccessor(nameof(SwingCounter._afterCutRating));
        yield return static () =>
            FieldAccessor<GameEnergyCounter, bool>.GetAccessor(nameof(GameEnergyCounter._didReach0Energy));
        yield return static () =>
            FieldAccessor<GameEnergyUIPanel, Image>.GetAccessor(nameof(GameEnergyUIPanel._energyBar));
    }
}
