// Pyro's Tweaks, Passive Multiplier: multiplies what the small passives and notables of the passive tree (cluster jewel passives
// included) and of the Atlas passive tree give, each tree by its own setting, and, by their own settings, what ascendancy
// nodes and the selected mastery effects give. Keystones and the Atlas wormholes keep their own stats.
//
// A node's stats are multiplied where the server reads them, through PassiveTree.StatsHook and AtlasPassives.StatsHook,
// and a cluster jewel's "Added Small Passive Skills also grant" values through ClusterJewelStats.AlsoGrantHook: all three
// come with core-patch/passive-multiplier-hooks.patch, as does PassiveTree.MasteryStatsHook for mastery effects (StatCaps.Hook: passive-stat-caps.patch). Only the stats the game marks as
// scalable (Stats.dat IsScalable, the ones "increased effect" scales) and that are not on/off flags are multiplied, so
// "Cannot be Frozen" stays as it is. The client half (Client/) puts the same values in the tree's tooltips.
using GameServer.Core;
using GameServer.Modules.Breach;
using PassiveMultiplierShared;

public sealed record PassiveMultiplierSettings(bool Enabled = false, double PassiveTreeMultiplier = PassiveMultiplierRules.DefaultMultiplier,
    double AtlasTreeMultiplier = PassiveMultiplierRules.DefaultMultiplier,
    double AscendancyMultiplier = PassiveMultiplierRules.DefaultAscendancyMultiplier,
    double DownsideMultiplier = PassiveMultiplierRules.DefaultDownsideMultiplier,
    double MasteryMultiplier = PassiveMultiplierRules.DefaultMasteryMultiplier,
    double GenesisTreeMultiplier = PassiveMultiplierRules.DefaultMultiplier);

public sealed class PassiveMultiplierTweak : ITweak
{
    Func<PassiveTree.Node, IReadOnlyList<(uint Key, int Value)>, IReadOnlyList<(uint Key, int Value)>?>? _passive;
    Func<PassiveTree.MasteryEffect, IReadOnlyList<(uint Key, int Value)>, IReadOnlyList<(uint Key, int Value)>?>? _mastery;
    Func<AtlasPassives.Node, IReadOnlyList<(uint Key, int Value)>, IReadOnlyList<(uint Key, int Value)>?>? _atlas;
    Func<BreachGenesisTree.TreeNode, IReadOnlyList<(uint StatKey, int Value)>?>? _genesis;
    Func<uint, int, int>? _alsoGrant;
    Func<string, int, int>? _caps;
    IDisposable? _statsRevision;

    public void Load(IModContext mod, PyrosTweaksSettings all)
    {
        var settings = all.PassiveMultiplier;
        if (!settings.Enabled)
        {
            // Off: the masteries' tooltip table goes back to the game's (a multiplier of 1 removes it).
            WriteMasteryTooltips(mod, ScalableStats(), StatIds(), 1, 1);
            mod.Log("Passive Multiplier: off.");
            return;
        }
        decimal passive = PassiveMultiplierRules.Multiplier(settings.PassiveTreeMultiplier);
        decimal atlas = PassiveMultiplierRules.Multiplier(settings.AtlasTreeMultiplier);
        decimal ascendancy = PassiveMultiplierRules.Multiplier(settings.AscendancyMultiplier);
        decimal downside = PassiveMultiplierRules.Multiplier(settings.DownsideMultiplier);
        decimal mastery = PassiveMultiplierRules.Multiplier(settings.MasteryMultiplier);
        decimal genesisTree = PassiveMultiplierRules.Multiplier(settings.GenesisTreeMultiplier);
        var scalable = ScalableStats();
        var statIds = StatIds();
        var genesis = GenesisTreeIds();
        var restored = RestoredNerfsTweak.Nodes(all.RestoredNerfs);

        IReadOnlyList<(uint Key, int Value)>? Scaled(IReadOnlyList<(uint Key, int Value)> stats, decimal multiplier)
        {
            if (!stats.Any(s => scalable.Contains(s.Key))) return null;
            return [.. stats.Select(s => scalable.Contains(s.Key) ? (s.Key, PassiveMultiplierRules.Scale(s.Value, multiplier)) : s)];
        }

        // A character node: its drawbacks (PassiveMultiplierRules.IsDownside) take the downside multiplier.
        IReadOnlyList<(uint Key, int Value)>? ScaledNode(IReadOnlyList<(uint Key, int Value)> stats, decimal multiplier)
        {
            if (!stats.Any(s => scalable.Contains(s.Key))) return null;
            return [.. stats.Select(s => scalable.Contains(s.Key)
                ? (s.Key, PassiveMultiplierRules.Scale(statIds.GetValueOrDefault(s.Key, ""), s.Value, multiplier, downside)) : s)];
        }

        // Ascendancy nodes (normal and Phrecia ascendancies: AscendancyKey; Wildwood and Bloodline: DescendancyKey) take
        // their own multiplier; the tree's small passives and notables the passive tree's.
        if (passive != 1 || ascendancy != 1 || downside != 1)
            PassiveTree.StatsHook = _passive = (node, stats) =>
                genesis.Contains(node.Id) ? null
                // A node Restored Nerfs changes: its restored stats, multiplied.
                : RestoredNerfsTweak.Restored(restored, node, stats) is { } before ? ScaledNode(before, ascendancy) ?? before
                : node.IsAscendancy ? ScaledNode(stats, ascendancy)
                : PassiveMultiplierRules.IsCharacterNode(node.Id, node.IsKeystone, node.IsAscendancy,
                    node.IsMastery, node.IsJewelSocket, node.IsStart, node.IsProxy) ? ScaledNode(stats, passive) : null;
        // The Genesis Tree's nodes when a Wombgift grows, from their 3.27 values while Genesis Tree 3.27 restores those.
        if (genesisTree != 1)
            BreachGenesisTree.NodeStatsHook = _genesis = node =>
                [.. (Genesis327Tweak.Reverted(all.GenesisTree, node.Id) ?? node.Stats).Select(s =>
                    scalable.Contains(s.StatKey) ? (s.StatKey, PassiveMultiplierRules.ScaleGenesis(s.Value, genesisTree)) : s)];
        // A selected mastery effect: its own multiplier, its drawbacks (Two Hand Mastery's 10% reduced Attack Speed) the
        // downside multiplier, as a node's.
        if (mastery != 1 || downside != 1)
            PassiveTree.MasteryStatsHook = _mastery = (_, stats) => ScaledNode(stats, mastery);
        WriteMasteryTooltips(mod, scalable, statIds, mastery, downside);
        // The caps the game keeps in its code grow with the ascendancy multiplier, as the stats they cap do.
        if (ascendancy != 1)
            StatCaps.Hook = _caps = (name, cap) =>
                PassiveMultiplierRules.AscendancyCaps.Any(c => c.Name == name) ? PassiveMultiplierRules.Scale(cap, ascendancy) : cap;
        if (passive != 1)
            ClusterJewelStats.AlsoGrantHook = _alsoGrant = (stat, value) =>
                scalable.Contains(stat) ? PassiveMultiplierRules.Scale(value, passive) : value;
        if (atlas != 1)
            AtlasPassives.StatsHook = _atlas = (node, stats) =>
                PassiveMultiplierRules.IsAtlasNode(node.Id, node.IsKeystone, node.IsWormhole, node.IsJustIcon) ? Scaled(stats, atlas) : null;

        // A character's stat sources are cached until an event they read changes its revision; joining and leaving one
        // (with nothing to add) is what makes a changed multiplier reach every character's next stat build.
        _statsRevision = GameEvents.GrantedPassives.Add(mod.Manifest.Id, static (_, _, _) => { });

        mod.Log($"Passive Multiplier: passive tree x{passive}, ascendancies x{ascendancy}, masteries x{mastery}, downsides x{downside}, Atlas tree x{atlas}, Genesis Tree x{genesisTree} ({scalable.Count} scalable stats). " +
            "Re-enter an area for the character's stats; the tree's tooltips change when the game is restarted.");
    }

    /// <summary>The masteries' tooltips: the client reads their table before its mods load, so the table the client
    /// half serves from the start (Client/Mods/pyrostweaks/files/) is written here, from the stock copy the client
    /// half keeps, before the client starts (MasteryTable). Without that copy (the client half has not run yet) the
    /// client half writes it, for the start after.</summary>
    static void WriteMasteryTooltips(IModContext mod, HashSet<uint> scalableKeys, Dictionary<uint, string> statIds,
        decimal mastery, decimal downside)
    {
        try
        {
            string clientMod = MasteryTable.ClientModDir(Path.GetFullPath(Path.Combine(mod.Folder, "..", "..", "..")));
            if (!Directory.Exists(clientMod)) return;
            int rows = statIds.Count;
            var ids = new string[rows];
            var scalable = new bool[rows];
            for (int row = 0; row < rows; row++)
            {
                ids[row] = statIds.GetValueOrDefault((uint)row + 1, "");
                scalable[row] = scalableKeys.Contains((uint)row + 1);
            }
            int values = MasteryTable.WriteOverlays(clientMod, ids, scalable, mastery, downside);
            if (values >= 0) mod.Log($"Passive Multiplier: the masteries' tooltips show x{mastery}, downsides x{downside} from the next client start ({values} values).");
        }
        catch (Exception ex)
        {
            mod.Log($"Passive Multiplier: could not write the masteries' tooltip table ({ex.Message}); the effects themselves are still multiplied.");
        }
    }

    /// <summary>The stat keys (Stats.dat row + 1) the mod multiplies: IsScalable and not an on/off flag. The flag semantics
    /// is read from a stat known to be one, so a table that numbers the semantics otherwise still works.</summary>
    static HashSet<uint> ScalableStats()
    {
        var keys = new HashSet<uint>();
        if (!ClientTables.Has("Stats")) return keys;
        var rows = ClientTables.Table("Stats").ToList();
        int flag = PassiveMultiplierRules.FlagSemantics;
        foreach (var row in rows)
            if (row.Text("Id") == "cannot_be_blinded") { flag = row.IntOrNull("Semantics") ?? flag; break; }
        for (int i = 0; i < rows.Count; i++)
        {
            int semantics = rows[i].IntOrNull("Semantics") ?? 0;
            if (rows[i].BoolOrNull("IsScalable") == true && semantics != flag) keys.Add((uint)i + 1);
        }
        return keys;
    }

    /// <summary>Each stat's id by its key (Stats.dat row + 1).</summary>
    static Dictionary<uint, string> StatIds()
    {
        var ids = new Dictionary<uint, string>();
        if (!ClientTables.Has("Stats")) return ids;
        uint key = 1;
        foreach (var row in ClientTables.Table("Stats")) ids[key++] = row.Text("Id") ?? "";
        return ids;
    }

    /// <summary>The Genesis Tree's nodes (PassiveSkills rows with a BrequelSubTree): they share the passive table but are
    /// not the character's tree, and the client half leaves them alone too.</summary>
    static HashSet<string> GenesisTreeIds()
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (!ClientTables.Has("PassiveSkills")) return ids;
        foreach (var row in ClientTables.Table("PassiveSkills"))
            if (!row.IsNull("BrequelSubTree") && row.Text("Id") is { Length: > 0 } id) ids.Add(id);
        return ids;
    }

    public void Dispose()
    {
        if (_passive is not null && PassiveTree.StatsHook == _passive) PassiveTree.StatsHook = null;
        if (_mastery is not null && PassiveTree.MasteryStatsHook == _mastery) PassiveTree.MasteryStatsHook = null;
        if (_atlas is not null && AtlasPassives.StatsHook == _atlas) AtlasPassives.StatsHook = null;
        if (_genesis is not null && BreachGenesisTree.NodeStatsHook == _genesis) BreachGenesisTree.NodeStatsHook = null;
        if (_alsoGrant is not null && ClusterJewelStats.AlsoGrantHook == _alsoGrant) ClusterJewelStats.AlsoGrantHook = null;
        if (_caps is not null && StatCaps.Hook == _caps) StatCaps.Hook = null;
        _statsRevision?.Dispose();
        _statsRevision = null;
    }
}
