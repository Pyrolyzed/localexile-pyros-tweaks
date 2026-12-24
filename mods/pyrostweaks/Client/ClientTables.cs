using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using PyrosTweaksShared;

namespace PyrosTweaksClient;

/// <summary>
/// The replaced client tables (Cosmetic Tiers, Foulborn Affinity, Genesis Tree, Hide Phasing Visual, Jewel Radius, Restored Nerfs' Sentinel), built when the game starts from the
/// client's stock tables (<see cref="ClientTableBuilder"/>) into Client/Mods/.pyrostweaks/built/ (kept across reinstalls), so the mod ships no game
/// data. The ones whose feature is on are copied into files/, which LECE serves from the client's first read; the server
/// half keeps files/ in step with the settings before the client starts. A table that only now appears in files/ is also
/// served at once as a virtual file, which reaches the tables the client reads after its mods load (the tree's, the stash
/// tab settings', the Cosmetics panel's); one read earlier shows from the next start.
/// </summary>
public static class ClientTables
{
    public const string GenesisTable = "Data/PassiveSkills.datc64";

    /// <summary>Builds and serves the tables; returns Genesis Tree's PassiveSkills while it is on (for the caller to
    /// serve, as Passive Multiplier may change it further), else null.</summary>
    public static byte[]? Load(IClientContext context, PyrosTweaksSettingsFile settings)
    {
        var log = context.Logger;
        var files = context.Game.Files;
        string clientMod = context.ModDirectory, built = PyrosTweaks.BuiltDir(clientMod);

        foreach (var (feature, table) in PyrosTweaks.ClientTables)
        {
            // 20 MB for one skill's two values: only made while it is wanted.
            if (feature == PyrosTweaks.RestoredNerfs && !settings.On(feature, RestoredNerfsRules.SentinelKey)) continue;
            // Made for the sizes in the settings.
            if (feature == PyrosTweaks.JewelRadius && !settings.Enabled(feature)) continue;
            try
            {
                byte[]? bytes = Build(files, clientMod, feature, table, settings);
                if (bytes is null) { log.Warn($"Pyro's Tweaks: could not read the stock {table}; {feature} shows nothing in the client."); continue; }
                string path = Path.Combine(built, table.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path + ".tmp", bytes);
                File.Move(path + ".tmp", path, overwrite: true);
                log.Info($"Pyro's Tweaks: built {table} from the client's own.");
            }
            catch (Exception ex)
            {
                log.Error($"Pyro's Tweaks: could not build {table}; {feature} shows nothing in the client.", ex);
            }
        }

        bool Wanted(string feature) => feature switch
        {
            PyrosTweaks.GenesisTree => settings.On(feature, "revertNodes"),
            PyrosTweaks.RestoredNerfs => settings.On(feature, RestoredNerfsRules.SentinelKey),
            _ => settings.Enabled(feature),
        };
        byte[]? passiveSkills = null;
        try
        {
            foreach (string line in PyrosTweaks.SyncClientTables(built, clientMod, Wanted, settings.PassiveFingerprint())) log.Info($"Pyro's Tweaks: {line}.");
            foreach (var (feature, table) in PyrosTweaks.ClientTables)
            {
                // PassiveSkills goes to Passive Multiplier, which serves its own copy of it (the caller serves it otherwise).
                // Genesis Tree's own table, not what files/ holds: that may be Passive Multiplier's finished copy.
                if (table == GenesisTable)
                {
                    string genesis = Path.Combine(built, table.Replace('/', Path.DirectorySeparatorChar));
                    if (Wanted(feature) && File.Exists(genesis)) passiveSkills = File.ReadAllBytes(genesis);
                    continue;
                }
                string overlay = PyrosTweaks.OverlayPath(clientMod, table);
                if (!Wanted(feature) || !File.Exists(overlay)) continue;
                byte[] bytes = File.ReadAllBytes(overlay);
                // Already what the client reads: nothing to do. Otherwise serve it now too.
                if (files.ReadAllBytes(table) is { } current && current.AsSpan().SequenceEqual(bytes)) continue;
                files.RegisterVirtualFile(table, bytes);
                files.Invalidate(table);
                context.Game.DatTables.InvalidateCache(Path.GetFileNameWithoutExtension(table));
            }
        }
        catch (Exception ex)
        {
            log.Error("Pyro's Tweaks: could not serve the client tables.", ex);
        }
        return passiveSkills;
    }

    static byte[]? Build(IFileOverlayService files, string clientMod, string feature, string table, PyrosTweaksSettingsFile settings)
    {
        if (Base(files, clientMod, feature, table) is not { } stock) return null;
        return feature switch
        {
            PyrosTweaks.CosmeticTiers => ClientTableBuilder.CosmeticTiers(stock),
            PyrosTweaks.FoulbornAffinity => ClientTableBuilder.FoulbornAffinityTable(stock),
            PyrosTweaks.GenesisTree => files.ReadStockGameFile("Data/Stats.datc64") is { } stats
                ? ClientTableBuilder.GenesisTree(stock, stats, ClientTableBuilder.GenesisValues()) : null,
            PyrosTweaks.HidePhasingVisual => ClientTableBuilder.HidePhasingVisual(stock),
            PyrosTweaks.JewelRadius => JewelRadiusRules.WithSizes(stock, PyrosTweaks.JewelRadii(settings)),
            PyrosTweaks.RestoredNerfs => files.ReadStockGameFile("Data/Stats.datc64") is { } stats
                ? ClientTableBuilder.SkillLevelValues(stock, stats,
                    [RestoredNerfsRules.SentinelRadiusStat, RestoredNerfsRules.SentinelBurnStat],
                    [RestoredNerfsRules.NerfedSentinelRadius, RestoredNerfsRules.NerfedSentinelBurn],
                    [RestoredNerfsRules.SentinelRadius, RestoredNerfsRules.SentinelBurn]) : null,
            _ => null,
        };
    }

    /// <summary>The table a feature's copy starts from: the stock one, but Genesis Tree's PassiveSkills from what the
    /// client reads now, so another client mod's passive rows (Raider Ascendancy's, loaded before this one) stay in it.
    /// Not this mod's own copy from an earlier start: the Genesis edit adds to a table, so it is made from that table's
    /// base, the stock one, again.</summary>
    static byte[]? Base(IFileOverlayService files, string clientMod, string feature, string table)
    {
        byte[]? stock = files.ReadStockGameFile(table);
        if (feature != PyrosTweaks.GenesisTree || stock is null || files.ReadAllBytes(table) is not { } current) return stock;
        if (current.AsSpan().SequenceEqual(stock)) return stock;
        string overlay = PyrosTweaks.OverlayPath(clientMod, table), built = Path.Combine(PyrosTweaks.BuiltDir(clientMod), table.Replace('/', Path.DirectorySeparatorChar));
        foreach (string own in new[] { overlay, built })
            if (File.Exists(own) && File.ReadAllBytes(own).AsSpan().SequenceEqual(current)) return stock;
        return current;
    }
}
