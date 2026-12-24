// Pyro's Tweaks: Pyrolyzed's LocalExile tweaks in one mod. Each feature is a group in settings.json with its own
// "enabled" switch; this class reads the settings and starts the features that are on. Saving a setting (Waypoint, or
// /xp_mult) reloads the mod, and the new load starts them again with the new values.
//
// The Core Patch variant (mods/pyrostweaks-core-patch) adds the features that need the patches in core-patch/. The client half
// (Client/) shows their changes in the client, with tables it builds from the client's own (served from
// Client/Mods/pyrostweaks/files/; this class serves or removes them as the settings change, before the client starts).
using PyrosTweaksShared;

public sealed record Toggle(bool Enabled = false);

public sealed partial record PyrosTweaksSettings(
    string Language,
    Toggle AutoLevelGems,
    ChainProliferationSettings ChainProliferation,
    Toggle CosmeticTiers,
    ExperienceMultiplierSettings Experience,
    FireballReturnExplosionSettings FireballReturnExplosion,
    Toggle FoulbornAffinity,
    Toggle GambleCharacterLevel,
    GoldPickupSettings GoldPickup,
    Genesis327Settings GenesisTree,
    Toggle HidePhasingVisual,
    Toggle IgnoreAttributeRequirements,
    Toggle IgnoreLevelRequirements,
    ItemQuantityRaritySettings ItemQuantityRarity,
    KingsmarchShippingSettings KingsmarchShipping,
    LeagueLevelGateSettings LeagueLevelGate,
    MapRevealSettings MapReveal,
    MoreLootSettings MoreLoot,
    PackScalingSettings PackScaling,
    PassiveMultiplierSettings PassiveMultiplier,
    RarityTiersSettings RarityTiers,
    RestoredNerfsSettings RestoredNerfs,
    RetaliationCooldownSettings RetaliationCooldown,
    RollBiasSettings RollBias,
    ShotgunningSettings Shotgunning,
    StashLimitsSettings StashLimits,
    TriggerCooldownsSettings TriggerCooldowns,
    VoicesPassivesSettings VoicesPassives);

/// <summary>A feature of the mod: started by <see cref="PyrosTweaksMod"/> while its group's "enabled" is on, disposed
/// when the mod unloads (a reload, a settings change, /mod_disable). GameEvents subscriptions under the mod's id are
/// released by the host; Dispose puts back what else the feature changed (static hooks).</summary>
public interface ITweak : IDisposable
{
    void Load(IModContext mod, PyrosTweaksSettings settings);
}

public sealed partial class PyrosTweaksMod : IMod, IDisposable
{
    readonly List<ITweak> _running = [];

    public void Load(IModContext mod)
    {
        var settings = mod.Settings<PyrosTweaksSettings>();
        ApplyLanguage(mod, settings.Language == Texts.SimplifiedChinese);

        Start(mod, settings, "Auto-Level Gems", settings.AutoLevelGems.Enabled, new AutoLevelGemsTweak());
        Start(mod, settings, "Chain Proliferation", settings.ChainProliferation.Enabled, new ChainProliferationTweak());
        Start(mod, settings, "Cosmetic Tiers", settings.CosmeticTiers.Enabled, new CosmeticTiersTweak());
        Start(mod, settings, "Experience Multiplier", settings.Experience.Enabled, new ExperienceMultiplierTweak());
        Start(mod, settings, "Fireball Return Explosion", settings.FireballReturnExplosion.Enabled, new FireballReturnExplosionTweak());
        Start(mod, settings, "Foulborn Affinity", settings.FoulbornAffinity.Enabled, new FoulbornAffinityTweak());
        Start(mod, settings, "Gamble Prices by Character Level", settings.GambleCharacterLevel.Enabled, new GambleCharacterLevelTweak());
        Start(mod, settings, "Gold Pickup Radius", settings.GoldPickup.Enabled, new GoldPickupRadiusTweak());
        Start(mod, settings, "Genesis Tree 3.27", settings.GenesisTree.Enabled, new Genesis327Tweak());
        Start(mod, settings, "Ignore Attribute Requirements", settings.IgnoreAttributeRequirements.Enabled, new IgnoreAttributeRequirementsTweak());
        Start(mod, settings, "Ignore Level Requirements", settings.IgnoreLevelRequirements.Enabled, new IgnoreLevelRequirementsTweak());
        Start(mod, settings, "Item Quantity and Rarity", settings.ItemQuantityRarity.Enabled, new ItemQuantityRarityTweak());
        Start(mod, settings, "Kingsmarch Shipping", settings.KingsmarchShipping.Enabled, new KingsmarchShippingTweak());
        Start(mod, settings, "League Level Gate", settings.LeagueLevelGate.Enabled, new LeagueLevelGateTweak());
        Start(mod, settings, "Map Reveal Radius", settings.MapReveal.Enabled, new MapRevealTweak());
        Start(mod, settings, "More Loot", settings.MoreLoot.Enabled, new MoreLootTweak());
        Start(mod, settings, "Pack Scaling", settings.PackScaling.Enabled, new PackScalingTweak());
        Start(mod, settings, "3.30 Rarity", settings.RarityTiers.Enabled, new RarityTiersTweak());
        Start(mod, settings, "Restored Nerfs", settings.RestoredNerfs.Enabled, new RestoredNerfsTweak());
        Start(mod, settings, "Retaliation Cooldown", settings.RetaliationCooldown.Enabled, new RetaliationCooldownTweak());
        Start(mod, settings, "Roll Bias", settings.RollBias.Enabled, new RollBiasTweak());
        Start(mod, settings, "Shotgunning", settings.Shotgunning.Enabled, new ShotgunningTweak());
        Start(mod, settings, "Stash Limits", settings.StashLimits.Enabled, new StashLimitsTweak());
        Start(mod, settings, "Trigger Cooldowns", settings.TriggerCooldowns.Enabled, new TriggerCooldownsTweak());
        Start(mod, settings, "Voices Passives", settings.VoicesPassives.Enabled, new VoicesPassivesTweak());
        StartCorePatchFeatures(mod, settings);
        // Passive Multiplier comes last: it multiplies what Genesis Tree and Restored Nerfs give their nodes. It also runs while off: it takes its masteries' tooltip table back out of the client.
        Start(mod, settings, "Passive Multiplier", true, new PassiveMultiplierTweak());

        SyncClientTables(mod, settings);
    }

    /// <summary>The features only the Core Patch variant has; nothing here.</summary>
    partial void StartCorePatchFeatures(IModContext mod, PyrosTweaksSettings settings);

    void Start(IModContext mod, PyrosTweaksSettings settings, string name, bool enabled, ITweak tweak)
    {
        if (!enabled)
        {
            mod.Log($"{name}: off.");
            return;
        }
        try
        {
            tweak.Load(mod, settings);
            _running.Add(tweak);
        }
        catch (Exception ex)
        {
            // One feature that cannot start (a missing core patch, a client table it cannot read) leaves the others running.
            mod.Log($"{name}: could not start, so it is off ({ex.GetType().Name}: {ex.Message}).");
            try { tweak.Dispose(); } catch (Exception) { }
        }
    }

    /// <summary>The language of what the mod says in the game, and of its settings, whose texts Waypoint reads from settings.json:
    /// that file is one of the two beside it (settings.en.json, settings.zh-Hans.json; build.ps1 makes them alike but for the
    /// texts). Putting the other one in its place reloads the mod once more. It also puts right the texts an update of the mod
    /// leaves as they were.</summary>
    static void ApplyLanguage(IModContext mod, bool chinese)
    {
        Texts.Chinese = chinese;
        try
        {
            string wanted = Path.Combine(mod.Folder, $"settings.{(chinese ? Texts.SimplifiedChinese : Texts.English)}.json"), shown = Path.Combine(mod.Folder, "settings.json");
            if (!File.Exists(wanted)) return;
            byte[] texts = File.ReadAllBytes(wanted);
            if (File.Exists(shown) && File.ReadAllBytes(shown).AsSpan().SequenceEqual(texts)) return;
            File.WriteAllBytes(shown + ".tmp", texts);
            File.Move(shown + ".tmp", shown, overwrite: true);
            mod.Log($"Language: the settings are in {(chinese ? "Simplified Chinese" : "English")} now; open them anew in Waypoint to see it.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            mod.Log($"Language: the settings' texts could not be changed ({ex.Message}).");
        }
    }

    /// <summary>The client tables: served while their feature is on (Genesis Tree's only with its 3.27 node values on),
    /// taken out while it is off. The client reads them when it starts.</summary>
    static void SyncClientTables(IModContext mod, PyrosTweaksSettings s)
    {
        try
        {
            string root = Path.GetFullPath(Path.Combine(mod.Folder, "..", "..", ".."));
            string clientMod = PyrosTweaks.ClientModDir(root);
            if (!Directory.Exists(clientMod))
            {
                mod.Log($"Client tables: no {clientMod} (install the mod with Waypoint), so the client shows no changes.");
                return;
            }
            // The same files the client half reads its settings from, so both see the same passive fingerprint and radii.
            var file = PyrosTweaksSettingsFile.Read(root);
            bool Wanted(string feature) => feature switch
            {
                PyrosTweaks.CosmeticTiers => s.CosmeticTiers.Enabled,
                PyrosTweaks.FoulbornAffinity => s.FoulbornAffinity.Enabled,
                PyrosTweaks.GenesisTree => s.GenesisTree.Enabled && s.GenesisTree.RevertNodes,
                PyrosTweaks.HidePhasingVisual => s.HidePhasingVisual.Enabled,
                PyrosTweaks.RestoredNerfs => s.RestoredNerfs.Enabled && s.RestoredNerfs.SentinelOfRadiance,
                PyrosTweaks.JewelRadius => file.Enabled(PyrosTweaks.JewelRadius),
                _ => false,
            };
            string fingerprint = file.PassiveFingerprint();
            if (file.Enabled(PyrosTweaks.JewelRadius) && PyrosTweaks.UpdateJewelRadii(PyrosTweaks.BuiltDir(clientMod), file))
                mod.Log("Client tables: Jewel Radius' sizes updated.");
            foreach (string line in PyrosTweaks.SyncClientTables(PyrosTweaks.BuiltDir(clientMod), clientMod, Wanted, fingerprint))
                mod.Log($"Client tables: {line}.");
        }
        catch (Exception ex)
        {
            mod.Log($"Client tables: could not update them ({ex.Message}).");
        }
    }

    public void Dispose()
    {
        foreach (var tweak in _running)
            try { tweak.Dispose(); } catch (Exception) { }
        _running.Clear();
    }
}
