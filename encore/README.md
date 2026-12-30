# CutReady for Encore

[Add CutReady to Encore](https://kuurama.github.io/CutReady/encore/) and review the source.
If the button doesn’t open Encore, paste this URL into **Settings → Mods**.

```text
https://raw.githubusercontent.com/Kuurama/CutReady/main/encore/index.json
```

Choose **Add repository**, then select **CutReady** under **Mods**. The [listing](index.json)
selects the matching PC build for Beat Saber 1.44.1 or 1.47.0. BSIPA, BSML and SiraUtil come from
BeatMods.

## Preparing the listing

Run from the repository root with the .NET 10 SDK or newer. Configure both install paths as
described in the [build instructions](../docs/compatibility.md#build-and-test).

The example below uses the v1.0.0 release. To stage a new release, first update `Version` in
`CutReady.csproj` and use the same version in the test path. Reusing an existing release URL
replaces that entry's checksums in the local index.

```sh
dotnet build CutReady.csproj -c Release
dotnet build CutReady.csproj -c Release -p:GameVersion=1.44.1
dotnet run --file encore/prepare.cs
dotnet run --project tests -c Release -- bin/encore/v1.0.0/*.zip
```

The local preparation step copies the two ZIPs into `bin/encore/v<version>/` and updates
`encore/index.json` with their sizes and SHA-256 hashes, including the DLL hash inside each archive.
Entries with different release URLs stay intact. The script makes no network requests and uploads nothing.

## Hosting

The listing and button target `Kuurama/CutReady` on GitHub. For another host, update the URLs
in the listing, README and [button page](../docs/encore/index.html) before preparing packages.

1. Publish the exact staged ZIPs as assets of release `v1.0.0`. Repacking can change the archive hash.
2. Publish `encore/index.json` on the `main` branch after the assets are available.
3. Enable [GitHub Pages](https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site)
   from `main` and `/docs`. The README badge opens the HTTPS page, which hands the source URL
   to Encore and provides a manual fallback.

For later releases, bump `Version` in `CutReady.csproj`, use the corresponding tag and test paths,
and keep the previous assets available so Encore can recognize existing installations.
See the [Encore repository format](https://encore.scoresaber.com/docs/modding/mod-repositories/).
