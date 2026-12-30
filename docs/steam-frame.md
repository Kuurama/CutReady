# CutReady on Steam Frame

**First-cut warmup shortened the opening hitch by about 63%** in a standalone replay test.
Adaptive pools moved extra note creation into loading. The tests found little change in
sustained frame times.

## First cut and note pools in v1.0.0

| What we measured | Feature off | Feature on |
| --- | ---: | ---: |
| First-cut warmup · peak frame time around the first hit | 89.6 ms | 33.2 ms |
| First-cut warmup · 99th percentile over the full excerpt | 15.5 ms | 15.4 ms |
| Adaptive pools · note capacity at start → peak | 25 → 39 | 55 → 55 |
| Adaptive pools · frames in which the note pool grew | 14 | 0 |

**First-cut warmup** runs in small batches in the menu. A single compilation can take longer
than the scheduler's time budget. At 90 Hz, a refresh takes 11.1 ms, so even the shorter hitch can
still be visible.

**Adaptive pools** prepared 30 extra notes during loading in 10.8–14.6 ms. The excerpt peaked at
39 active notes. CutReady estimates capacity for the whole map, which explains the spare slots.
The game can still expand a pool if it needs more objects.

**GC at rest** was tested with Auto during 75 song selections over 15 seconds per launch.
Neither setting recorded a collection while browsing, so this test couldn't establish a benefit
for Frame users. The [desktop browsing test](benchmarks.md#song-selection) recorded collections
and shows the memory trade-off.

### How we measured it

Beat Saber 1.47.0 ran locally on one stationary, unworn Steam Frame using the ARM64 Windows build
through Proton 11 and SteamVR. The display ran at 90 Hz with 1728 × 1728 per eye, 2× MSAA,
bloom on and launcher foveation off. All tests used offline BeatLeader replays with submission disabled.

Each of the eight combinations of the three switches ran once in a fresh game process.
Each comparison uses the four launches per switch state, balanced across the other switches.
The table covers the first 35 seconds of the same Expert+ Standard replay, with 361 cuts per launch.
Only the first play counted, because a retry can reuse code the game has already compiled.
Timing values are medians across launches. The pool counts were identical within each group.

The first-hit peak is the longest of five Unity frame intervals centered on the first cut.
The 99th percentile uses the nearest rank across the excerpt. These intervals include waits.
They measure how the game updated. Headset presentation timing and controller latency can differ.

[Install and settings](../README.md#install) · [Compatibility and testing](compatibility.md)
