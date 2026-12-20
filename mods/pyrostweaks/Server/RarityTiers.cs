// Pyro's Tweaks, 3.30 Rarity: item rarity also decides which currency, divination card or unique drops, as in 3.30, not only
// whether equipment is magic, rare or unique. It changes what drops, never how much.
//
// GGG publishes no formula, so this is one with the behaviour its patch notes describe. A drop picks several times and keeps
// the rarest pick: 1 + (rarity - 1) x effect times, with rarity 1 for no increase and 3 for 200% increased. The rarest items
// (Mirror of Kalandra, The Doctor, Mageblood) get close to that many times likelier, and the commonest fade: something
// that is 30% of picks is 3% of them at 3 picks and gone at 10. Rarity is the drop's whole: area, player and the monster's
// modifiers for a kill, area and container for a chest. A monster's plain magic, rare or unique rarity does not count.
// ItemDrops.TierPicksHook comes with core-patch/loot-hooks.patch.
public sealed record RarityTiersSettings(bool Enabled, double DivinationCards, double Currency, double Uniques);

public sealed class RarityTiersTweak : ITweak
{
    // Below one pick (reduced rarity) the common end gains; never so few that only it is left.
    const double MinPicks = .1;

    Func<ItemDrops.TieredPick, double, double>? _hook;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.RarityTiers;
        ItemDrops.TierPicksHook = _hook = (pick, rarity) => Math.Max(MinPicks, 1 + (rarity - 1) * pick switch
        {
            ItemDrops.TieredPick.Currency => s.Currency,
            ItemDrops.TieredPick.Card => s.DivinationCards,
            _ => s.Uniques,
        });
        mod.Log($"3.30 Rarity: effect on divination cards x{s.DivinationCards:0.##}, currency x{s.Currency:0.##}, uniques x{s.Uniques:0.##}.");
    }

    public void Dispose()
    {
        if (_hook is not null && ItemDrops.TierPicksHook == _hook) ItemDrops.TierPicksHook = null;
    }
}
