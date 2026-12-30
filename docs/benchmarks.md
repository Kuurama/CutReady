# CutReady desktop benchmarks

For standalone VR, see the [Steam Frame results](steam-frame.md).

These tests cover the [v1.0.0 release](https://github.com/Kuurama/CutReady/releases/tag/v1.0.0)
on Beat Saber 1.47.0 under desktop Proton with VR off. Each setting ran twice.
The desktop test switched warmup and adaptive pools together. The headset test measured them separately.

## First cut and note pools

**The longest frame around the first hit on the dense map fell from 50.5–52.5 ms to 23.4–23.9 ms.**
The 99th percentile (p99) across the full sample stayed near 8.2 ms. The lighter map changed little.

| Warmup and pools | Dense first cut | Dense p99 | Dense note pool | Lighter first cut | Lighter p99 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Off 1 | 50.5 ms | 8.1 ms | 25 → 39 | 8.2 ms | 7.4 ms |
| Off 2 | 52.5 ms | 8.2 ms | 25 → 39 | 7.5 ms | 7.4 ms |
| On 1 | 23.9 ms | 8.2 ms | 59 → 59 | 7.5 ms | 7.4 ms |
| On 2 | 23.4 ms | 8.2 ms | 59 → 59 | 7.5 ms | 7.5 ms |

Each run started a fresh game process. BeatLeader played the first 11.1 seconds of an Expert+ map
(`a0f1`, 127 cuts), returned to the menu and played 11.1 seconds of a Hard map (`a544`, 54 cuts).
The lighter map always ran second, after the game had already handled cuts.

**First cut** is the longest frame in a five-frame window centered on the first hit.
**Note pool** shows the starting and maximum number of note objects during the sample.
First-cut warmup and adaptive pools switched together in the order off, on, on, off.
GC at rest stayed on with Auto selected.

With preparation off, the pool first grew about three seconds after the first cut. The test
can’t separate the two features’ individual effects on frame time.

With preparation on, CutReady warmed up 97 targets over several menu frames in 75.3 and 77.2 ms total.
The longest batches took 4.6 and 5.0 ms. Preparing 34 extra notes during the dense map’s load took
6.8 and 6.5 ms. The estimate covers the whole map, while the sample peaked at 39 active notes.
The lighter map kept its original pool of 25.

## Song selection

**With GC at rest off, each run had one frame over 100 ms while browsing.** Both frames coincided
with a garbage collection. With it on, the longest frames were 33.9 and 33.7 ms. Browsing p99
changed little, and the managed heap grew further.

| GC at rest | Off 1 | Off 2 | On 1 | On 2 |
| --- | ---: | ---: | ---: | ---: |
| Longest browsing frame | 113.3 ms | 109.0 ms | 33.9 ms | 33.7 ms |
| Browsing p99 | 18.8 ms | 18.6 ms | 18.8 ms | 18.7 ms |
| Browsing frames over 50 ms | 1 | 1 | 0 | 0 |
| Collections while browsing | 1 | 1 | 0 | 0 |
| Longest idle frame | 7.8 ms | 7.4 ms | 7.6 ms | 7.3 ms |
| Collections while idle | 0 | 0 | 0 | 0 |
| Peak heap growth | 70.0 MiB | 61.7 MiB | 196.6 MiB | 197.0 MiB |
| Heap growth at end | 51.2 MiB | 57.7 MiB | 196.6 MiB | 197.0 MiB |

With BetterSongList loaded, the test selected five songs per second for 15 seconds, then left the
menu idle for four seconds. It cycled through four visible Expert+ charts (`14f20`, `15c25`, `16a2f`,
`16bb1`) using the song table’s selection callbacks. All 75 selections per run showed the expected
song details. Each run started a fresh process. The order for GC at rest was on, off, off, on,
with a fixed 320 MiB allowance and incremental GC disabled. Warmup and adaptive pools stayed on.

With GC at rest on, Unity could collect again 628 and 648 ms after the last selection.
It didn’t collect during either four-second idle period, so a pause could still happen later.
Heap growth measures the change in the game’s managed heap from just before the first selection.
The peak covers both browsing and idle. The final reading includes memory Unity may still reclaim.

## Test conditions

The test library contained 47 custom songs. The PC had a Ryzen 5 3600X, an RTX 2070 SUPER and 32 GiB of RAM.
The game ran under Proton Experimental in desktop batch mode at 800 × 450.
Frame times measure elapsed time between Unity frames. The tables use nearest-rank percentiles.
Collection counts come from `GC.CollectionCount(0)` and heap readings from `GC.GetTotalMemory(false)`.

## GC allowance lookup

On both [release builds](compatibility.md), the allowance lookup allocated **0 bytes**
over 100,000 calls per setting across Auto and all six fixed presets. The test ran 2,000 warmup calls
per setting on standalone Mono 6.14.1 and used `GC.GetAllocatedBytesForCurrentThread()`.
A control that created one object per call measured 16 bytes per call. This test isolates the lookup
from the rest of the game’s memory use.
