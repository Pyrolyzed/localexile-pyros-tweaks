// Pyro's Tweaks, Kingsmarch Shipping and Kingsmarch Mapping: multiplies what shipments and map runs bring back, by kind.
//
// GameEvents.RewardPool has a run's rewards before they are stored: a shipment's in the pool
// "settlers_shipping_special_uniques" (every reward, not only the special uniques), a map run's in "settlers_mapping",
// which comes with core-patch/item-roll-hooks-2.patch (so Mapping is in the Core Patch variant only). What stacks gets a
// larger or smaller stack; of the rest there are more or fewer pieces, each new one rolled by itself. A fraction is a
// chance: 1.5 is one more half of the time.
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

public sealed record KingsmarchShippingSettings(bool Enabled, double Currency, double Tattoos, double Equipment, double Uniques);

public sealed class KingsmarchShippingTweak : ITweak
{
    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.KingsmarchShipping;
        KingsmarchRewards.Start(mod, "Kingsmarch Shipping", "settlers_shipping_special_uniques", new()
        {
            [RewardKind.Currency] = s.Currency, [RewardKind.Tattoos] = s.Tattoos, [RewardKind.Equipment] = s.Equipment, [RewardKind.Uniques] = s.Uniques,
        });
    }

    public void Dispose() { }
}

public enum RewardKind { Currency, Tattoos, Scarabs, Maps, Equipment, Uniques }

public static class KingsmarchRewards
{
    public const double Most = 10;

    public static void Start(IModContext mod, string name, string pool, Dictionary<RewardKind, double> multipliers)
    {
        foreach (var kind in multipliers.Keys.ToList())
            multipliers[kind] = double.IsFinite(multipliers[kind]) ? Math.Clamp(multipliers[kind], 0, Most) : 1;
        if (multipliers.Values.Any(m => m != 1))
            GameEvents.RewardPool.Add(mod.Manifest.Id, roll =>
            {
                if (roll.PoolId != pool) return;
                var changed = Multiply(roll.Player, roll.Rewards, multipliers, Random.Shared);
                roll.Rewards.Clear();
                roll.Rewards.AddRange(changed);
            });
        mod.Log($"{name}: {string.Join(", ", multipliers.Select(m => $"{m.Key} x{m.Value:0.##}"))}.");
    }

    /// <summary>The kind of a reward, or null for one no setting is for (another mod's, say): it stays as it is.</summary>
    static RewardKind? KindOf(Item item, ItemCatalog.BaseType type) =>
        item.Rarity == ItemRarity.Unique ? RewardKind.Uniques
        : type.Id.StartsWith("Metadata/Items/Scarabs/", StringComparison.Ordinal) ? RewardKind.Scarabs
        : type.Class == "Map" ? RewardKind.Maps
        : type.Id.StartsWith("Metadata/Items/Currency/AncestralTattoo", StringComparison.Ordinal)
            || type.Id.StartsWith("Metadata/Items/Currency/Runegraft", StringComparison.Ordinal) ? RewardKind.Tattoos
        : type.Class == "StackableCurrency" ? RewardKind.Currency
        : !type.Stackable && type.Components.Contains("Mods") ? RewardKind.Equipment : null;

    static List<Item> Multiply(Player player, IReadOnlyList<Item> rewards, IReadOnlyDictionary<RewardKind, double> multipliers, Random random)
    {
        var items = Game.ItemsFor(player);
        var result = new List<Item>();
        // The stacks of one thing are one amount, so that a fraction is rolled once for it and full stacks stay few.
        var amounts = new Dictionary<uint, (Item First, ItemCatalog.BaseType Type, double Multiplier, long Count)>();
        foreach (var item in rewards)
        {
            if (items.ByHash(item.TypeHash) is not { } type || KindOf(item, type) is not { } kind
                || !multipliers.TryGetValue(kind, out double multiplier) || multiplier == 1) { result.Add(item); continue; }
            if (type.Stackable && item.Mods.Count == 0)
            {
                long count = Math.Max(1, (int)item.StackSize);
                amounts[item.TypeHash] = amounts.TryGetValue(item.TypeHash, out var now) ? now with { Count = now.Count + count } : (item, type, multiplier, count);
                continue;
            }
            int pieces = (int)Rounded(multiplier, random);
            for (int i = 0; i < pieces; i++) result.Add(i == 0 ? item : Another(player, items, item, type, kind, random));
        }
        foreach (var (first, type, multiplier, count) in amounts.Values)
        {
            int most = Math.Max(1, (int)type.MaxStack);
            for (long left = Rounded(count * multiplier, random); left > 0; left -= most)
                result.Add(first with { StackSize = (ushort)Math.Min(left, most) });
        }
        return result;
    }

    static long Rounded(double amount, Random random)
    {
        double whole = Math.Floor(amount + 1e-9), rest = Math.Max(0, amount - whole);
        return (long)whole + (rest > 1e-9 && random.NextDouble() < rest ? 1 : 0);
    }

    /// <summary>One more piece like the given one: the same unique, a rare of the same item class, a map as it is.</summary>
    static Item Another(Player player, ItemCatalog items, Item item, ItemCatalog.BaseType type, RewardKind kind, Random random)
    {
        if (kind == RewardKind.Uniques)
        {
            var uniques = Game.UniquesFor(player);
            return uniques.DefinitionOf(item) is { } unique && uniques.Create(unique, random) is { } made
                ? made with { ItemLevel = item.ItemLevel, Identified = item.Identified } : item;
        }
        if (kind != RewardKind.Equipment || item.Rarity is not (ItemRarity.Magic or ItemRarity.Rare)) return item;
        var bases = items.All.Where(t => t.Class == type.Class && t.Supported && !t.Stackable && ItemDrops.Droppable(t)
            && t.Components.Contains("Mods") && t.DropLevel <= item.ItemLevel).ToList();
        var chosen = bases.Count > 0 ? bases[random.Next(bases.Count)] : type;
        return Game.RollsFor(player).Roll(ItemCatalog.Create(chosen, random: random) with { ItemLevel = item.ItemLevel }, item.Rarity, random)
            with { Identified = item.Identified };
    }
}
