using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

// Metadata check. Never calls a target method or requests its entry point.
internal static class CheckWarmup
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic |
                                          BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    public static void Main(string[] args)
    {
        if (args.Length != 2) throw new ArgumentException("Expected a game directory and the matching CutReady DLL.");
        string game = args[0];
        var roots = new[] { "Beat Saber_Data/Managed", "Libs", "Plugins" };
        AppDomain.CurrentDomain.AssemblyResolve += (sender, e) =>
        {
            string file = new AssemblyName(e.Name).Name + ".dll";
            var found = roots.Select(dir => Path.Combine(game, dir, file)).FirstOrDefault(File.Exists);
            return found == null ? null : Assembly.LoadFrom(found);
        };

        var targets = Assembly.LoadFrom(args[1]).GetType("CutReady.Features.FirstCut.FirstCutTargets", true);
        var canCompile = targets.GetMethod("CanCompile", Declared);
        var gameGroups = (ValueTuple<Type, string[]>[])targets.GetField("_game", Declared).GetValue(null);
        var names = new HashSet<string>();
        var missing = new HashSet<string>();
        foreach (var group in gameGroups)
        foreach (var name in group.Item2)
        {
            string key = group.Item1.Name + "." + name;
            if (!names.Add(key)) throw new Exception("Duplicate: " + key);
            if (!group.Item1.GetMethods(Declared).Any(m =>
                m.Name == name && (bool)canCompile.Invoke(null, new object[] { m, null }))) missing.Add(key);
        }

        string[] sound = { "NoteCutSoundEffectManager.SpawnNoteCutSoundEffect", "NoteCutSoundEffect.UpdateTailPriority" };
        bool older = File.ReadAllText(Path.Combine(game, "BeatSaberVersion.txt")).StartsWith("1.44.1");
        if (!missing.SetEquals(older ? sound : new string[0]))
            throw new Exception("Unexpected unavailable targets: " + string.Join(", ", missing));
        foreach (var required in sound.Concat(new[] { "NoteJump.ManualUpdate", "BeatmapObjectSpawnController.HandleNoteDataCallback",
            "GameEnergyCounter.ProcessEnergyChange", "ScoreController.DespawnScoringElement" }))
            if (!names.Contains(required)) throw new Exception("Missing declaration: " + required);

        var plugins = (ValueTuple<string, ValueTuple<string, string[]>[]>[])targets.GetField("_plugins", Declared).GetValue(null);
        int optional = 0;
        foreach (var plugin in plugins)
        {
            string path = Path.Combine(game, "Plugins", plugin.Item1 + ".dll");
            if (!File.Exists(path)) continue;
            var assembly = Assembly.LoadFrom(path);
            foreach (var group in plugin.Item2)
            foreach (var name in group.Item2)
            {
                if (name != "HandleScoreEventDequeued" && name != "UpdateLabels" && name != "HandleLevelFailed" &&
                    plugin.Item1 != "PracticePlugin" &&
                    plugin.Item1 != "BeatSaberPlus_NoteTweaker" && plugin.Item1 != "MappingExtensions") continue;
                Type owner = assembly.GetType(group.Item1, true);
                if (!owner.GetMethods(Declared).Any(m => m.Name == name &&
                    (bool)canCompile.Invoke(null, new object[] { m, null })))
                    throw new Exception("Unresolved optional target: " + group.Item1 + "." + name);
                optional++;
            }
        }
        int timeline = CheckTimeline(game, targets, canCompile, older);
        Console.WriteLine("PASS: " + (names.Count-missing.Count) + " game targets, " + missing.Count +
            " expected omissions, " + optional + " additional optional targets, " + timeline + " Timeline methods.");
    }

    private static int CheckTimeline(string game, Type targets, MethodInfo canCompile, bool older)
    {
        var references = targets.Assembly.GetReferencedAssemblies();
        if (references.Any(a => a.Name == "Unity.Timeline" || a.Name == "PracticePlugin"))
            throw new Exception("Warmup must not introduce hard Timeline or PracticePlugin references.");

        var resolve = targets.GetMethod("ResolveTimeline", Declared);
        Func<IEnumerable<ValueTuple<MethodInfo[], string[]>>> discover = () =>
            (IEnumerable<ValueTuple<MethodInfo[], string[]>>)resolve.Invoke(null, new object[] { null });
        if (!AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Unity.Timeline") && discover().Any())
            throw new Exception("Warmup unexpectedly loaded Timeline.");
        var timeline = Assembly.LoadFrom(Path.Combine(game, "Beat Saber_Data/Managed/Unity.Timeline.dll"));
        var groups = (ValueTuple<string, string[]>[])targets.GetField("_timeline", Declared).GetValue(null);
        var missing = new HashSet<string>(groups.SelectMany(g => g.Item2.Select(n => g.Item1 + "." + n)));
        missing.Add("UnityEngine.Timeline.TrackAsset.CreateMixerPlayableGraph");
        missing.Add("UnityEngine.Timeline.TimelinePlayable.Compile");
        int count = 0;
        foreach (var group in discover())
        foreach (var method in group.Item1)
        {
            if (!group.Item2.Contains(method.Name)) continue;
            if (!(bool)canCompile.Invoke(null, new object[] { method, null })) continue;
            if (method.IsGenericMethod || method.GetMethodBody() == null || method.Module.Assembly != timeline)
                throw new Exception("Unexpected Timeline method: " + method);
            missing.Remove(method.DeclaringType.FullName + "." + method.Name);
            count++;
        }
        string[] absent = { "UnityEngine.Timeline.TimelinePlayable.InvokeOutputCallbacks" };
        if (count == 0 || !missing.SetEquals(older ? absent : new string[0]))
            throw new Exception("Unexpected Timeline omissions: " + string.Join(", ", missing));
        return count;
    }
}
