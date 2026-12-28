# CutReady

[![Add to Encore](https://img.shields.io/badge/Add_to-Encore-6746c3?style=for-the-badge)](https://kuurama.github.io/CutReady/encore/) · [Encore setup](encore/README.md)

CutReady is a Beat Saber PC mod that **prepares the game for your first cut while you’re still in the menu**.

Beat Saber can stutter on that first hit as it compiles code for scoring, sound and particle effects.
CutReady starts that work in small batches while you pick a song, leaving less to do when your saber connects.

As a solo map loads, CutReady estimates how many notes, bombs and walls can be active at once.
It prepares extra objects ahead of time so the game can reuse them during dense sections.

It also helps keep song browsing smooth by letting garbage collection wait until you pause between selections.

[Benchmarks](docs/benchmarks.md) · [Compatibility checks](docs/compatibility.md#desktop-checks) · [Build and test](docs/compatibility.md#build-and-test)

## Install

In Encore, choose **Add repository**, then select **CutReady** under **Mods**.
Encore picks the build for your game version.

For a manual install, use BSIPA 4.3.8 or later in 4.x, BeatSaberMarkupLanguage 1.14 or later in 1.x
and the matching SiraUtil version. Leaderboard mods are optional.

| Beat Saber | SiraUtil | Release ZIP |
| --- | --- | --- |
| 1.47.0 | 3.5.2 or later in 3.x | `CutReady-1.0.0-bs1.47.0.zip` |
| 1.44.1 | 3.3.1 or later in 3.3.x | `CutReady-1.0.0-bs1.44.1.zip` |

Close the game and extract the ZIP into the game folder. To uninstall, remove `Plugins/CutReady.dll`.

## Settings

Open **CutReady** on the left of the main menu. Point at a setting’s name or info icon for help.
All three switches default to on. BSIPA saves changes to `UserData/CutReady.json`.

| Setting | What changes in game |
| --- | --- |
| **First-cut warmup** · `FirstCutWarmup` | Warms up code for cuts, scoring and effects in the menu. Turn it off and restart to skip warmup entirely. |
| **Adaptive object pools** · `AdaptivePools` | Prepares extra notes, bombs and walls for solo play. Dense maps may take longer to load. |
| **GC at rest** · `GcAtRest` | Delays garbage collection until about 0.6 seconds after you stop selecting or scrolling. A pause can still happen later. |
| **GC growth allowance** · `GcGrowthMiB` | Sets how much the managed heap can grow before Unity can collect again. |

Start with **Auto**. The selector shows the current allowance, or **Auto (off)** when memory is tight.
The delay ends after 20 seconds or when memory growth reaches the allowance. CutReady checks every 50 ms.

<details>
<summary>How Auto chooses the allowance</summary>

Auto (`0`) picks the largest preset that fits both 1/16 of available RAM and 1/72 of total RAM.
It checks at most once per second. These examples assume a fresh reading.

| Total RAM | Maximum allowance | Available RAM needed |
| --- | ---: | ---: |
| 8 GiB | 96 MiB | 1.5 GiB |
| 16 GiB | 192 MiB | 3 GiB |
| 32 GiB or more | 320 MiB | 5 GiB |

Auto drops the allowance as available RAM falls. Moving up requires another 256 MiB of free RAM.
If available RAM cannot be read, Auto uses 64 MiB with at least 7 GiB of reported total RAM.
Otherwise it leaves collection enabled. A previous low-memory stop stays in effect until a successful reading.

A fixed allowance of 64, 96, 128, 192, 256 or 320 MiB bypasses those RAM checks.
The allowance tracks growth since the first selection in a collection cycle. It reserves no memory
and places no limit on the game's total memory use.

</details>
