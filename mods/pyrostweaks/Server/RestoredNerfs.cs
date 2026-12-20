using PyrosTweaksShared;

// Pyro's Tweaks, Restored Nerfs: things the game weakened or removed, each back by its own switch. The values and where they
// come from are in RestoredNerfsRules.cs, which the client half also uses for the tooltips.
// - Passive nodes through PassiveTree.StatsHook (core-patch/passive-multiplier-hooks.patch). Passive Multiplier sets that
//   hook too, after this, and multiplies the restored values (Nodes).
// - The Sentinel of Radiance through GameEvents.GemLevelStats.
// - Berek's Respite through MutatedUniqueCatalog.AllowRetiredHook (core-patch/foulborn-retired-hook.patch).
public sealed record RestoredNerfsSettings(bool Enabled = false, bool SentinelOfRadiance = false, bool GolemBuffEffect = false,
    bool Trickster = false, bool BereksRespite = false);

public sealed class RestoredNerfsTweak : ITweak
{
    Func<PassiveTree.Node, IReadOnlyList<(uint Key, int Value)>, IReadOnlyList<(uint Key, int Value)>?>? _passive;
    Func<string, bool>? _retired;
    IDisposable? _statsRevision;

    /// <summary>The restored nodes' stats by PassiveSkills Id (empty while the feature is off).</summary>
    public static Dictionary<string, IReadOnlyList<(uint Key, int Value)>> Nodes(RestoredNerfsSettings? s)
    {
        var nodes = new Dictionary<string, IReadOnlyList<(uint Key, int Value)>>(StringComparer.Ordinal);
        if (s is not { Enabled: true }) return nodes;
        foreach (var (id, stats) in RestoredNerfsRules.Nodes(s.GolemBuffEffect, s.Trickster, server: true))
            nodes[id] = [.. stats.Select(x => (Stat.Of(x.Stat), x.Value))];
        return nodes;
    }

    /// <summary>What <paramref name="nodes"/> (<see cref="Nodes"/>) makes of a node with these stats of its own, or null to leave it: a
    /// Ruthless character's version of the node is another one.</summary>
    public static IReadOnlyList<(uint Key, int Value)>? Restored(Dictionary<string, IReadOnlyList<(uint Key, int Value)>> nodes,
        PassiveTree.Node node, IReadOnlyList<(uint Key, int Value)> stats) =>
        nodes.TryGetValue(node.Id, out var restored) && RestoredNerfsRules.Today.TryGetValue(node.Id, out var today)
            && stats.Contains((Stat.Of(today.Stat), today.Value)) ? restored : null;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.RestoredNerfs;
        var nodes = Nodes(s);
        if (nodes.Count > 0)
        {
            PassiveTree.StatsHook = _passive = (node, stats) => Restored(nodes, node, stats);
            // Joining a stat event makes every character's next stat build read the nodes again (as Passive Multiplier does).
            _statsRevision = GameEvents.GrantedPassives.Add(mod.Manifest.Id, static (_, _, _) => { });
        }
        if (s.SentinelOfRadiance)
        {
            uint radius = Stat.Of(RestoredNerfsRules.SentinelRadiusStat), burn = Stat.Of(RestoredNerfsRules.SentinelBurnStat);
            GameEvents.GemLevelStats.Add(mod.Manifest.Id, (effect, _, stats) =>
            {
                if (effect != RestoredNerfsRules.SentinelEffect) return;
                stats[radius] = RestoredNerfsRules.SentinelRadius;
                stats[burn] = RestoredNerfsRules.SentinelBurn;
            });
        }
        if (s.BereksRespite)
            MutatedUniqueCatalog.AllowRetiredHook = _retired = static id => id == RestoredNerfsRules.BereksIgniteMod;

        static string On(bool on) => on ? "restored" : "unchanged";
        mod.Log($"Restored Nerfs: Sentinel of Radiance {On(s.SentinelOfRadiance)}, Elementalist golem buff effect {On(s.GolemBuffEffect)}, " +
            $"Trickster {On(s.Trickster)}, double-Foulborn Berek's Respite {On(s.BereksRespite)}. " +
            "Re-enter an area for passives and summon the Sentinel again; the tooltips change when the game is restarted.");
    }

    public void Dispose()
    {
        if (_passive is not null && PassiveTree.StatsHook == _passive) PassiveTree.StatsHook = null;
        if (_retired is not null && MutatedUniqueCatalog.AllowRetiredHook == _retired) MutatedUniqueCatalog.AllowRetiredHook = null;
        _statsRevision?.Dispose();
        _statsRevision = null;
    }
}
