using System;
using System.Diagnostics;
using SiraUtil.Logging;
using Zenject;

namespace CutReady.Features.ObjectPools;

internal sealed class PoolPreparation(
    [InjectOptional] IBeatmapObjectSpawner? spawner,
    [InjectOptional] IReadonlyBeatmapData? beatmap,
    [InjectOptional] IVariableMovementDataProvider? movement,
    [InjectOptional(Id = NoteData.GameplayType.Normal)] GameNoteController.Pool? notes,
    [InjectOptional] BombNoteController.Pool? bombs,
    [InjectOptional] ObstacleController.Pool? walls,
    SiraLog log)
{
    private const int MaxExtraObjects = 80;
    private const int PreparationBudgetMs = 25;
    private const float SpawnMarginSeconds = 0.02f;

    public void Prepare()
    {
        try
        {
            if (spawner is not BasicBeatmapObjectManager) return;
            if (beatmap is not { areValid: true } || movement is null) return;

            var timer = Stopwatch.StartNew();
            var lead = movement.spawnAheadTime;
            var tail = Math.Max(movement.halfJumpDuration, lead - movement.moveDuration);

            if (lead <= 0 || tail <= 0 || !float.IsFinite(lead + tail)) return;

            var targets = new PoolTargets(lead + tail + SpawnMarginSeconds);

            if (!targets.Scan(beatmap, timer, PreparationBudgetMs))
            {
                log.Debug("Map scan exceeded the preparation budget. Keeping existing pool sizes.");
                return;
            }

            var remaining = MaxExtraObjects;
            var addedNotes = Grow(notes, targets.Notes, timer, ref remaining);
            var addedBombs = Grow(bombs, targets.Bombs, timer, ref remaining);
            var addedWalls = Grow(walls, targets.Walls, timer, ref remaining);

            log.Info($"Prepared {addedNotes} extra notes, {addedBombs} bombs and {addedWalls} walls "
                     + $"in {timer.Elapsed.TotalMilliseconds:F1} ms.");
        }
        catch (Exception exception)
        {
            // Zenject can still expand each pool normally during play.
            log.Warn($"Pool preparation stopped. {exception.Message}");
        }
    }

    private static int Grow(IMemoryPool? pool, int target, Stopwatch timer, ref int remaining)
    {
        if (pool is null || pool.NumActive != 0 || target <= pool.NumTotal) return 0;

        var extra = Math.Min(remaining, target - pool.NumTotal);
        var added = 0;

        while (added < extra && timer.ElapsedMilliseconds < PreparationBudgetMs)
        {
            pool.ExpandBy(1);
            added++;
            remaining--;
        }

        return added;
    }
}
