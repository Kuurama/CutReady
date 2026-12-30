# Builds and compatibility

CutReady 1.1.0 has separate builds for Beat Saber 1.47.0 and 1.44.1 because the SiraUtil Affinity
patch attributes use different constructors. Use the [matching build](../README.md#install).

The [v1.1.0 release](https://github.com/Kuurama/CutReady/releases/tag/v1.1.0) includes one ZIP per
game version. Each ZIP contains only `Plugins/CutReady.dll`. The [Encore index](../encore/index.json)
lists the SHA-256 hashes of each archive and its DLL.

## Desktop settings checks in v1.0.0

Both builds passed the settings checks on desktop Proton with VR off. The test changed and restored
all four settings, closed the screen and opened it again. Help appeared over each label, its icon and
the gap between them. It stayed hidden over the controls and surrounding space.

## Steam Frame

[Standalone replay tests](steam-frame.md) covered the PC build of Beat Saber 1.47.0 on ARM64 through Encore.
The headset was stationary. The tests did not measure controller latency or cover 1.44.1 on the headset.
[Desktop benchmarks](benchmarks.md) cover song selection and replay playback with VR off.

## Build and test

Use the .NET 10 SDK or newer. Create a local `CutReady.csproj.user` beside `CutReady.csproj`
and point it at your modded game folder. For side-by-side installations, use `$(GameVersion)`.

```xml
<Project>
    <PropertyGroup>
        <BeatSaberDir>/path/to/Beat Saber $(GameVersion)</BeatSaberDir>
    </PropertyGroup>
</Project>
```

```sh
dotnet build CutReady.csproj -c Release
dotnet build CutReady.csproj -c Release -p:GameVersion=1.44.1
dotnet run --project tests -c Release
```

Each build needs only its own installation. The ZIPs go to `bin/Release/netstandard2.1/zip/`
and `bin/Release/bs1.44.1/netstandard2.1/zip/` respectively. Neither build installs the mod.
The build uses `BepInEx.AssemblyPublicizer.MSBuild` on local copies of game assemblies.
Players only need BSIPA, BSML and SiraUtil.

The [standalone tests](../tests) check pool sizing, collection timing and memory allowances.
Pass ZIP paths after `--` to check package contents, manifests, SiraUtil versions and assembly references.
See [Preparing the listing](../encore/README.md#preparing-the-listing) for the complete packaging commands.

## Checking the game log

Search the BSIPA log for these entries when testing a change.

- [`CutReady/MenuWarmup`](../src/Features/FirstCut) reports the number of targets, failures and longest batch.
  The scheduler checks its 1 ms budget between targets and handles at most three per tick.
  A single compilation can take longer.
- [`CutReady/PoolPreparation`](../src/Features/ObjectPools) reports extra notes, bombs and walls and the time
  spent preparing them. The solo pass has a soft 25 ms budget and adds at most 80 objects across all pools.
  The game can still grow them during play.

## Checking warmup targets in a development build

The optional [metadata check](../tools/CheckWarmup.cs) verifies the methods available to the current
source build without running them. Use a matching game installation and a DLL built from the same
checkout. The game directory must contain `BeatSaberVersion.txt` and the game's managed assemblies,
including `Unity.Timeline.dll`. After the 1.47.0 build above, set `game` to that directory and run with Mono.

```sh
mcs -out:obj/CheckWarmup.exe tools/CheckWarmup.cs
mono obj/CheckWarmup.exe "$game" bin/Release/netstandard2.1/CutReady.dll
```

For 1.44.1, point `game` at that installation and use
`bin/Release/bs1.44.1/netstandard2.1/CutReady.dll`. The available optional targets depend on the
game version and installed mods.
