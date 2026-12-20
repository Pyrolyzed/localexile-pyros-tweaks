using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using PassiveMultiplierShared;
using PyrosTweaksShared;

namespace PyrosTweaksClient;

/// <summary>
/// The tooltips half of Passive Multiplier: when the client starts, it reads the passive table the client would load
/// (another mod's copy, if one replaces it), multiplies the small passives' and notables' values by the mod's settings
/// (<see cref="PassiveTableScaler"/>) and serves that copy in its place, so the passive tree, cluster jewel passives and
/// the Atlas tree show what the server applies. The settings are the server half's own (Waypoint writes them to
/// data/mods/pyrostweaks.json), read once at start: after changing them, restart the game.
/// </summary>
public static class PassiveMultiplierClient
{
    const string Table = "Data/PassiveSkills.datc64", StatsTable = "Data/Stats.datc64";

    /// <param name="passiveSkills">The English passive table to start from when the mod serves its own (Genesis Tree's), else
    /// null for what the client reads.</param>
    /// <returns>Whether it serves its own English passive table (else the caller serves <paramref name="passiveSkills"/>).</returns>
    public static bool Load(IClientContext context, PyrosTweaksSettingsFile settings, byte[]? passiveSkills = null)
    {
        var log = context.Logger;
        try
        {
            var (passive, atlas, ascendancy, downside, mastery, genesisTree, source) = ReadSettings(settings);
            // Restored Nerfs' nodes are put back first, then multiplied, as the server does.
            bool trickster = settings.On(PyrosTweaks.RestoredNerfs, RestoredNerfsRules.TricksterKey);
            var restored = RestoredNerfsRules.Nodes(settings.On(PyrosTweaks.RestoredNerfs, RestoredNerfsRules.GolemsKey), trickster, server: false);
            if (trickster) PatchActionSpeedText(context, ascendancy);
            PatchCapTexts(context, ascendancy);
            UpdateMasteryTables(context, mastery, downside);
            string clientMod = context.ModDirectory;
            var finished = new Dictionary<string, byte[]>();
            if (restored.Count == 0 && passive == 1 && atlas == 1 && ascendancy == 1 && downside == 1 && genesisTree == 1)
            {
                KeepFinished(context, settings, finished);
                log.Info($"Passive Multiplier: every tree multiplier is 1 ({source}); the tree is unchanged.");
                return false;
            }

            var files = context.Game.Files;
            bool english = false;
            foreach (string language in PyrosTweaks.Languages)
            {
                string path = PyrosTweaks.InLanguage(Table, language);
                string statsPath = PyrosTweaks.InLanguage(StatsTable, language);
                if (language.Length > 0 && !files.Exists(path)) continue;
                byte[]? table = language.Length == 0 && passiveSkills is not null ? passiveSkills : files.ReadAllBytes(path);
                // This mod's finished copy from an earlier start (served from files/) is already multiplied: start from
                // the game's own table again.
                if (table is not null && table != passiveSkills && IsOurs(clientMod, language, path, table)) table = files.ReadStockGameFile(path);
                if (table is null || (files.ReadAllBytes(statsPath) ?? files.ReadAllBytes(StatsTable)) is not { } stats)
                {
                    log.Warn($"Passive Multiplier: could not read {path}; its tooltips are unchanged.");
                    continue;
                }
                if (restored.Count > 0) table = ClientTableBuilder.WithNodeStats(table, stats, restored, hardmode: false);
                var result = PassiveTableScaler.Scale(table, stats, passive, atlas, ascendancy, downside, genesisTree);
                // Served now, for a client that reads the table after its mods load, and kept for files/, which the client
                // reads from its first read on (LECE 1.8: before client mods load).
                files.RegisterVirtualFile(path, result.Table);
                files.Invalidate(path);
                finished[language] = result.Table;
                english |= language.Length == 0;
                if (language.Length == 0)
                    log.Info($"Passive Multiplier: passive tree x{passive}, Atlas tree x{atlas}, Genesis Tree x{genesisTree} ({source}): " +
                        $"{result.CharacterNodes} passive, {result.AtlasNodes} Atlas and {result.GenesisNodes} Genesis Tree nodes show their multiplied values ({result.Values} values); Restored Nerfs changed {restored.Count}.");
            }
            context.Game.DatTables.InvalidateCache("PassiveSkills");
            KeepFinished(context, settings, finished);
            return english;
        }
        catch (Exception ex)
        {
            log.Error("Passive Multiplier: the tree's tooltips are unchanged (the server half still multiplies the stats).", ex);
            return false;
        }
    }

    /// <summary>Keeps the finished passive tables (by language) with the settings they were made with, and puts them in
    /// files/ (<see cref="PyrosTweaks.SyncPassiveTables"/>), where the client reads them from the next start on. With none,
    /// files/ gets Genesis Tree's table while it is on. The server half does the same at each Gateway start.</summary>
    static void KeepFinished(IClientContext context, PyrosTweaksSettingsFile settings, Dictionary<string, byte[]> finished)
    {
        var log = context.Logger;
        try
        {
            string clientMod = context.ModDirectory;
            foreach (string language in PyrosTweaks.Languages)
            {
                string kept = PyrosTweaks.KeptPassivePath(clientMod, language);
                if (!finished.TryGetValue(language, out byte[]? bytes))
                {
                    if (File.Exists(kept)) File.Delete(kept);
                    continue;
                }
                if (File.Exists(kept) && File.ReadAllBytes(kept).AsSpan().SequenceEqual(bytes)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(kept)!);
                File.WriteAllBytes(kept + ".tmp", bytes);
                File.Move(kept + ".tmp", kept, overwrite: true);
            }
            string fingerprint = settings.PassiveFingerprint();
            File.WriteAllText(PyrosTweaks.PassiveFingerprintFile(clientMod), fingerprint);
            bool genesis = settings.On(PyrosTweaks.GenesisTree, "revertNodes");
            foreach (string line in PyrosTweaks.SyncPassiveTables(PyrosTweaks.BuiltDir(clientMod), clientMod, genesis, fingerprint))
                log.Info($"Passive Multiplier: {line}.");
        }
        catch (Exception ex)
        {
            log.Error("Passive Multiplier: could not keep the multiplied passive tables; the tree's tooltips may show the game's values from the next start.", ex);
        }
    }

    /// <summary>Whether <paramref name="table"/> is this mod's own passive table (finished or Genesis Tree's), served
    /// from files/.</summary>
    static bool IsOurs(string clientMod, string language, string path, byte[] table)
    {
        foreach (string own in new[] { PyrosTweaks.OverlayPath(clientMod, path), PyrosTweaks.KeptPassivePath(clientMod, language) })
            if (File.Exists(own) && File.ReadAllBytes(own).AsSpan().SequenceEqual(table)) return true;
        return false;
    }

    /// <summary>The masteries' tooltips. The client has read PassiveSkillMasteryEffects before client mods load, so the
    /// scaled table goes where LECE serves it from the start (<see cref="MasteryTable.OverlayPath"/>), made from the stock
    /// table, which is kept beside it for the server half (<see cref="MasteryTable"/>). A table that changes here shows at
    /// the next start; the server half writes it before the client starts, so a changed setting normally shows at once.</summary>
    static void UpdateMasteryTables(IClientContext context, decimal mastery, decimal downside)
    {
        var log = context.Logger;
        try
        {
            var files = context.Game.Files;
            if (files.ReadAllBytes(StatsTable) is not { } stats) { log.Warn("Passive Multiplier: could not read Data/Stats.datc64; the masteries' tooltips are unchanged."); return; }
            var (statIds, scalable) = PassiveTableScaler.ReadStats(stats);
            string dir = context.ModDirectory;
            bool changed = false;
            int english = 0;
            foreach (string language in MasteryTable.Languages)
            {
                string path = MasteryTable.VirtualPath(language);
                string stockPath = MasteryTable.StockPath(dir, language), overlayPath = MasteryTable.OverlayPath(dir, language);
                // The stock table: from the game's archive, else from the copy kept earlier, else (with no copy of ours
                // served in its place) what the client reads.
                byte[]? stock = files.ReadStockGameFile(path);
                if (stock is null && File.Exists(stockPath)) stock = File.ReadAllBytes(stockPath);
                if (stock is null && !File.Exists(overlayPath)) stock = files.ReadAllBytes(path);
                if (stock is null || !MasteryTable.IsTable(stock))
                {
                    if (language.Length == 0) log.Warn($"Passive Multiplier: could not read the stock {path}; the masteries' tooltips are unchanged.");
                    continue;
                }
                if (!File.Exists(stockPath) || !File.ReadAllBytes(stockPath).AsSpan().SequenceEqual(stock))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(stockPath)!);
                    File.WriteAllBytes(stockPath, stock);
                }
                byte[]? before = File.Exists(overlayPath) ? File.ReadAllBytes(overlayPath) : null;
                int values = MasteryTable.WriteOverlay(dir, language, stock, statIds, scalable, mastery, downside);
                byte[]? after = File.Exists(overlayPath) ? File.ReadAllBytes(overlayPath) : null;
                if (!(before is null ? after is null : after is not null && before.AsSpan().SequenceEqual(after))) changed = true;
                if (language.Length == 0) english = values;
            }
            if (changed)
                log.Warn($"Passive Multiplier: masteries x{mastery}, downsides x{downside}: the masteries' tooltips change at the next game start " +
                    $"({english} values; the game had already read the table).");
            else if (mastery != 1 || downside != 1)
                log.Info($"Passive Multiplier: masteries x{mastery}, downsides x{downside}: {english} mastery effect values multiplied.");
        }
        catch (Exception ex)
        {
            log.Error("Passive Multiplier: the masteries' tooltips are unchanged (the server half still multiplies the effects).", ex);
        }
    }

    /// <summary>The caps written into the English stat descriptions ("up to a maximum of 200%"), scaled as the server
    /// scales them (StatCaps), so Corpse Pact's tooltip names its real cap.</summary>
    static void PatchCapTexts(IClientContext context, decimal ascendancy)
    {
        if (ascendancy == 1) return;
        foreach (var (name, cap) in PassiveMultiplierRules.AscendancyCaps)
        {
            string before = $"up to a maximum of {cap}%", after = $"up to a maximum of {PassiveMultiplierRules.Scale(cap, ascendancy)}%";
            string Patch(string text)
            {
                // Only the description block of the capped stat: the same words close other stats' lines.
                int at = text.IndexOf(" " + name + "\r\n", StringComparison.Ordinal);
                if (at < 0) at = text.IndexOf(" " + name + "\n", StringComparison.Ordinal);
                if (at < 0) return text;
                int end = text.IndexOf("description", at, StringComparison.Ordinal);
                if (end < 0) end = text.Length;
                return text[..at] + text[at..end].Replace(before, after, StringComparison.Ordinal) + text[end..];
            }
            foreach (string file in StatDescriptionFiles) context.TrackDisposable(context.Game.Files.RegisterTextPatch(file, Patch));
        }
    }

    /// <summary>Restored Nerfs' One Step Ahead: the text of "Your Action Speed is at least 90% of base value" (a number in the
    /// text, not a value) names the server's floor. Only One Step Ahead has that stat.</summary>
    static void PatchActionSpeedText(IClientContext context, decimal ascendancy)
    {
        int floor = 100 + PassiveMultiplierRules.Scale(RestoredNerfsRules.ActionSpeedFloor, ascendancy);
        string Patch(string text)
        {
            const string stat = " " + RestoredNerfsRules.ActionSpeedStat;
            int at = text.IndexOf(stat + "\r\n", StringComparison.Ordinal);
            if (at < 0) at = text.IndexOf(stat + "\n", StringComparison.Ordinal);
            if (at < 0) return text;
            at += stat.Length;   // past the stat's own name, which also ends in 90%
            int end = text.IndexOf("description", at, StringComparison.Ordinal);
            if (end < 0) end = text.Length;
            return text[..at] + text[at..end].Replace("90%", $"{floor}%", StringComparison.Ordinal) + text[end..];
        }
        foreach (string file in StatDescriptionFiles) context.TrackDisposable(context.Game.Files.RegisterTextPatch(file, Patch));
    }

    static readonly string[] StatDescriptionFiles =
        ["Metadata/StatDescriptions/stat_descriptions.txt", "Metadata/StatDescriptions/passive_skill_stat_descriptions.txt"];

    /// <summary>The multipliers: the passiveMultiplier group of the user's values (data/mods/pyrostweaks.json of the
    /// LocalExile folder) over the installed server half's defaults (<see cref="PyrosTweaksSettingsFile"/>). All 1 while
    /// the feature is off.</summary>
    static (decimal Passive, decimal Atlas, decimal Ascendancy, decimal Downside, decimal Mastery, decimal Genesis, string Source) ReadSettings(PyrosTweaksSettingsFile file)
    {
        const string g = PyrosTweaks.PassiveMultiplier;
        string source = file.HasUserValues ? "your settings" : "defaults";
        if (!file.Enabled(g)) return (1, 1, 1, 1, 1, 1, "off");
        decimal Get(string key, double fallback) => PassiveMultiplierRules.Multiplier(file.Number(g, key) ?? fallback);
        return (Get(PassiveMultiplierRules.PassiveTreeKey, PassiveMultiplierRules.DefaultMultiplier),
            Get(PassiveMultiplierRules.AtlasTreeKey, PassiveMultiplierRules.DefaultMultiplier),
            Get(PassiveMultiplierRules.AscendancyKey, PassiveMultiplierRules.DefaultAscendancyMultiplier),
            Get(PassiveMultiplierRules.DownsideKey, PassiveMultiplierRules.DefaultDownsideMultiplier),
            Get(PassiveMultiplierRules.MasteryKey, PassiveMultiplierRules.DefaultMasteryMultiplier),
            Get(PassiveMultiplierRules.GenesisTreeKey, PassiveMultiplierRules.DefaultMultiplier), source);
    }
}
