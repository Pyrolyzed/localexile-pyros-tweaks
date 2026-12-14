using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using PyrosTweaksShared;

namespace PyrosTweaksClient;

/// <summary>
/// The replaced client tables (Cosmetic Tiers, Foulborn Affinity, Genesis Tree), built when the game starts from the
/// client's stock tables (<see cref="ClientTableBuilder"/>) into Client/Mods/pyrostweaks/built/, so the mod ships no game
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
            try
            {
                byte[]? bytes = Build(files, feature, table);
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

        bool Wanted(string feature) => settings.Enabled(feature)
            && (feature != PyrosTweaks.GenesisTree || settings.Value(PyrosTweaks.GenesisTree, "revertNodes") is not { } v || v.GetValue<bool>());
        byte[]? passiveSkills = null;
        try
        {
            foreach (string line in PyrosTweaks.SyncClientTables(built, clientMod, Wanted)) log.Info($"Pyro's Tweaks: {line}.");
            foreach (var (feature, table) in PyrosTweaks.ClientTables)
            {
                string overlay = PyrosTweaks.OverlayPath(clientMod, table);
                if (!Wanted(feature) || !File.Exists(overlay)) continue;
                byte[] bytes = File.ReadAllBytes(overlay);
                // PassiveSkills goes to Passive Multiplier, which serves its own copy of it (the caller serves it otherwise).
                if (table == GenesisTable) { passiveSkills = bytes; continue; }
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

    static byte[]? Build(IFileOverlayService files, string feature, string table)
    {
        if (files.ReadStockGameFile(table) is not { } stock) return null;
        return feature switch
        {
            PyrosTweaks.CosmeticTiers => ClientTableBuilder.CosmeticTiers(stock),
            PyrosTweaks.FoulbornAffinity => ClientTableBuilder.FoulbornAffinityTable(stock),
            PyrosTweaks.GenesisTree => files.ReadStockGameFile("Data/Stats.datc64") is { } stats
                ? ClientTableBuilder.GenesisTree(stock, stats, ClientTableBuilder.GenesisValues()) : null,
            _ => null,
        };
    }
}
