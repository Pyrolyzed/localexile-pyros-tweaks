using GameServer.Modules.Breach;

// Pyro's Tweaks, Genesis Tree 3.27: the Genesis Tree's nodes as strong as in 3.27 (Keepers of the Flame), and more points per sub-tree.
//
// 3.28 and 3.29 changed 52 nodes (modifier chances 1000% -> 300%, additional items 50% -> 25%, Modifier Tier Rating
// 50 -> 20, +1 Item Level -> 25% chance, ...): Genesis327Values.cs has their 3.27 stats, which replace the node's own
// when a Wombgift grows (BreachGenesisTree.NodeStatsHook). The sub-tree points (BreachGenesisTree.PointsHook) are this
// mod's settings, the points each quest and gift earns scaled to them. Both hooks come with core-patch/genesis-tree-hooks.patch.
// The client table the client half builds (Client/ClientTableBuilder.cs) makes the tree's tooltips show the 3.27 values.
public sealed record Genesis327Settings(bool Enabled, bool RevertNodes, int EquipmentPoints, int CurrencyPoints, int UniquePoints, int MiscPoints);

public sealed class Genesis327Tweak : ITweak
{
    Func<BreachGenesisTree.TreeNode, IReadOnlyList<(uint StatKey, int Value)>?>? _stats;
    Func<int, int, int, (int Earned, int Cap)>? _points;

    /// <summary>The 3.27 stats of a node, or null where the feature leaves it alone.</summary>
    public static IReadOnlyList<(uint StatKey, int Value)>? Reverted(Genesis327Settings s, string node) =>
        s.Enabled && s.RevertNodes && Genesis327Values.Nodes.TryGetValue(node, out var stats) ? stats : null;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.GenesisTree;
        int[] wanted = [s.EquipmentPoints, s.CurrencyPoints, s.UniquePoints, s.MiscPoints];

        if (s.RevertNodes)
            BreachGenesisTree.NodeStatsHook = _stats = node => Reverted(s, node.Id);

        // The points each source earns, scaled so that every source together earns the setting: the extra (or missing)
        // points come in step with the sub-tree's own progress.
        BreachGenesisTree.PointsHook = _points = (sub, earned, cap) =>
        {
            if (sub < 0 || sub >= wanted.Length) return (earned, cap);
            int want = Math.Max(0, wanted[sub]);
            return cap <= 0 ? (earned, want) : (earned + (int)((long)(want - cap) * earned / cap), want);
        };

        string[] names = ["Equipment", "Currency", "Unique", "Misc"];
        var caps = BreachGenesisTree.SubTreeCaps;
        mod.Log($"Genesis Tree 3.27: {(s.RevertNodes ? $"{Genesis327Values.Nodes.Count} nodes at their 3.27 values" : "nodes unchanged")}; " +
            $"points {string.Join(", ", names.Select((n, i) => $"{n} {caps[i]}"))}. Re-enter an area to see the points.");
    }

    public void Dispose()
    {
        if (_stats is not null && BreachGenesisTree.NodeStatsHook == _stats) BreachGenesisTree.NodeStatsHook = null;
        if (_points is not null && BreachGenesisTree.PointsHook == _points) BreachGenesisTree.PointsHook = null;
    }
}
