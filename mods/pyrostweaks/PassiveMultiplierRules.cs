// Pyro's Tweaks, Passive Multiplier: the rules both halves share. The server compiles this file with its scripts; the client half links it
// in (Client/PassiveMultiplier.Client.csproj), so the tree's tooltips and the stats the server applies never disagree.
namespace PassiveMultiplierShared;

public static class PassiveMultiplierRules
{
    /// <summary>The settings' keys in the passiveMultiplier group of settings.json and data/mods/pyrostweaks.json.</summary>
    public const string PassiveTreeKey = "passiveTreeMultiplier", AtlasTreeKey = "atlasTreeMultiplier",
        AscendancyKey = "ascendancyMultiplier", DownsideKey = "downsideMultiplier", MasteryKey = "masteryMultiplier",
        GenesisTreeKey = "genesisTreeMultiplier";

    /// <summary>The ascendancy and mastery settings' default: unchanged.</summary>
    public const double DefaultAscendancyMultiplier = 1, DefaultMasteryMultiplier = 1;

    public const double DefaultMultiplier = 1, MinMultiplier = 0, MaxMultiplier = 100;

    /// <summary>The Stats.dat semantics of an on/off stat ("Cannot be Frozen", "map has 4 Rituals"): never scaled.</summary>
    public const int FlagSemantics = 4;

    /// <summary>A setting's multiplier, clamped and kept to two decimals (as Waypoint's step is 0.01).</summary>
    public static decimal Multiplier(double setting) =>
        double.IsFinite(setting) ? Math.Round((decimal)Math.Clamp(setting, MinMultiplier, MaxMultiplier), 2) : 1m;

    /// <summary>Whether a stat is multiplied: one the game itself lets "increased effect" scale (Stats.dat IsScalable) that
    /// is not an on/off flag.</summary>
    public static bool Scales(bool isScalable, int semantics) => isScalable && semantics != FlagSemantics;

    /// <summary>The downside setting's default: a node's drawbacks keep the game's values.</summary>
    public const double DefaultDownsideMultiplier = 1;

    /// <summary>Node stats for which less is better, by the sign item mods give them (prefixes and suffixes are always
    /// buffs) in PoE 3.29's Mods table: a positive value on a node is the drawback. Curse duration is left out (its
    /// negative item mods are drawbacks on an otherwise good mod).</summary>
    static readonly HashSet<string> NegativeIsGood = new(StringComparer.Ordinal)
    {
        "base_damage_taken_+%", "base_physical_damage_over_time_taken_+%", "chaos_damage_taken_over_time_+%",
        "exposure_effect_+%", "exposure_you_inflict_has_minimum_resistance_%",
        "fire_exposure_you_inflict_applies_extra_fire_resistance_+%",
        "chill_effectiveness_on_self_+%", "curse_effect_on_self_+%", "enemies_you_blind_have_critical_strike_chance_+%",
        "enemy_life_regeneration_rate_+%_for_4_seconds_on_hit", "exposure_you_inflict_applies_extra_%_to_affected_resistance",
        "flask_charges_used_+%", "global_item_attribute_requirements_+%", "non_damaging_ailment_effect_+%_on_self_while_you_have_arcane_surge",
        "physical_damage_taken_+", "rage_decay_speed_+%", "self_bleed_duration_+%", "self_poison_duration_+%",
        "shocked_chilled_effect_on_self_+%", "shocked_effect_on_self_+%", "wither_expire_speed_+%",
    };

    /// <summary>Node stats that some node gives a negative value, for which more is better by the same item mods: that
    /// negative value is the drawback (Mistress of Sacrifice's "Your Offerings have 50% reduced Effect on you").</summary>
    static readonly HashSet<string> PositiveIsGood = new(StringComparer.Ordinal)
    {
        "additional_maximum_all_elemental_resistances_%", "base_mana_cost_-%", "base_movement_velocity_+%", "base_projectile_speed_+%",
        "base_resist_all_elements_%", "base_spell_damage_%_suppressed", "dexterity_+%", "elemental_damage_+%",
        "flask_life_recovery_rate_+%", "max_frenzy_charges", "maximum_life_+%", "self_offering_effect_+%",
        "warcry_cooldown_speed_+%",
    };

    /// <summary>Node stats whose either sign is what the node is for, never a drawback: skill effect duration, which the
    /// tree raises (Duration Mastery's "10% more") or lowers on purpose (Window of Opportunity's "15% reduced", the Duration
    /// Mastery's "10% less") for skills that are better shorter. Both signs take the passive multiplier.</summary>
    static readonly HashSet<string> EitherSignIsGood = new(StringComparer.Ordinal)
    {
        "skill_effect_duration_+%", "passive_mastery_more_skill_effect_duration_+%_final",
        "passive_mastery_less_skill_effect_duration_+%_final",
    };

    /// <summary>For a stat no item mod has: words in its id that mean less is better for the player (damage taken, effects
    /// on you, costs and reservation, decay and expiry, requirements, what enemies get or what you apply to them).</summary>
    static readonly string[] LowerIsBetter =
    [
        "taken", "on_self", "self_", "_cost", "reservation", "toxicity", "decay", "expire", "loss_rate", "requirement",
        "preventation", "enemy", "enemies", "apply",
    ];

    /// <summary>Whether a node's or mastery effect's stat value is a drawback for the player. The game data has no such
    /// mark, so the sign that is good comes from item mods (<see cref="NegativeIsGood"/>, <see cref="PositiveIsGood"/>).
    /// A stat named "…_-%" counts what it reduces, so a negative value is the drawback (Fire mastery's "50% increased Ignite
    /// Duration on you", base_self_ignite_duration_-% -50). For any other stat no item mod has, a positive value counts as
    /// a buff (nodes increase what they name) and a negative one as a drawback unless the stat is one where less is
    /// better (<see cref="LowerIsBetter"/>).</summary>
    public static bool IsDownside(string statId, int value)
    {
        if (value == 0 || EitherSignIsGood.Contains(statId)) return false;
        if (NegativeIsGood.Contains(statId)) return value > 0;
        if (PositiveIsGood.Contains(statId) || statId.EndsWith("_-%", StringComparison.Ordinal) || value > 0) return value < 0;
        return !LowerIsBetter.Any(w => statId.Contains(w, StringComparison.Ordinal));
    }

    /// <summary>Stats that replace a threshold the game otherwise sets (Life Mastery's "You count as on Low Life while at
    /// 55% of maximum Life or below", where the game's own is 50%): the game's value, and whether a higher one is better
    /// for the player. Only the difference from the game's value is multiplied, so at 2 Low Life is 60% (not 110%) and
    /// Full Life 80% (not 180%), kept within 0-100%.</summary>
    static readonly Dictionary<string, (int Default, bool HigherIsBetter)> Thresholds = new(StringComparer.Ordinal)
    {
        ["low_life_threshold_%_override"] = (50, true),
        ["full_life_threshold_%_override"] = (100, false),
    };

    /// <summary>Stats that count what one step costs or how long a wait is, so a stronger node has a smaller value: Escape
    /// Artist's "+1 to maximum Energy Shield per 8 Evasion Rating" and Liege of the Primordial's "Resummoned 4 seconds after
    /// being Killed". They are divided by the multiplier.</summary>
    static readonly HashSet<string> Steps = new(StringComparer.Ordinal)
    {
        "maximum_energy_shield_+_per_X_body_armour_evasion_rating", "revive_golems_if_killed_by_enemies_ms",
    };

    /// <summary>A Genesis Tree node's value. A "reduced chance" node is taken for its reduction, so every value takes the one
    /// multiplier, and a reduction stops at 100%, where the chance is gone.</summary>
    public static int ScaleGenesis(int value, decimal multiplier) =>
        value < 0 ? Math.Max(-100, Scale(value, multiplier)) : Scale(value, multiplier);

    /// <summary>A node or mastery effect stat's value: a drawback times <paramref name="downside"/>, anything else times
    /// <paramref name="multiplier"/>; for a threshold (<see cref="Thresholds"/>), its difference from the game's value.</summary>
    public static int Scale(string statId, int value, decimal multiplier, decimal downside)
    {
        if (Thresholds.TryGetValue(statId, out var threshold))
        {
            int delta = value - threshold.Default;
            bool better = threshold.HigherIsBetter ? delta > 0 : delta < 0;
            return Math.Clamp(threshold.Default + Scale(delta, better ? multiplier : downside), 0, 100);
        }
        if (value > 0 && Steps.Contains(statId))
            return multiplier > 0 ? (int)Math.Clamp(Math.Round(value / multiplier), 1, int.MaxValue) : 0;
        return Scale(value, IsDownside(statId, value) ? downside : multiplier);
    }

    /// <summary>Caps the game keeps in its code (the server's StatCaps names, the description's text) that grow with the
    /// ascendancy multiplier, as the stat they cap does: Corpse Pact's 200% attack and cast speed.</summary>
    public static readonly (string Name, int Cap)[] AscendancyCaps = [("attack_and_cast_speed_+%_per_corpse_consumed_recently", 200)];

    /// <summary>A stat value times the multiplier, truncated toward zero as the game truncates "increased effect".</summary>
    public static int Scale(int value, decimal multiplier) =>
        (int)Math.Clamp(Math.Truncate(value * multiplier), int.MinValue, int.MaxValue);

    /// <summary>Whether a character-tree <c>PassiveSkills</c> row is a small passive or notable this mod multiplies: not on
    /// the Atlas or Genesis trees, not a keystone, mastery, ascendancy node, jewel socket, class start or cluster proxy.
    /// Cluster jewel passives (expansion rows: their small passives' themes and their notables) are included.</summary>
    public static bool IsCharacterNode(string id, bool keystone, bool ascendancy, bool mastery, bool jewelSocket,
        bool classStart, bool proxy) =>
        !id.StartsWith("atlas_", StringComparison.Ordinal) && !keystone && !ascendancy && !mastery && !jewelSocket
        && !classStart && !proxy;

    /// <summary>Whether an Atlas <c>PassiveSkills</c> row (Id atlas_…) is a small passive or notable: not a keystone, a
    /// wormhole or a mastery icon.</summary>
    public static bool IsAtlasNode(string id, bool keystone, bool wormhole, bool justIcon) =>
        id.StartsWith("atlas_", StringComparison.Ordinal) && !keystone && !wormhole && !justIcon;
}
