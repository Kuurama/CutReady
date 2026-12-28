using System.Diagnostics;

namespace CutReady.Features.ObjectPools;

internal sealed class PoolTargets(float lifetimeSeconds)
{
    private readonly PeakWindow _bombs = new(64);
    private readonly PeakWindow _notes = new(96);
    private readonly PeakWindow _walls = new(64);

    public int Notes => _notes.Peak;
    public int Bombs => _bombs.Peak;
    public int Walls => _walls.Peak;

    public bool Scan(IReadonlyBeatmapData beatmap, Stopwatch timer, int budgetMs)
    {
        var visited = 0;

        // All three pools use the same spawn lead. Shifting every interval forward
        // by that lead lets us use the map's ordered beat times as interval starts.
        foreach (var item in beatmap.allBeatmapDataItems)
        {
            if (++visited % 1024 == 0 && timer.ElapsedMilliseconds >= budgetMs) return false;

            switch (item)
            {
                case NoteData { gameplayType: NoteData.GameplayType.Normal } note:
                    _notes.Add(note.time, note.time + lifetimeSeconds);
                    break;
                case NoteData { gameplayType: NoteData.GameplayType.Bomb } bomb:
                    _bombs.Add(bomb.time, bomb.time + lifetimeSeconds);
                    break;
                case ObstacleData wall:
                    _walls.Add(wall.time, wall.time + lifetimeSeconds + wall.duration);
                    break;
            }
        }

        return true;
    }
}
