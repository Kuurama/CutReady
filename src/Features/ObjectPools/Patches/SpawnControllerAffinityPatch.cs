using SiraUtil.Affinity;
using Zenject;

namespace CutReady.Features.ObjectPools.Patches;

/// <summary>
/// Runs after movement initialization and all didInitEvent listeners, before the first spawn tick.
/// </summary>
internal sealed class SpawnControllerAffinityPatch(
    [InjectOptional] BeatmapObjectSpawnController? controller,
    PoolPreparation preparation) : IAffinity
{
    [AffinityPostfix]
    [AffinityPatch(typeof(BeatmapObjectSpawnController), nameof(BeatmapObjectSpawnController.Start))]
    private void StartPostfix(BeatmapObjectSpawnController __instance)
    {
        if (__instance == controller && __instance.isInitialized)
            preparation.Prepare();
    }
}
