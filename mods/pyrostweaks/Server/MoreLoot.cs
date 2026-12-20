// Pyro's Tweaks, More Loot: "more maps / scarabs / divination cards / currency / gold / Atlas drops found", as the map modifiers of the same
// name give them (Nightmare maps' "X% more Currency found in Area"), but in every area.
//
// Each is extra drops on top of the rest, never a bigger share of the same number of drops, and multiplies with the game's
// own sources: a map with 47% more currency and a multiplier of 2 gives 2.94 times the currency. They reach what the map
// modifiers reach: monsters' drops, not chests or league rewards.
// - Atlas drops are 3.30's term for maps and threads, which took the scarabs' place: here, maps and scarabs. So maps and
//   scarabs each take their own multiplier and this one.
// - DropWeights.CurrencyMore comes with core-patch/loot-hooks.patch. DropWeights.Currency would turn other drops into currency.
public sealed record MoreLootSettings(bool Enabled, double Maps, double Scarabs, double DivinationCards, double Currency, double Gold, double AtlasDrops);

public sealed class MoreLootTweak : ITweak
{
    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.MoreLoot;
        GameEvents.Drops.Add(mod.Manifest.Id, drops =>
        {
            drops.Weights.CurrencyMore *= s.Currency;
            drops.Gold *= s.Gold;
            drops.Weights.Cards *= s.DivinationCards;
            drops.Weights.Scarabs *= s.Scarabs * s.AtlasDrops;
            drops.MapRelated *= s.Maps * s.AtlasDrops;
        });
        mod.Log($"More Loot: maps x{s.Maps:0.##}, scarabs x{s.Scarabs:0.##}, divination cards x{s.DivinationCards:0.##}, currency x{s.Currency:0.##}, gold x{s.Gold:0.##}, " +
            $"Atlas drops (maps and scarabs) x{s.AtlasDrops:0.##}.");
    }

    public void Dispose() { }
}
