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
        (typeof(BeatmapObjectSpawnController), [nameof(BeatmapObjectSpawnController.HandleNoteDataCallback)]),
        (typeof(BeatmapObjectSpawnMovementData), [nameof(BeatmapObjectSpawnMovementData.GetJumpingNoteSpawnData)]),
        (typeof(BasicBeatmapObjectManager), [
            nameof(BasicBeatmapObjectManager.ProcessNoteData), nameof(BasicBeatmapObjectManager.DespawnInternal)
        ]),
        (typeof(NoteMovement), [nameof(NoteMovement.Init), nameof(NoteMovement.ManualUpdate)]),
        (typeof(NoteFloorMovement), [nameof(NoteFloorMovement.Init), nameof(NoteFloorMovement.SetToStart)]),
        (typeof(NoteJump), [nameof(NoteJump.ManualUpdate)]),
        (typeof(GameNoteController), [
            nameof(GameNoteController.HandleBigWasCutBySaber), nameof(GameNoteController.HandleSmallWasCutBySaber),
            nameof(GameNoteController.HandleCut)
        ]),
        (typeof(NoteBasicCutInfoHelper), [nameof(NoteBasicCutInfoHelper.GetBasicCutInfo)]),
        (typeof(NoteController), [nameof(NoteController.Init), nameof(NoteController.SendNoteWasCutEvent)]),
        (typeof(BeatmapObjectManager), [
            nameof(INoteControllerNoteWasCutEvent)
            + "." + nameof(INoteControllerNoteWasCutEvent.HandleNoteControllerNoteWasCut),
            nameof(BeatmapObjectManager.HandleNoteControllerNoteWasCut)
        ]),
        (typeof(ScoreController), [
            nameof(ScoreController.HandleNoteWasCut), nameof(ScoreController.HasMultipleNotesOnBeat),
            nameof(ScoreController.DespawnScoringElement)
        ]),
        (typeof(MultiplierValuesRecorder), [nameof(MultiplierValuesRecorder.HandleScoreControllerMultiplierDidChange)]),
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
        (typeof(GameEnergyCounter), [nameof(GameEnergyCounter.HandleNoteWasCut), nameof(GameEnergyCounter.ProcessEnergyChange)]),
        // SpawnNoteCutSoundEffect and UpdateTailPriority exist on 1.47.0 only.
        // Matching declared methods by name skips both on 1.44.1.
        (typeof(NoteCutSoundEffectManager), [
            nameof(NoteCutSoundEffectManager.HandleNoteWasCut), "SpawnNoteCutSoundEffect",
            nameof(NoteCutSoundEffectManager.HandleNoteCutSoundEffectDidFinish)
        ]),
        (typeof(NoteCutSoundEffect), [
            nameof(NoteCutSoundEffect.Init), nameof(NoteCutSoundEffect.OnLateUpdate), nameof(NoteCutSoundEffect.NoteWasCut),
            "UpdateTailPriority", nameof(NoteCutSoundEffect.StopPlayingAndFinish)
        ]),
        (typeof(BombCutSoundEffectManager), [nameof(BombCutSoundEffectManager.HandleNoteWasCut)]),
        (typeof(NoteCutHapticEffect), [nameof(NoteCutHapticEffect.HitNote)]),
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
        (typeof(ComboUIController), [nameof(ComboUIController.HandleComboDidChange)])
    ];

    private static readonly (string Id, (string TypeName, string[] Methods)[] Targets)[] _plugins =
    [
        (BeatLeaderAccessors.PluginId, [
            ("BeatLeader.PreSwingRatingEnhancerPatch", ["Postfix"]),
            ("BeatLeader.PostSwingRatingEnhancerPatch", ["Prefix", "Postfix"]),
            ("BeatLeader.Utils.AbstractReplayUtils", ["SaturateNoteCutInfo"]),
            ("BeatLeader.ReplayRecorder", ["OnNoteWasCut", "OnScoringDidFinish"]),
            ("BeatLeader.Replayer.Emulation.ReplayScoreEventsProcessor", ["HandleScoreEventDequeued"]),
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
            ]),
            ("BeatLeader.Replayer.ReplayFinishController", ["HandleLevelFailed"])
        ]),
        ("MappingExtensions", [
            ("MappingExtensions.HarmonyPatches.BeatmapObjectSpawnMovementDataGetNoteOffsetPatch", ["Postfix"])
        ]),
        ("BeatSaberPlus_NoteTweaker", [
            ("BeatSaberPlus_NoteTweaker.Patches.PColorNoteVisuals", ["Postfix"]),
            ("BeatSaberPlus_NoteTweaker.Patches.PBombNoteController", ["Postfix"])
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
            ("CountersPlus.Counters.CutCounter", ["ScoreController_scoringForNoteFinishedEvent", "UpdateLabels"])
        ]),
        ("PracticePlugin", [
            ("PracticePlugin.Models.LevelFinishChecker", ["OnGameEnergyDidReach0Event"])
        ])
    ];

    // At zero energy GameEnergyUIPanel starts a Timeline. Limit warmup to the managed
    // graph construction and evaluation methods observed on the first two frames.
    private static readonly (string TypeName, string[] Methods)[] _timeline =
    [
        ("UnityEngine.Timeline.TimelineAsset", [
            "CreatePlayable", "UpdateRootTrackCache", "UpdateOutputTrackCache", "AddSubTracksRecursive",
            "CalculateItemsDuration"
        ]),
        ("UnityEngine.Timeline.TrackAsset", [
            "CreateMixerPlayableGraph", "CreatePlayableGraph", "IsCompilable", "SortClips", "UpdateChildTrackCache",
            "GatherCompilableTracks", "CompileClips", "GetEvaluationTime", "CreateNotificationsPlayable"
        ]),
        ("UnityEngine.Timeline.TimelinePlayable", [
            "Create", "Compile", "CompileTrackList", "CreateTrackPlayable", "CreateTrackOutput", "Evaluate",
            "InvokeOutputCallbacks" // Absent from the Timeline package in 1.44.1.
        ]),
        ("UnityEngine.Timeline.AnimationTrack", [
            "CreateMixerPlayableGraph", "CreateInfiniteTrackPlayable", "GetBinding"
        ]),
        ("UnityEngine.Timeline.ControlPlayableAsset", [
            "CreatePlayable", "UpdateDurationAndLoopFlag", "CreateActivationPlayable",
            "SearchHierarchyAndConnectDirector", "SearchHierarchyAndConnectParticleSystem",
            "SearchHierarchyAndConnectControlableScripts"
        ]),
        ("UnityEngine.Timeline.AnimationOutputWeightProcessor", ["FindMixers"]),
        ("UnityEngine.Timeline.Extrapolation", ["CalculateExtrapolationTimes"]),
        ("UnityEngine.Timeline.WeightUtility", ["NormalizeMixer"])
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
            foreach (var group in ResolveNamedGroups(assembly, targets, log)) yield return group;
        }

        // Defer this less frequent path until first-cut work is done.
        foreach (var group in ResolveTimeline(log)) yield return group;
    }

    private static IEnumerable<(MethodInfo[] Methods, string[] Names)> ResolveTimeline(SiraLog log)
    {
        // Never load a package for warmup.
        var timeline = Array.Find(AppDomain.CurrentDomain.GetAssemblies(),
            static assembly => !assembly.IsDynamic && assembly.GetName().Name == "Unity.Timeline");
        return timeline is null ? [] : ResolveNamedGroups(timeline, _timeline, log);
    }

    private static IEnumerable<(MethodInfo[] Methods, string[] Names)> ResolveNamedGroups(
        Assembly assembly, (string TypeName, string[] Methods)[] targets, SiraLog log)
    {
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
