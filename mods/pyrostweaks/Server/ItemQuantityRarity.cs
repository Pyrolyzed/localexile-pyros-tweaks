// Pyro's Tweaks, Item Quantity and Rarity: every area's item quantity and rarity, campaign and maps.
//
// An area's factor is (100% + flat) x (100% + the area's own increase) x multiplier, so the flat amount is scaled by the
// map's own modifiers and by the multiplier, and the multiplier by everything. The player's own quantity and rarity, the
// monster's and the party's then multiply it as they do in the game. 50 flat and x2 in a map with 80% increased quantity:
// 150% x 180% x 2 = 540%.
// The area's quantity and rarity count for monsters, chests, strongboxes, gold and (quantity only) map drops.
// GameHooks.AreaQuantityRarity comes with core-patch/loot-hooks.patch.
public sealed record ItemQuantityRaritySettings(bool Enabled,
    double QuantityFlat, double QuantityMultiplier, double RarityFlat, double RarityMultiplier);

public sealed class ItemQuantityRarityTweak : ITweak
{
    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.ItemQuantityRarity;
        GameHooks.AreaQuantityRarity.Add(mod.Manifest.Id, (player, area) => (
            Scaled(area.Iiq, s.QuantityFlat, s.QuantityMultiplier),
            Scaled(area.Iir, s.RarityFlat, s.RarityMultiplier)));
        mod.Log($"Item Quantity and Rarity: quantity (100% +{s.QuantityFlat:0.##}%) x{s.QuantityMultiplier:0.##}, " +
            $"rarity (100% +{s.RarityFlat:0.##}%) x{s.RarityMultiplier:0.##}, times each area's own.");
    }

    public void Dispose() { }

    /// <summary>The increase (percent on top of 100%) for an area with this increase of its own.</summary>
    internal static int Scaled(int increased, double flat, double multiplier) =>
        (int)Math.Round((100 + flat) * Math.Max(0, 100.0 + increased) / 100 * multiplier - 100);
}
