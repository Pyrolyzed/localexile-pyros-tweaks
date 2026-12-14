// Pyro's Tweaks, Pack Scaling: more packs, more monsters per pack, and more magic and rare packs, in every area: the campaign's and the
// maps'.
//
// Each amount is the area's own total, plus a flat amount, times a multiplier: (area + flat) x multiplier.
// - Pack count: an area has 100% of its scattered packs. 2 and +50: (100% + 50%) x 2 = 300%, three times the packs, as
//   far as the area has room for them (pack centres stay 28 cells apart).
// - Pack size: an area has 100% (a map: 100% plus its pack size mods). 2 and +100: 100% becomes 400%, 150% becomes 500%.
// - Magic and rare monsters: an area has 100% of the packs of that rarity it rolls (a map: plus its "increased number of
//   magic/rare monsters"). What is above 100% turns that share more of the area's packs magic or rare, as a map's mod does.
//   The game only ever adds such packs, so a result below 100% leaves the area as it rolled.
// GameHooks.AreaPackDensity and AreaPackScale come with core-patch/pack-scale-hooks.patch (LocalExile#2264).
public sealed record PackScalingSettings(bool Enabled,
    double PackCountMultiplier, double PackCountFlat,
    double PackSizeMultiplier, double PackSizeFlat,
    double MagicMultiplier, double MagicFlat,
    double RareMultiplier, double RareFlat);

public sealed class PackScalingTweak : ITweak
{
    // 10,000% pack size: a pack's members stand within 36 cells of its centre, 3 apart, so at about this size the space
    // is full. Past it the game only spends 60 tries on each member that no longer fits, which slows an area's loading.
    const double MaxPackSize = 100;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.PackScaling;
        var count = new Scaling(s.PackCountMultiplier, s.PackCountFlat);
        var size = new Scaling(s.PackSizeMultiplier, s.PackSizeFlat);
        var magic = new Scaling(s.MagicMultiplier, s.MagicFlat);
        var rare = new Scaling(s.RareMultiplier, s.RareFlat);
        string id = mod.Manifest.Id;

        if (!count.Changes && !size.Changes && !magic.Changes && !rare.Changes)
        {
            mod.Log("Pack Scaling: every setting leaves the areas as they are.");
            return;
        }

        // The area's factor is 1 (the Labyrinth's trials more): its own count is 100% of it.
        if (count.Changes)
            GameHooks.AreaPackDensity.Add(id, (player, density) => Math.Max(0, count.Of(100) / 100 * density));

        if (size.Changes || magic.Changes || rare.Changes)
            GameHooks.AreaPackScale.Add(id, (player, scale) => scale with
            {
                // The scale's Size is a factor (1 = 100%); at 0 or below the game would read it as 100%.
                Size = size.Changes ? Math.Clamp(size.Of(Factor(scale.Size) * 100) / 100, .01, MaxPackSize) : scale.Size,
                MagicIncrease = magic.Changes ? Increase(magic.Of(100 + scale.MagicIncrease)) : scale.MagicIncrease,
                RareIncrease = rare.Changes ? Increase(rare.Of(100 + scale.RareIncrease)) : scale.RareIncrease,
            });

        mod.Log($"Pack Scaling: pack count {count}, pack size {size}, magic monsters {magic}, rare monsters {rare}. " +
            "New areas have them; an area already open keeps its monsters.");
    }

    public void Dispose() { }

    // A default scale's Size is 0, which the game reads as 1.
    static double Factor(double size) => size > 0 ? size : 1;

    // A total in % (100 = the area's own) as the "increased number of" the game adds to 100%.
    static int Increase(double totalPct) => (int)Math.Round(Math.Clamp(totalPct - 100, -100, 1_000_000), MidpointRounding.AwayFromZero);

    readonly record struct Scaling(double Multiplier, double Flat)
    {
        public bool Changes => Multiplier != 1 || Flat != 0;
        public double Of(double pct) => (pct + Flat) * Multiplier;
        public override string ToString() =>
            (Flat != 0 ? $"(area +{Flat:0.##}%)" : "area") + $" x{Multiplier:0.##}";
    }
}
