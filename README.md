# CutReady

[![Add to Encore](https://img.shields.io/badge/Add_to-Encore-6746c3?style=for-the-badge)](https://kuurama.github.io/CutReady/encore/) · [Encore setup](encore/README.md)

CutReady helps keep **song selection and scrolling smooth** and **reduces first-cut stutter**
in Beat Saber on PC.

When you select a song, **GC at rest** can delay Unity’s garbage collection while you keep scrolling
or switching songs. That makes a long pause less likely while you browse.

In a [desktop test with 75 song selections in 15 seconds](docs/benchmarks.md#song-selection),
the longest browsing frames measured **109–113 ms** with GC at rest off and **about 34 ms** with it on.

While you choose a song, **first-cut warmup** prepares scoring, sound and effects code in small
batches. As a solo map loads, **adaptive pools** prepare extra notes, bombs and walls for the game
to reuse in dense sections.

## Steam Frame

For standalone play through Encore, install the **PC build that matches your game version**.
Start with the three default switches on and the memory allowance set to **Auto**.

On a Steam Frame running Beat Saber 1.47.0, warmup cut the median peak frame time around the
first hit from **89.6 ms to 33.2 ms**. With adaptive pools on, the game prepared 30 extra notes
during loading and never had to grow the note pool during the 35-second replay excerpt.
Frame times across the full excerpt changed little.

[Steam Frame results](docs/steam-frame.md) · [Desktop benchmarks](docs/benchmarks.md) ·
[Compatibility](docs/compatibility.md) · [Build and test](docs/compatibility.md#build-and-test)

## Install

Open [Add to Encore](https://kuurama.github.io/CutReady/encore/), choose **Add repository**,
then select **CutReady** under **Mods**.
Encore picks the build for your game version.

For a manual install, use BSIPA 4.3.8 or later in 4.x, BeatSaberMarkupLanguage 1.14 or later in 1.x
and the matching SiraUtil version. Leaderboard mods are optional.

| Beat Saber | SiraUtil | Release ZIP |
| --- | --- | --- |
| 1.47.0 | 3.5.2 or later in 3.x | [CutReady-1.0.0-bs1.47.0.zip](https://github.com/Kuurama/CutReady/releases/download/v1.0.0/CutReady-1.0.0-bs1.47.0.zip) |
| 1.44.1 | 3.3.1 or later in 3.3.x | [CutReady-1.0.0-bs1.44.1.zip](https://github.com/Kuurama/CutReady/releases/download/v1.0.0/CutReady-1.0.0-bs1.44.1.zip) |

Close the game and extract the ZIP into the game folder. To uninstall, remove `Plugins/CutReady.dll`.

## Settings

Open **CutReady** on the left of the main menu. Point at a setting’s name or info icon for help.
All three switches default to on. BSIPA saves changes to `UserData/CutReady.json`.

| Setting | What changes in game |
| --- | --- |
| **First-cut warmup** · `FirstCutWarmup` | Warms up code for cuts, scoring and effects in the menu. Turn it off and restart to skip warmup entirely. |
| **Adaptive object pools** · `AdaptivePools` | Prepares extra notes, bombs and walls for solo play. Dense maps may take longer to load. |
| **GC at rest** · `GcAtRest` | Selecting a song delays garbage collection. Scrolling or choosing another song extends the delay until you pause for about 0.6 seconds. |
| **GC growth allowance** · `GcGrowthMiB` | Sets how much the managed heap can grow before Unity can collect again. |

Start with **Auto**. The selector shows the current allowance, or **Auto (off)** when memory is tight.
The delay also ends after 20 seconds or when memory growth reaches the allowance. CutReady checks every 50 ms.
Unity decides when to collect once the delay ends, so a pause may still happen later.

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
