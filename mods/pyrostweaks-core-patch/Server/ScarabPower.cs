// Pyro's Tweaks, Scarab Power: multiplies the amounts and chances of the scarabs used with a map ("2 additional Abysses",
// "50% chance", "100% increased"). What a scarab only switches on (a league, a boss, "Sulphite is found as...") has no
// amount and stays as it is. The amounts that make a scarab's content harder grow too.
//
// MapRunCatalog.ScarabStatHook (core-patch/monster-scarab-hiveblood-hooks.patch) scales each scarab's stats as the map
// opens, so a scarab used several times is scaled each time.
public sealed record ScarabPowerSettings(bool Enabled, double Multiplier);

public sealed class ScarabPowerTweak : ITweak
{
    /// <summary>The scarabs' stats that hold an amount or a chance. A stat not listed is a switch or an id.</summary>
    public static readonly string[] Amounts =
    [
        "chance_to_not_consume_other_scarabs_%", "map_%_chance_to_not_consume_portal_on_entry",
        "map_25%_chance_for_rare_monsters_to_be_possessed_up_to_x_times", "map_X_magic_packs_drop_cards_from_area",
        "map_abyss_chasm_monster_quantity_+%", "map_abyss_monster_spawn_amount_+%", "map_additional_red_beasts",
        "map_additional_red_beast_family_caverns", "map_additional_red_beast_family_deep",
        "map_additional_red_beast_family_sands", "map_additional_red_beast_family_wilds",
        "map_affliction_%_chance_additional_reward_on_affliction_unique_monster_killed",
        "map_affliction_encounter_monster_depth_+%", "map_affliction_encounter_reward_types_+", "map_affliction_reward_kills_+%",
        "map_all_village_packs_magic_and_allow_rare_chance_%", "map_allflame_weight_effectiveness_%",
        "map_atlas_boss_pack_replacement_chance_%",
        "map_betrayal_interrogated_targets_%_chance_to_not_lose_rank_on_release", "map_betrayal_secondary_target_amount_+%",
        "map_beyond_boss_spawn_chance_+%", "map_beyond_boss_tainted_currency_quantity_+%", "map_beyond_portal_search_radius_+%",
        "map_blight_boss_life_+%", "map_blight_chest_%_chance_for_additional_drop",
        "map_blight_chest_close_after_opening_chance_%", "map_blight_lane_additional_chests", "map_blight_up_to_X_additional_bosses",
        "map_boss_damage_+%_per_divination_card", "map_boss_drops_X_additional_unique_maps", "map_boss_tankiness_+%_per_divination_card",
        "map_breach_chests_drop_double_splinters_chance_%", "map_breach_monster_count_and_speed_+%_per_breach_opened",
        "map_breaches_num_additional_large_chests_to_spawn", "map_chance_for_area_%_to_contain_harvest",
        "map_contains_X_additional_atlas_packs", "map_contains_X_additional_div_card_packs",
        "map_contains_X_additional_incursion_packs", "map_contains_X_additional_village_ores",
        "map_contains_additional_unstable_breaches", "map_contains_x_additional_exceptional_rogue_exiles",
        "map_contains_x_additional_packs_on_their_own_team", "map_contains_x_additional_packs_with_mirrored_rare_monsters",
        "map_duplicate_captured_beasts_chance_%", "map_elder_influence_pack_size_+%", "map_elder_rare_chance_+%",
        "map_essence_releasing_imprisoned_monsters_grants_random_essence_to_other_imprisoned_monsters_chance_%",
        "map_essences_are_1_tier_higher_chance_%", "map_exile_accompanied_by_wild_mercenary_chance_%",
        "map_expedition_%_chance_logbooks_drop_with_four_implicits", "map_expedition_elite_marker_count_+%",
        "map_expedition_encounter_additional_chance_%", "map_expedition_explosion_radius_+%", "map_expedition_explosives_+%",
        "map_expedition_x_extra_relic_prefixes", "map_expedition_x_extra_relic_suffixes", "map_extra_monoliths",
        "map_harbinger_currency_shards_duplicate_chance", "map_harbingers_%_chance_to_be_replaced_as_atlas_boss",
        "map_harvest_monster_life_+%_final_from_sextant", "map_incursion_all_monster_packs_magic_and_allow_rare_chance_%",
        "map_incursion_pack_size_+%", "map_influence_pack_size_+%", "map_leaguestone_additional_shrines",
        "map_legion_%_chance_chests_break_out_spread_rewards", "map_legion_additional_number_of_sergeants",
        "map_legion_league_extra_spawns", "map_legion_multiple_breakout", "map_magic_monster_num_additional_modifiers",
        "map_magic_pack_size_+%", "map_map_item_drop_chance_+%", "map_map_item_drop_chance_+%_per_map_mod",
        "map_maps_drop_with_affliction_enchantments_chance_%", "map_monsters_can_be_empowered_by_x_wildwood_wisps",
        "map_num_extra_abysses", "map_num_extra_apparition_shrines", "map_num_extra_blights_", "map_num_extra_evolving_shrines",
        "map_num_extra_harbingers", "map_num_extra_strongboxes", "map_number_of_additional_mods", "map_number_of_magic_packs_+%",
        "map_owner_sulphite_gained_+%", "map_pantheon_daemon_damage_+%", "map_prefix_modifier_effect_+%",
        "map_putrid_monster_%_chance_to_drop_stack_deck", "map_rare_beyond_monster_gives_mods_to_killer_chance_%",
        "map_rare_monster_num_additional_modifiers", "map_rare_monsters_pantheon_touched_num",
        "map_rare_monsters_spawn_X_beyond_portals", "map_ritual_additional_reward_rerolls", "map_ritual_number_of_free_rerolls",
        "map_ritual_reward_count_+%", "map_ritual_x_additional_itemised_corpses_encountered", "map_rogue_exile_gigantify_chance_%",
        "map_rogue_exiles_are_doubled_chance_%", "map_shaper_influence_pack_size_+%", "map_shaper_rare_chance_+%",
        "map_spawn_extra_exiles", "map_spawn_extra_torment_spirits", "map_strongbox_close_after_opening_chance_%",
        "map_strongbox_mod_effect_+%", "map_strongbox_rare_boxes_weighting_multiplier", "map_suffix_modifier_effect_+%",
        "map_tormented_spirit_release_and_dig_%_chance", "map_tormented_spirit_release_chance",
        "map_ultimatum_monster_experience_+%", "map_ultimatum_reward_tiers_+", "map_unique_item_drop_chance_+%",
        "map_unique_monster_X_additional_mods", "map_unique_monster_X_special_rewards", "map_unique_monster_damage_+%_per_pack_size",
        "map_unique_monster_difficulty_tankiness_+%", "map_unique_monster_item_quantity_+%_permyriad_per_pack_size",
        "map_unique_monster_item_rarity_+%_permyriad_per_pack_size", "map_unique_monster_tankiness_+%_per_pack_size",
        "map_unique_monsters_spawn_X_beyond_portals", "map_upgrade_X_packs_to_magic",
        "map_wild_mercenary_reward_and_difficulty_per_wild_mercenary",
    ];

    Func<string, uint, int, int>? _hook;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        double multiplier = Math.Clamp(settings.ScarabPower.Multiplier, 0, 10);
        if (multiplier == 1)
        {
            mod.Log("Scarab Power: the multiplier is 1, the game's scarabs.");
            return;
        }
        var amounts = Amounts.Select(name => Stat.Of(name)).ToHashSet();
        MapRunCatalog.ScarabStatHook = _hook = (_, stat, value) => amounts.Contains(stat) ? Scale(value, multiplier) : value;
        mod.Log($"Scarab Power: amounts and chances x{multiplier:0.##}. Maps opened from now on have it.");
    }

    /// <summary>Rounded (half up), and at least 1 unless the multiplier is 0.</summary>
    static int Scale(int value, double multiplier) => value <= 0 ? value : multiplier == 0 ? 0
        : (int)Math.Clamp(Math.Round(value * multiplier, MidpointRounding.AwayFromZero), 1, int.MaxValue);

    public void Dispose()
    {
        if (_hook is not null && MapRunCatalog.ScarabStatHook == _hook) MapRunCatalog.ScarabStatHook = null;
    }
}
