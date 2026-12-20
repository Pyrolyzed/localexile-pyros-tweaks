// Pyro's Tweaks, Voices Passives: the weights of the number of added small passives on a Voices that drops (or is made
// any other way). Voices draws one option of its roll group (world.db unique_item_roll_options): 1 passive weight 5,
// 3 passives 25, 5 passives 300, 7 passives 670, so 0.5% / 2.5% / 30% / 67%. UniqueCatalog.RollWeightHook (core patch
// skill-combat-hooks.patch) replaces them; 0 never rolls that count (at least one must stay above 0).
public sealed record VoicesPassivesSettings(bool Enabled, int OnePassive, int ThreePassives, int FivePassives, int SevenPassives);

public sealed class VoicesPassivesTweak : ITweak
{
    const string Voices = "Voices";

    Func<string, string, int, int>? _hook;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.VoicesPassives;
        var weights = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["ExpansionJewelEmptyPassiveUnique__1"] = Math.Max(0, s.OnePassive),
            ["ExpansionJewelEmptyPassiveUnique__2"] = Math.Max(0, s.ThreePassives),
            ["ExpansionJewelEmptyPassiveUnique_3_"] = Math.Max(0, s.FivePassives),
            ["ExpansionJewelEmptyPassiveUnique__4"] = Math.Max(0, s.SevenPassives),
        };
        int total = weights.Values.Sum();
        if (total == 0)
        {
            mod.Log("Voices Passives: every weight is 0, so the game's weights stay.");
            return;
        }
        UniqueCatalog.RollWeightHook = _hook = (unique, option, weight) =>
            unique == Voices && weights.TryGetValue(option, out int w) ? w : weight;
        string Pct(int w) => $"{100.0 * w / total:0.##}%";
        mod.Log($"Voices Passives: 1 passive {Pct(weights["ExpansionJewelEmptyPassiveUnique__1"])}, " +
            $"3 {Pct(weights["ExpansionJewelEmptyPassiveUnique__2"])}, 5 {Pct(weights["ExpansionJewelEmptyPassiveUnique_3_"])}, " +
            $"7 {Pct(weights["ExpansionJewelEmptyPassiveUnique__4"])}.");
    }

    public void Dispose()
    {
        if (_hook is not null && UniqueCatalog.RollWeightHook == _hook) UniqueCatalog.RollWeightHook = null;
    }
}
