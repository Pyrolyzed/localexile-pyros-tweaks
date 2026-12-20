// Pyro's Tweaks, Restored Nerfs: the passive nodes' and the Sentinel of Radiance's values before their nerfs. Both halves
// compile this file, so the tooltips and the stats the server applies cannot drift apart.
// Sources: Path of Building's passive trees for 3.25 to 3.29 (nodes); the 3.24 patch's changes (the Sentinel).
namespace PyrosTweaksShared;

public static class RestoredNerfsRules
{
    /// <summary>The settings' keys in the restoredNerfs group.</summary>
    public const string SentinelKey = "sentinelOfRadiance", GolemsKey = "golemBuffEffect", TricksterKey = "trickster";

    /// <summary>Elementalist's Liege of the Primordial as in 3.26: 100% increased Effect of Buffs granted by your Golems
    /// (3.27: 50%, 3.28: gone), beside what it gives today.</summary>
    static readonly (string Node, (string Stat, int Value)[] Stats)[] Golems =
    [
        ("AscendancyElementalist9",
            [("golem_immunity_to_elemental_damage", 1), ("golem_buff_effect_+%", 100),
             ("revive_golems_if_killed_by_enemies_ms", 4000), ("base_number_of_golems_allowed", 2)]),
    ];

    /// <summary>The Trickster notables that were weakened after 3.25, as in 3.25. Spellbreaker is left out on purpose, and
    /// Heartstopper because its change was a buff (40% to 50% less damage taken).</summary>
    static readonly (string Node, (string Stat, int Value)[] Stats)[] Trickster =
    [
        // Polymath: 3% more Damage per different Mastery (3.26: 2%).
        ("AscendancyTrickster4",
            [("trickster_damage_+%_final_per_different_mastery", 3), ("recover_%_life_on_kill_per_different_mastery", 1),
             ("recover_%_mana_on_kill_per_different_mastery", 1), ("recover_%_es_on_kill_per_different_mastery", 1)]),
        // Escape Artist: +5 Evasion per 1 helmet Energy Shield, +1 Energy Shield per 6 body armour Evasion (3.26: 4 and 8).
        ("AscendancyTrickster8",
            [("evasion_rating_+_per_1_helmet_energy_shield", 5), ("maximum_energy_shield_+_per_X_body_armour_evasion_rating", 6)]),
        // Soul Drinker: 20% increased Attack and Cast Speed while Leeching Energy Shield (3.27: gone).
        ("AscendancySpecialEldritch6",
            [("energy_shield_leech_from_any_damage_permyriad", 200), ("attack_and_cast_speed_+%_while_leeching_energy_shield", 20),
             ("energy_shield_leech_does_not_stop_on_full_energy_shield", 1)]),
    ];

    /// <summary>One Step Ahead: action speed at least 108% of base (3.27: 90%). The game's data has no 108% stat left, so the
    /// server adds <see cref="ActionSpeedFloorStat"/> (the floor over 100%) to the node's own "at least 90%", which keeps
    /// lifting a Freeze; the client's text of the 90% stat is changed instead. Its other line, nearby enemies' action speed
    /// at most 90%, was a buff (3.25: 92%) and stays.</summary>
    public const string OneStepAhead = "AscendancyTrickster12", ActionSpeedStat = "action_speed_is_at_least_90%",
        ActionSpeedFloorStat = "action_speed_+%_minimum_value_from_rakiatas_leadership";
    public const int ActionSpeedFloor = 8;

    /// <summary>A stat each nerfed node has today in the ordinary game. A node is only restored while it has it: Ruthless has the
    /// same nodes with stats of its own, which stay.</summary>
    public static readonly IReadOnlyDictionary<string, (string Stat, int Value)> Today = new Dictionary<string, (string, int)>(StringComparer.Ordinal)
    {
        ["AscendancyElementalist9"] = ("base_number_of_golems_allowed", 2),
        ["AscendancyTrickster4"] = ("trickster_damage_+%_final_per_different_mastery", 2),
        ["AscendancyTrickster8"] = ("evasion_rating_+_per_1_helmet_energy_shield", 4),
        ["AscendancySpecialEldritch6"] = ("energy_shield_leech_from_any_damage_permyriad", 200),
        [OneStepAhead] = (ActionSpeedStat, 1),
    };

    /// <summary>The restored nodes' whole stat lists by PassiveSkills Id. One Step Ahead's is the server's only.</summary>
    public static Dictionary<string, (string Stat, int Value)[]> Nodes(bool golems, bool trickster, bool server)
    {
        var nodes = new Dictionary<string, (string Stat, int Value)[]>(StringComparer.Ordinal);
        if (golems) foreach (var (node, stats) in Golems) nodes[node] = stats;
        if (trickster) foreach (var (node, stats) in Trickster) nodes[node] = stats;
        if (trickster && server) nodes[OneStepAhead] = [(ActionSpeedStat, 1), (ActionSpeedFloorStat, ActionSpeedFloor)];
        return nodes;
    }

    /// <summary>Summon Sentinel of Radiance before 3.24: it burns for 30% of its maximum Life per second in 4.5 metres, not
    /// 20% in 4. Only the ordinary skill; Ruthless has its own.</summary>
    public const string SentinelEffect = "SummonSentinelOfRadiance",
        SentinelRadiusStat = "radiant_sentinel_minion_burning_effect_radius",
        SentinelBurnStat = "radiant_sentinel_minion_fire_%_of_life_to_deal_nearby_per_minute";
    public const int SentinelRadius = 45, SentinelBurn = 1800, NerfedSentinelRadius = 40, NerfedSentinelBurn = 1200;

    /// <summary>Berek's Respite's ignite explosion, the Foulborn modifier 3.28 retired: with it the ring can carry both.</summary>
    public const string BereksIgniteMod = "MutatedUniqueRing20IgnitedEnemiesExplode";
}
