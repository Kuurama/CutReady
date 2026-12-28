// Run from the repository root after building both Release packages.

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;

const string indexPath = "encore/index.json";
const string plugin = "Plugins/CutReady.dll";
var version = XDocument.Load("CutReady.csproj").Descendants("Version").Single().Value;
var index = JsonNode.Parse(File.ReadAllText(indexPath))!;
var package = index["packages"]![0]!;
var versions = package["versions"]!.AsArray();
var destination = Directory.CreateDirectory($"bin/encore/v{version}");

Stage("1.44.1", "bin/Release/bs1.44.1/netstandard2.1");
Stage("1.47.0", "bin/Release/netstandard2.1");
File.WriteAllText(indexPath, index.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");

void Stage(string game, string output)
{
    // BSMT adds a commit suffix in a Git checkout. Release asset names stay stable.
    var stem = $"CutReady-{version}-bs{game}";
    var name = $"{stem}.zip";
    var source = Directory.EnumerateFiles(Path.Combine(output, "zip"), $"{stem}*.zip").Single();
    using var archive = ZipFile.OpenRead(source);
    if (archive.Entries.Count != 1 || archive.GetEntry(plugin) is not { } entry)
        throw new InvalidDataException($"Expected only {plugin} in {name}.");

    using var dll = entry.Open();
    using var zip = File.OpenRead(source);
    var url = $"{package["sourceUrl"]}/releases/download/v{version}/{name}";
    var release = new JsonObject
    {
        ["version"] = version,
        ["gameVersions"] = new JsonArray(game),
        ["platforms"] = new JsonArray("universalpc"),
        ["downloadUrl"] = url,
        ["fileSizeBytes"] = zip.Length,
        ["hash"] = Hash(zip),
        ["dependencies"] = new JsonArray("beatmods:1", "beatmods:96", "beatmods:130"),
        ["files"] = new JsonArray(new JsonObject { ["path"] = plugin, ["hash"] = Hash(dll) })
    };

    // Preserve older hashes so Encore can recognize previously installed releases.
    var previous = versions.SingleOrDefault(v => v!["downloadUrl"]!.GetValue<string>() == url);
    if (previous != null) versions.Remove(previous);
    versions.Insert(0, release);
    var target = Path.Combine(destination.FullName, name);
    File.Copy(source, target, overwrite: true);
    Console.WriteLine(target);
}

static JsonObject Hash(Stream stream) => new()
{
    ["algorithm"] = "sha256",
    ["value"] = Convert.ToHexStringLower(SHA256.HashData(stream))
};
