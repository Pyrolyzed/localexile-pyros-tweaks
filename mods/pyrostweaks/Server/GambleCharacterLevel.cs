// Pyro's Tweaks, Gamble Prices by Character Level: gold gambling (Faustus and the other gamble vendors) is priced by the current
// character's level.
//
// The game raises a low-level character's gamble prices to at least min(highest league character's level - 20, 68)
// (GambleWindow.PriceLevel). Through GameEvents.Gambles this mod reprices every core offer that was priced at that level
// at GambleWindow.CharacterLevel instead. An offer is recognised by its gold: the price of one of the core price groups
// at PriceLevel. Offers other mods priced some other way don't match, so they keep their price. If the core formulas
// ever change, nothing matches and every price stays as the game made it.
public sealed class GambleCharacterLevelTweak : ITweak
{
    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        GameEvents.Gambles.Add(mod.Manifest.Id, window =>
        {
            if (window.PriceLevel <= window.CharacterLevel) return;
            int repriced = 0;
            for (int i = 0; i < window.Offers.Count; i++)
            {
                var offer = window.Offers[i];
                foreach (var group in Groups)
                {
                    if (Price(group, window.PriceLevel) != offer.Gold) continue;
                    window.Offers[i] = offer with { Gold = Price(group, window.CharacterLevel) };
                    repriced++;
                    break;
                }
            }
            mod.Log($"Gamble Prices by Character Level: {window.Npc}: {repriced} of {window.Offers.Count} offers priced at level {window.CharacterLevel} instead of {window.PriceLevel}");
        });
        mod.Log("Gamble Prices by Character Level: loaded.");
    }

    public void Dispose() { }

    enum Group { Heavy, Light, Quiver, Belt, Ring, Amulet }

    static readonly Group[] Groups = Enum.GetValues<Group>();

    // The Game module's gold gambling price (Gambling.Price, poewiki's 3.29 formulas), which mods cannot call.
    static uint Price(Group group, int characterLevel)
    {
        int level = Math.Clamp(characterLevel, 4, 83);
        double price = group switch
        {
            Group.Heavy => Math.Pow(1.035, level) * (17.36 + 1.9328 * level),
            Group.Light => Math.Pow(1.035, level) * (12.51 + 1.9328 * level),
            Group.Quiver => 42.97 * Math.Pow(1.047, level),
            Group.Belt => 71.635 * Math.Pow(1.047, level),
            Group.Ring => 90.74 * Math.Pow(1.047, level),
            _ => 133.717 * Math.Pow(1.047, level),
        };
        return (uint)Math.Max(1, Math.Truncate(price));
    }
}
