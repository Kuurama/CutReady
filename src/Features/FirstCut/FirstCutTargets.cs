using System;
using System.Collections.Generic;
using System.Reflection;
using IPA.Loader;
using SiraUtil.Logging;

namespace CutReady.Features.FirstCut;

/// <summary>
/// Resolve all declared overloads of each target. Only game types are compile-time dependencies.
/// </summary>
internal static class FirstCutTargets
{
    private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static
                                          | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly (Type Type, string[] Methods)[] _game =
    [
        (typeof(GameNoteController), [
            nameof(GameNoteController.HandleBigWasCutBySaber), nameof(GameNoteController.HandleSmallWasCutBySaber),
            nameof(GameNoteController.HandleCut)
        ]),
        (typeof(NoteBasicCutInfoHelper), [nameof(NoteBasicCutInfoHelper.GetBasicCutInfo)]),
        (typeof(NoteController), [nameof(NoteController.SendNoteWasCutEvent)]),
        (typeof(BeatmapObjectManager), [
            nameof(INoteControllerNoteWasCutEvent)
            + "." + nameof(INoteControllerNoteWasCutEvent.HandleNoteControllerNoteWasCut),
            nameof(BeatmapObjectManager.HandleNoteControllerNoteWasCut)
        ]),
        (typeof(ScoreController), [nameof(ScoreController.HandleNoteWasCut)]),
        (typeof(GoodCutScoringElement), [
            nameof(GoodCutScoringElement.Init), nameof(GoodCutScoringElement.HandleCutScoreBufferDidFinish)
        ]),
        (typeof(CutScoreBuffer), [
            nameof(CutScoreBuffer.Init), nameof(CutScoreBuffer.RefreshScores),
            nameof(CutScoreBuffer.HandleSaberSwingRatingCounterDidChange),
            nameof(CutScoreBuffer.HandleSaberSwingRatingCounterDidFinish)
        ]),
        (typeof(SaberSwingRatingCounter), [
            nameof(SaberSwingRatingCounter.Init), nameof(SaberSwingRatingCounter.ProcessNewData),
            nameof(SaberSwingRatingCounter.Finish)
        ]),
        (typeof(SaberMovementData), [nameof(SaberMovementData.ComputeSwingRating)]),
        (typeof(SaberSwingRating), [
            nameof(SaberSwingRating.BeforeCutStepRating), nameof(SaberSwingRating.AfterCutStepRating)
        ]),
        (typeof(ComboController), [nameof(ComboController.HandleNoteWasCut)]),
        (typeof(GameEnergyCounter), [nameof(GameEnergyCounter.HandleNoteWasCut)]),
        (typeof(NoteCutSoundEffectManager), [nameof(NoteCutSoundEffectManager.HandleNoteWasCut)]),
        (typeof(NoteCutSoundEffect), [nameof(NoteCutSoundEffect.NoteWasCut)]),
        (typeof(NoteCutCoreEffectsSpawner), [
            nameof(NoteCutCoreEffectsSpawner.HandleNoteWasCut),
            nameof(NoteCutCoreEffectsSpawner.PlayHitNoteHapticEffect),
            nameof(NoteCutCoreEffectsSpawner.SpawnNoteCutEffect)
        ]),
        (typeof(NoteCutScoreSpawner), [nameof(NoteCutScoreSpawner.HandleScoringForNoteStarted)]),
        (typeof(FlyingScoreSpawner), [
            nameof(FlyingScoreSpawner.SpawnFlyingScore), nameof(FlyingScoreSpawner.SpawnFlyingScoreNextFrame)
        ]),
        (typeof(FlyingObjectEffect), [nameof(FlyingObjectEffect.InitAndPresent), nameof(FlyingObjectEffect.Update)]),
        (typeof(FlyingScoreEffect), [
            nameof(FlyingScoreEffect.InitAndPresent), nameof(FlyingScoreEffect.RefreshScore),
            nameof(FlyingScoreEffect.ManualUpdate)
        ]),
        (typeof(NoteCutParticlesEffect), [nameof(NoteCutParticlesEffect.SpawnParticles)]),
        (typeof(NoteDebrisSpawner), [nameof(NoteDebrisSpawner.SpawnNoteDebris)]),
        (typeof(NoteDebris), [nameof(NoteDebris.Init)]),
        (typeof(NoteDebrisRigidbodyPhysics), [
            nameof(NoteDebrisRigidbodyPhysics.Init), nameof(NoteDebrisRigidbodyPhysics.FixedUpdate)
        ]),
        (typeof(NoteDebrisSimplePhysics), [
            nameof(NoteDebrisSimplePhysics.Init), nameof(NoteDebrisSimplePhysics.LateUpdate)
        ]),
        (typeof(BeatmapObjectExecutionRatingsRecorder), [
            nameof(BeatmapObjectExecutionRatingsRecorder.HandleScoringForNoteDidFinish)
        ]),
        (typeof(ScoreMultiplierUIController), [nameof(ScoreMultiplierUIController.HandleMultiplierDidChange)]),
        (typeof(ComboUIController), [nameof(ComboUIController.HandleComboDidChange)]),
        (typeof(BasicBeatmapObjectManager), [nameof(BasicBeatmapObjectManager.DespawnInternal)])
    ];

    private static readonly (string Id, (string TypeName, string[] Methods)[] Targets)[] _plugins =
    [
        (BeatLeaderAccessors.PluginId, [
            ("BeatLeader.PreSwingRatingEnhancerPatch", ["Postfix"]),
            ("BeatLeader.PostSwingRatingEnhancerPatch", ["Prefix", "Postfix"]),
            ("BeatLeader.Utils.AbstractReplayUtils", ["SaturateNoteCutInfo"]),
            ("BeatLeader.ReplayRecorder", ["OnNoteWasCut", "OnScoringDidFinish"]),
            ("BeatLeader.Replayer.Emulation.ReplayerNotesCutter", [
                "HandleNoteBeatmapEventDequeued", "ProcessNote", "TryFindSpawnedNote", "HandleNoteWasDespawned"
            ]),
            ("BeatLeader.Replayer.Emulation.ReplayerScoreProcessor", [
                "HandleNoteBeatmapEventDequeued", "SimulateNoteWasCut", "SetupEmulator", "GoodCutScoringInitPostfix",
                "FinishSaberSwingRatingCounter", "NoteWasProcessedPostfix"
            ]),
            ("BeatLeader.Replayer.BeatmapVisualsController", [
                "HandleNoteBeatmapEventDequeued", "HandleQueueAdjustFinished",
                "ModifyEnergyPanel", "PauseCutScoreSpawner"
            ])
        ]),
        ("I Forgor", [
            ("IForgor.Recorders.NoteRecorder", ["OnNoteWasCut", "ProcessNote"])
        ]),
        ("ScoreSaber", [
            ("ScoreSaber.Patches.PatchNoteCutSoundEffect", ["Prefix"]),
            ("ScoreSaber.Features.Replays.Recorders.NoteEventRecorder", [
                "ScoreController_scoringForNoteFinishedEvent", "CreateCutEvent"
            ])
        ]),
        ("BeatSaberPlus_SongOverlay", [
            ("BeatSaberPlus_SongOverlay.Network.OverlayServer", [
                "ScoreController_noteWasCutEvent", "ScoreController_scoreDidChangeEvent"
            ])
        ]),
        ("Counters+", [
            ("CountersPlus.Counters.Event_Broadcasters.NoteEventBroadcaster", ["NoteWasCutEvent"]),
            ("CountersPlus.Counters.CutCounter", ["ScoreController_scoringForNoteFinishedEvent"])
        ])
    ];

    internal static IEnumerable<MethodInfo> Resolve(SiraLog log)
    {
        foreach (var (methods, names) in ResolveGroups(log))
        foreach (var method in methods)
        {
            if (Array.IndexOf(names, method.Name) < 0) continue;
            if (CanCompile(method, log)) yield return method;
        }
    }

    private static IEnumerable<(MethodInfo[] Methods, string[] Names)> ResolveGroups(SiraLog log)
    {
        foreach (var (type, names) in _game)
            yield return (type.GetMethods(Declared), names);

        foreach (var (id, targets) in _plugins)
        {
            if (PluginManager.GetPluginFromId(id)?.Assembly is not { IsDynamic: false } assembly) continue;

            foreach (var (typeName, names) in targets)
            {
                MethodInfo[]? methods;
                try
                {
                    methods = assembly.GetType(typeName)?.GetMethods(Declared);
                }
                catch (Exception exception)
                {
                    // A missing dependency in one mod must not stop discovery in the others.
                    log.Debug($"Skipped {typeName}. {exception.Message}");
                    continue;
                }

                if (methods is not null) yield return (methods, names);
            }
        }
    }

    private static bool CanCompile(MethodInfo method, SiraLog log)
    {
        // Managed IL has both masks clear. Internal calls are implemented by the runtime.
        const int excluded = (int)MethodImplAttributes.CodeTypeMask
                             | (int)MethodImplAttributes.ManagedMask
                             | (int)MethodImplAttributes.InternalCall;

        try
        {
            return method is { IsAbstract: false, IsSpecialName: false, ContainsGenericParameters: false }
                   && (method.Attributes & MethodAttributes.PinvokeImpl) == 0
                   && ((int)method.GetMethodImplementationFlags() & excluded) == 0;
        }
        catch (Exception exception)
        {
            log.Debug($"Skipped {method.Name}. {exception.Message}");
            return false;
        }
    }
}
