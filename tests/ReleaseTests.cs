using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace CutReady.Tests;

internal static class ReleaseTests
{
    internal static void Run(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        if (archive.Entries.Count != 1 || archive.GetEntry("Plugins/CutReady.dll") is not { } entry)
            throw new InvalidDataException("A release should contain only Plugins/CutReady.dll.");

        using var stream = entry.Open();
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        var plugin = Assembly.Load(buffer.ToArray());

        // BSIPA can reject the manifest before Mono attempts to resolve any assembly references.
        using var resource = plugin.GetManifestResourceStream("CutReady.manifest.json")
                             ?? throw new InvalidDataException("Missing BSIPA manifest.");
        using var manifest = JsonDocument.Parse(resource);
        var root = manifest.RootElement;
        var required = root.GetProperty("dependsOn");
        var dependencies = new HashSet<string>(required.EnumerateObject().Select(item => item.Name));

        if (!dependencies.SetEquals(["BSIPA", "SiraUtil", "BeatSaberMarkupLanguage"]))
            throw new InvalidDataException($"Unexpected dependencies: {string.Join(", ", dependencies)}.");

        var game = root.GetProperty("gameVersion").GetString();
        var version = root.GetProperty("version").GetString();
        if (Path.GetFileName(path) != $"CutReady-{version}-bs{game}.zip")
            throw new InvalidDataException($"Archive name does not match the manifest for {game}.");

        var references = plugin.GetReferencedAssemblies();
        var sira = references.Single(r => r.Name == "SiraUtil").Version!;
        var range = required.GetProperty("SiraUtil").GetString();
        var compatible = game switch
        {
            "1.44.1" => range == ">=3.3.1 <3.4.0" && sira >= new Version(3, 3, 1) && sira < new Version(3, 4),
            "1.47.0" => range == "^3.5.2" && sira >= new Version(3, 5, 2) && sira.Major == 3,
            _ => false
        };
        if (!compatible)
            throw new InvalidDataException($"Unexpected SiraUtil reference {sira} or range {range} for {game}.");

        foreach (var reference in references)
        {
            var name = reference.Name ?? string.Empty;
            if (name is "BeatLeader" or "BeatSaberPlus_SongOverlay" or "Counters+" or "IForgor" or "ScoreSaber"
                || name.StartsWith("BepInEx", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Unexpected runtime reference to {reference.Name}.");
        }

        Console.WriteLine($"PASS: Beat Saber {game}, SiraUtil {sira}, release contents and optional references.");
    }
}
