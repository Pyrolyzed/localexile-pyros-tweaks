// Pyro's Tweaks, Kingsmarch Mapping: see KingsmarchRewards.cs. The pool comes with core-patch/item-roll-hooks-2.patch.
public sealed record KingsmarchMappingSettings(bool Enabled, double Currency, double Scarabs, double Maps, double Equipment, double Uniques);

public sealed class KingsmarchMappingTweak : ITweak
{
    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.KingsmarchMapping;
        KingsmarchRewards.Start(mod, "Kingsmarch Mapping", "settlers_mapping", new()
        {
            [RewardKind.Currency] = s.Currency, [RewardKind.Scarabs] = s.Scarabs, [RewardKind.Maps] = s.Maps,
            [RewardKind.Equipment] = s.Equipment, [RewardKind.Uniques] = s.Uniques,
        });
    }

    public void Dispose() { }
}
