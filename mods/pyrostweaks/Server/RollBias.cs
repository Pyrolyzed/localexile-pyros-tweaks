// Pyro's Tweaks, Roll Bias: unique items' modifier values and armour pieces' base defences land nearer the best (or
// worst) end of their ranges.
//
// A value's place in its range is an even random number t in [0, 1). A bias b > 0 turns it into 1 - (1 - t)^(1 / (1 - b)),
// whose average is 1 - (1 - b) / (2 - b): 0 keeps the game's 50%, 0.5 gives 67%, and at 1 every roll is the top. A bias
// b < 0 turns it into t^(1 / (1 + b)), the mirror image. The place then picks one of the range's whole values, as evenly
// as the game's own roll does at 0.
//
// Which end is the best comes from the stat (StatDirections): the sign ordinary affixes give it, as prefixes and
// suffixes are always buffs, so a unique's drawback such as reduced movement speed is best at its smaller value. For a
// stat no affix has (or one they give both signs), a short list of stats that hurt the player (damage taken, costs,
// curses and damage on yourself, toxicity, requirements) is best low, and any other stat high. UniqueCatalog.ValueRollHook and ItemCatalog.DefenceRollHook come
// with core-patch/item-roll-hooks.patch.
using GameServer.Core.Protocol.Instance;
using GameServer.Core;

public sealed record RollBiasSettings(bool Enabled, int UniqueModifiers, int BaseDefences);

public sealed class RollBiasTweak : ITweak
{
    Func<ModCatalog.Mod, ModSection, int, (int Min, int Max), Random, int>? _values;
    Func<Random, int>? _defences;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        double unique = Math.Clamp(settings.RollBias.UniqueModifiers, -100, 100) / 100.0;
        double defences = Math.Clamp(settings.RollBias.BaseDefences, -100, 100) / 100.0;

        var directions = new StatDirections();
        if (unique != 0)
            UniqueCatalog.ValueRollHook = _values = (row, section, stat, range, random) =>
            {
                // Explicit modifiers only: a unique's implicit, hidden and enchantment rows keep the game's roll, and so does a
                // value that picks something (which support gem, which ring).
                if (section != ModSection.Explicit || stat >= row.Stats.Count || directions.IsChoice(row.Stats[stat].Id)) return Even(range, random);
                int steps = Pick(range.Max - range.Min + 1, unique, random);
                return directions.HigherIsBetter(row.Stats[stat].Id) ? range.Min + steps : range.Max - steps;
            };
        if (defences != 0)
            ItemCatalog.DefenceRollHook = _defences = random => Pick(Item.MaximumDefenceBaseRoll + 1, defences, random);

        mod.Log($"Roll Bias: unique modifier values {Describe(unique)}, base defences {Describe(defences)}.");
    }

    public void Dispose()
    {
        if (_values is not null && UniqueCatalog.ValueRollHook == _values) UniqueCatalog.ValueRollHook = null;
        if (_defences is not null && ItemCatalog.DefenceRollHook == _defences) ItemCatalog.DefenceRollHook = null;
    }

    static int Even((int Min, int Max) range, Random random) => random.Next(range.Min, range.Max + 1);

    /// <summary>One of <paramref name="count"/> places, 0 the worst and count - 1 the best, with the bias.</summary>
    internal static int Pick(int count, double bias, Random random)
    {
        if (bias >= 1) return count - 1;
        if (bias <= -1) return 0;
        double t = random.NextDouble();
        double place = bias > 0 ? 1 - Math.Pow(1 - t, 1 / (1 - bias)) : bias < 0 ? Math.Pow(t, 1 / (1 + bias)) : t;
        return Math.Clamp((int)(place * count), 0, count - 1);
    }

    /// <summary>The average place in a range a bias gives, as the log shows it.</summary>
    static string Describe(double bias) =>
        bias == 0 ? "off (the game's even roll)"
        : bias >= 1 ? "always the best" : bias <= -1 ? "always the worst"
        : $"{bias * 100:+0;-0}% (on average {(bias > 0 ? 1 - (1 - bias) / (2 - bias) : (1 + bias) / (2 + bias)) * 100:0}% along the range)";
}

/// <summary>Whether a higher value of a stat is better for the player.</summary>
sealed class StatDirections
{
    /// <summary>Stats no ordinary affix settles that hurt the player, so less is better (PoE 3.29's unique mods).</summary>
    static readonly HashSet<string> LowerIsBetter = new(StringComparer.Ordinal)
    {
        "additional_rage_loss_per_minute", "base_enemy_critical_strike_chance_+%_against_self", "base_rage_cost_+%",
        "chance_to_curse_self_with_punishment_on_kill_%", "chaos_damage_taken_+", "cold_damage_taken_+",
        "elemental_ailment_on_self_duration_+%_with_rare_abyss_jewel_socketed", "elemental_damage_taken_+%",
        "enemy_critical_strike_chance_+%_against_self_20_times_value", "extra_damage_taken_from_crit_+%_from_poisoned_enemy",
        "extra_damage_taken_from_crit_+%_while_affected_by_determination", "fire_damage_taken_+", "lightning_damage_taken_+",
        "link_skills_grant_minions_damage_taken_+%_final_from_hallowed_monarch", "local_strength_requirement_+",
        "local_tincture_toxicity_rate_+%", "mana_cost_+%_per_200_mana_spent_recently", "map_player_base_chaos_damage_taken_per_minute",
        "minion_skill_mana_cost_+%", "physical_and_chaos_damage_taken_+%_final_while_not_unhinged", "physical_damage_taken_+%",
        "physical_damage_taken_+_vs_beasts", "physical_ranged_attack_damage_taken_+", "raise_spectre_mana_cost_+%",
        "raised_zombies_fire_damage_%_of_maximum_life_taken_per_minute", "reflect_damage_taken_and_minion_reflect_damage_taken_+%",
        "self_curse_duration_+%", "self_fire_damage_on_skill_use", "self_physical_damage_on_movement_skill_use",
        "self_physical_damage_on_skill_use_%_max_life_per_warcry_exerting_action", "skill_mana_cost_+_while_affected_by_clarity",
        "skill_mana_cost_+_with_non_channelling_skills_while_affected_by_clarity",
        "summoned_skeletons_fire_damage_%_of_maximum_life_taken_per_minute", "vaal_skill_soul_gain_preventation_duration_+%",
    };

    /// <summary>Stats whose value picks something instead of being an amount, beside those named an index: a Timeless Jewel's
    /// seed and conqueror, Thread of Hope's ring, a haunting, a minion type, fishing gear.</summary>
    static readonly HashSet<string> Choices = new(StringComparer.Ordinal)
    {
        "local_unique_jewel_alternate_tree_seed", "local_unique_jewel_alternate_tree_keystone", "local_jewel_variable_ring_radius_value",
        "item_is_haunted", "maximum_number_of_X_minion_type_doubled", "fishing_hook_type", "fishing_lure_type",
    };

    readonly Dictionary<uint, bool> _byKey = [];
    readonly HashSet<uint> _choices = [];

    /// <summary>Reads the stats' ids and the ordinary affixes (Mods GenerationType 1 and 2) once.</summary>
    public StatDirections()
    {
        if (!ClientTables.Has("Stats") || !ClientTables.Has("Mods")) return;
        var ids = new List<string>();
        foreach (var row in ClientTables.Table("Stats")) ids.Add(row.Text("Id") ?? "");
        // The signs affixes give each stat (by Stats row): +1 positive, -1 negative, 0 both.
        var signs = new Dictionary<int, int>();
        foreach (var row in ClientTables.Table("Mods"))
        {
            if (row.IntOrNull("GenerationType") is not (1 or 2)) continue;
            for (int n = 1; n <= 6; n++)
            {
                if (row.IntOrNull($"StatsKey{n}") is not int key || row.IntOrNull($"Stat{n}Min") is not int min
                    || row.IntOrNull($"Stat{n}Max") is not int max || min + max == 0) continue;
                int sign = min + max > 0 ? 1 : -1;
                signs[key] = signs.TryGetValue(key, out int seen) && seen != sign ? 0 : sign;
            }
        }
        for (int row = 0; row < ids.Count; row++)
        {
            string id = ids[row];
            bool higher = signs.TryGetValue(row, out int sign) && sign != 0 ? sign > 0
                : !LowerIsBetter.Contains(id) && !id.EndsWith("_-2%_per_1", StringComparison.Ordinal);
            _byKey[(uint)row + 1] = higher;
            if (Choices.Contains(id) || id.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '_').EndsWith("_index", StringComparison.Ordinal))
                _choices.Add((uint)row + 1);
        }
    }

    /// <summary>Whether a stat's value picks something, so that no value of it is better.</summary>
    public bool IsChoice(uint key) => _choices.Contains(key);

    /// <summary>By the stat's key (Stats.dat row + 1); a stat the tables do not have counts as more is better.</summary>
    public bool HigherIsBetter(uint key) => _byKey.GetValueOrDefault(key, true);
}
