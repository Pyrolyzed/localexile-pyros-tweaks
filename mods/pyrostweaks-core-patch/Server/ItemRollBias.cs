// Pyro's Tweaks, Gambling and Modifier Bias: what gambled items are, and how good the modifiers are that currency, the
// crafting bench, Harvest and drops give.
//
// Rarity: each multiplier scales one outcome's share of the game's own chances, which rise with level, and the three
// shares are brought back to 100%.
//
// Tiers: with bias b > 0, what lies c of the way up the game's own chances (0 the lowest tier, 1 the highest) moves to
// 1 - (1 - c)^(1 - b): 0 changes nothing, 0.5 makes a top tier with 1% of the chances 10%, and at 1 only the top is
// left. b < 0 is the mirror image. Every family of modifiers keeps the chances it has as a whole, so what an item gets
// stays as random as it is: only which tier of it changes. No tier the game would not allow is ever added.
//
// Values: the same bias as Roll Bias' (RollBiasTweak.Pick), and the same idea of which end is the best (StatDirections).
//
// ItemRollScope and GameEvents.GambleRolls come with core-patch/item-roll-hooks-2.patch.
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

public sealed record GamblingSettings(bool Enabled, double MagicMultiplier, double RareMultiplier, double UniqueMultiplier,
    int BaseBias, int ModifierBias, int ValueBias);

public sealed record ModifierBiasSettings(bool Enabled, int DivineValues, int BlessedValues, int BenchValues,
    int ExaltedTiers, int ExaltedValues, int RegalTiers, int RegalValues, int AugmentationTiers, int AugmentationValues,
    int DropTiers, int DropValues, int OtherTiers, int OtherValues);

public sealed class ItemRollBiasTweak : ITweak
{
    /// <summary>A source's bias: of the tiers and of the values, -1 to 1.</summary>
    sealed record Bias(double Tiers, double Values)
    {
        public ItemRolls.AffixFilter? Filter;
        public ItemRollScope.ValueRoll? Roll;
    }

    static readonly HashSet<string> Divine = [CurrencyEffects.DivineOrb], Blessed = [CurrencyEffects.BlessedOrb],
        Regal = [CurrencyEffects.RegalOrb, CurrencyEffects.FoulbornRegalOrb, "Metadata/Items/Currency/CurrencyGraftUpgradeMagicToRare"],
        Augmentation = [CurrencyEffects.OrbOfAugmentation, CurrencyEffects.FoulbornOrbOfAugmentation, "Metadata/Items/Currency/CurrencyGraftAddModToMagic"];

    // The modifiers of what a player wears or sockets: items, flasks, bench crafts, jewels, abyss jewels, Delve's, cluster jewels,
    // unveiled ones, tinctures and charms (Mods.Domain). Not those of maps, logbooks, contracts and the like, where "better" has no one meaning.
    static readonly HashSet<int> PlayerDomains = [1, 2, 9, 10, 13, 16, 21, 28, 34, 35];

    const int MostWeight = 1_000_000;

    Func<string, ItemRollScope.ValueRoll?>? _values;
    Func<string, ItemRolls.AffixFilter?>? _affixes;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var none = new Bias(0, 0);
        Bias gamble = none, divine = none, blessed = none, bench = none, exalted = none, regal = none, augmentation = none, drop = none, other = none;
        if (settings.Gambling is { Enabled: true } g)
        {
            gamble = Of(g.ModifierBias, g.ValueBias);
            double magic = Multiplier(g.MagicMultiplier), rare = Multiplier(g.RareMultiplier), unique = Multiplier(g.UniqueMultiplier);
            double bases = Fraction(g.BaseBias);
            if (magic != 1 || rare != 1 || unique != 1 || bases != 0)
                GameEvents.GambleRolls.Add(mod.Manifest.Id, roll =>
                {
                    Rarity(roll, magic, rare, unique);
                    if (bases != 0) Reweigh(roll.BaseWeights, [.. roll.Bases.Select(b => b.DropLevel)], bases);
                });
            mod.Log($"Gambling: magic x{magic:0.##}, rare x{rare:0.##}, unique x{unique:0.##}, bases {g.BaseBias:+0;-0;0}%, modifier tiers {g.ModifierBias:+0;-0;0}%, values {g.ValueBias:+0;-0;0}%.");
        }
        else mod.Log("Gambling: off.");
        if (settings.ModifierBias is { Enabled: true } m)
        {
            (divine, blessed, bench) = (Of(0, m.DivineValues), Of(0, m.BlessedValues), Of(0, m.BenchValues));
            (exalted, regal, augmentation) = (Of(m.ExaltedTiers, m.ExaltedValues), Of(m.RegalTiers, m.RegalValues), Of(m.AugmentationTiers, m.AugmentationValues));
            (drop, other) = (Of(m.DropTiers, m.DropValues), Of(m.OtherTiers, m.OtherValues));
            mod.Log($"Modifier Bias (tiers/values): Divine {m.DivineValues:+0;-0;0}%, Blessed {m.BlessedValues:+0;-0;0}%, bench {m.BenchValues:+0;-0;0}%, "
                + $"Exalted {m.ExaltedTiers:+0;-0;0}/{m.ExaltedValues:+0;-0;0}%, Regal {m.RegalTiers:+0;-0;0}/{m.RegalValues:+0;-0;0}%, Augmentation {m.AugmentationTiers:+0;-0;0}/{m.AugmentationValues:+0;-0;0}%, "
                + $"drops {m.DropTiers:+0;-0;0}/{m.DropValues:+0;-0;0}%, other crafting {m.OtherTiers:+0;-0;0}/{m.OtherValues:+0;-0;0}%.");
        }
        else mod.Log("Modifier Bias: off.");

        Bias[] all = [gamble, divine, blessed, bench, exalted, regal, augmentation, drop, other];
        var directions = all.Any(b => b.Values != 0) ? new StatDirections() : null;
        foreach (var bias in all)
        {
            if (bias.Tiers != 0) bias.Filter = pool => Tiers(pool, bias.Tiers);
            if (bias.Values != 0)
                bias.Roll = (row, section, stat, range, random) =>
                {
                    // Enchantments, hidden and Scourge rows keep the game's roll, and so does a value that picks something.
                    if (section is not (ModSection.Explicit or ModSection.Implicit) || !PlayerDomains.Contains(row.Domain)
                        || stat >= row.Stats.Count || directions!.IsChoice(row.Stats[stat].Id)) return random.Next(range.Min, range.Max + 1);
                    int steps = RollBiasTweak.Pick(range.Max - range.Min + 1, bias.Values, random);
                    return directions.HigherIsBetter(row.Stats[stat].Id) ? range.Min + steps : range.Max - steps;
                };
        }

        Bias For(string source) => source switch
        {
            ItemRollScope.Gamble => gamble,
            ItemRollScope.Drop => drop,
            ItemRollScope.Bench => bench,
            ItemRollScope.Harvest => other,
            _ when Divine.Contains(source) => divine,
            _ when Blessed.Contains(source) => blessed,
            _ when Regal.Contains(source) => regal,
            _ when Augmentation.Contains(source) => augmentation,
            // The Exalted Orb and its kinds: Shaper's to Warlord's, Foulborn, Tainted, Eldritch and the implant.
            _ when source.Contains("AddModToRare", StringComparison.Ordinal) => exalted,
            _ when source.StartsWith("Metadata/", StringComparison.Ordinal) => other,
            _ => none,
        };
        if (all.Any(b => b.Filter is not null)) ItemRollScope.AffixHook = _affixes = source => For(source).Filter;
        if (all.Any(b => b.Roll is not null)) ItemRollScope.ValueHook = _values = source => For(source).Roll;
    }

    public void Dispose()
    {
        if (_affixes is not null && ItemRollScope.AffixHook == _affixes) ItemRollScope.AffixHook = null;
        if (_values is not null && ItemRollScope.ValueHook == _values) ItemRollScope.ValueHook = null;
    }

    static Bias Of(int tiers, int values) => new(Fraction(tiers), Fraction(values));
    static double Fraction(int percent) => Math.Clamp(percent, -100, 100) / 100.0;
    static double Multiplier(double value) => double.IsFinite(value) ? Math.Clamp(value, 0, 1000) : 1;

    /// <summary>Scales the chances of a unique, a rare and a magic item, together 100% again. All at 0 is the game's own.</summary>
    internal static void Rarity(GambleRoll roll, double magic, double rare, double unique)
    {
        double u = roll.UniqueChance * unique, r = (1 - roll.UniqueChance) * roll.RareChance * rare,
            m = (1 - roll.UniqueChance) * (1 - roll.RareChance) * magic;
        if (u + r + m is not > 0) return;
        roll.UniqueChance = u / (u + r + m);
        // Nothing but uniques wanted: the first try has to give one, where the kind has any at this level.
        if (r + m > 0) roll.RareChance = r / (r + m); else roll.UniquePoolWeight = 0;
    }

    static double Moved(double share, double bias) =>
        bias >= 1 ? share > 1 - 1e-12 ? 1 : 0 : bias > 0 ? 1 - Math.Pow(1 - share, 1 - bias)
        : bias <= -1 ? share <= 0 ? 0 : 1 : Math.Pow(share, 1 + bias);

    /// <summary>Moves the weights towards the higher levels (or the lower ones); their total and the split within a level stay.</summary>
    internal static void Reweigh(double[] weights, IReadOnlyList<int> levels, double bias)
    {
        double total = weights.Sum();
        if (bias == 0 || !(total > 0)) return;
        double below = 0, moved = 0;
        foreach (var tier in Enumerable.Range(0, weights.Length).Where(i => weights[i] > 0).GroupBy(i => levels[i]).OrderBy(g => g.Key).ToList())
        {
            double own = tier.Sum(i => weights[i]);
            below += own;
            // The last one ends at exactly 1, whatever the additions lost.
            double to = Moved(below >= total * (1 - 1e-9) ? 1 : below / total, bias);
            foreach (int i in tier) weights[i] *= (to - moved) * total / own;
            moved = to;
        }
    }

    static IReadOnlyList<(ModCatalog.Mod Mod, int Weight)> Tiers(IReadOnlyList<(ModCatalog.Mod Mod, int Weight)> pool, double bias)
    {
        var weights = new double[pool.Count];
        bool changed = false;
        foreach (var family in Enumerable.Range(0, pool.Count).Where(i => pool[i].Weight > 0 && PlayerDomains.Contains(pool[i].Mod.Domain))
            .GroupBy(i => (pool[i].Mod.GenerationType, pool[i].Mod.ModType, pool[i].Mod.Families.FirstOrDefault())))
        {
            int[] at = [.. family];
            if (at.Length < 2) continue;
            double[] own = [.. at.Select(i => (double)pool[i].Weight)];
            Reweigh(own, [.. at.Select(i => pool[i].Mod.Level)], bias);
            for (int i = 0; i < at.Length; i++) weights[at[i]] = own[i];
            changed = true;
            // Only a tier the bias rules out altogether is left with none.
            for (int i = 0; i < at.Length; i++) if (own[i] <= 0) weights[at[i]] = -1;
        }
        if (!changed) return pool;
        for (int i = 0; i < weights.Length; i++) if (weights[i] == 0) weights[i] = pool[i].Weight;
        // Weights only count beside each other: larger ones keep the small shares when they are rounded.
        double scale = Math.Min(1000, MostWeight / Math.Max(1, weights.Max()));
        return [.. pool.Select((p, i) => (p.Mod, weights[i] > 0 ? Math.Clamp((int)Math.Round(weights[i] * scale), 1, MostWeight) : 0)).Where(p => p.Item2 > 0)];
    }
}
