// Pyro's Tweaks, Monster Multipliers: multiplies the damage, life and energy shield, attack and cast speed, resistances,
// evasion and armour of every hostile monster: normal, magic, rare, unique and bosses, in the campaign and in maps.
//
// Each is a "more" stat of its own (MonsterScaling), set as a monster is created and read once where the value is final,
// so it multiplies what the game, the map and the monster's own mods add up to. GameHooks.MonsterStatsComposed and
// MonsterScaling come with core-patch/monster-scarab-hiveblood-hooks.patch; monster-ground-damage.patch has the damage of
// the grounds and beams that boss fights work out by themselves. A monster keeps the multipliers it was created with.
public sealed record MonsterMultipliersSettings(bool Enabled, double Damage, double Life, double Speed, double Resistances,
    double Evasion, double Armour);

public sealed class MonsterMultipliersTweak : ITweak
{
    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.MonsterMultipliers;
        (uint Stat, double Multiplier)[] all =
        [
            (MonsterScaling.Damage, Math.Clamp(s.Damage, 0, 100)),
            (MonsterScaling.Life, Math.Clamp(s.Life, 0.01, 100)),
            (MonsterScaling.Speed, Math.Clamp(s.Speed, 0.1, 10)),
            (MonsterScaling.Resistances, Math.Clamp(s.Resistances, 0, 10)),
            (MonsterScaling.Evasion, Math.Clamp(s.Evasion, 0, 100)),
            (MonsterScaling.Armour, Math.Clamp(s.Armour, 0, 100)),
        ];
        (uint Stat, int More)[] changed = [.. all.Select(e => (e.Stat, More: (int)Math.Round((e.Multiplier - 1) * 100)))
            .Where(e => e.More != 0)];
        if (changed.Length == 0)
        {
            mod.Log("Monster Multipliers: every multiplier is 1, the game's monsters.");
            return;
        }
        GameHooks.MonsterStatsComposed.Add(mod.Manifest.Id, (_, _, _, _, stats) =>
        {
            foreach (var (stat, more) in changed) stats[stat] = more;
        });
        mod.Log($"Monster Multipliers: damage x{all[0].Multiplier:0.##}, life and energy shield x{all[1].Multiplier:0.##}, " +
            $"attack and cast speed x{all[2].Multiplier:0.##}, resistances x{all[3].Multiplier:0.##}, " +
            $"evasion x{all[4].Multiplier:0.##}, armour x{all[5].Multiplier:0.##}. New monsters have them.");
    }

    public void Dispose() { }
}
