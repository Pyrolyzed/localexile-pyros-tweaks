// Pyro's Tweaks: Pyrolyzed's LocalExile tweaks in one mod. Each feature is a group in settings.json with its own
// "enabled" switch; this class reads the settings and starts the features that are on. Saving a setting (Waypoint, or
// /xp_mult) reloads the mod, and the new load starts them again with the new values.
//
// Several features need hooks that come with the core patches in core-patch/ (see the README). The client half
// (Client/) shows their changes in the client, with tables it builds from the client's own (served from
// Client/Mods/pyrostweaks/files/; this class serves or removes them as the settings change, before the client starts).
using PyrosTweaksShared;

public sealed record Toggle(bool Enabled = false);

public sealed record PyrosTweaksSettings(
    Toggle AutoLevelGems,
    Toggle CosmeticTiers,
    ExperienceMultiplierSettings Experience,
    Toggle FoulbornAffinity,
    Toggle GambleCharacterLevel,
    GoldPickupSettings GoldPickup,
    Genesis327Settings GenesisTree,
    Toggle HidePhasingVisual,
    Toggle IgnoreAttributeRequirements,
    PackScalingSettings PackScaling,
    PassiveMultiplierSettings PassiveMultiplier,
    RetaliationCooldownSettings RetaliationCooldown,
    RollBiasSettings RollBias,
    StashLimitsSettings StashLimits);

/// <summary>A feature of the mod: started by <see cref="PyrosTweaksMod"/> while its group's "enabled" is on, disposed
/// when the mod unloads (a reload, a settings change, /mod_disable). GameEvents subscriptions under the mod's id are
/// released by the host; Dispose puts back what else the feature changed (static hooks).</summary>
public interface ITweak : IDisposable
{
    void Load(IModContext mod, PyrosTweaksSettings settings);
}

public sealed class PyrosTweaksMod : IMod, IDisposable
{
    readonly List<ITweak> _running = [];

    public void Load(IModContext mod)
    {
        var settings = mod.Settings<PyrosTweaksSettings>();

        Start(mod, settings, "Auto-Level Gems", settings.AutoLevelGems.Enabled, new AutoLevelGemsTweak());
        Start(mod, settings, "Cosmetic Tiers", settings.CosmeticTiers.Enabled, new CosmeticTiersTweak());
        Start(mod, settings, "Experience Multiplier", settings.Experience.Enabled, new ExperienceMultiplierTweak());
        Start(mod, settings, "Foulborn Affinity", settings.FoulbornAffinity.Enabled, new FoulbornAffinityTweak());
        Start(mod, settings, "Gamble Prices by Character Level", settings.GambleCharacterLevel.Enabled, new GambleCharacterLevelTweak());
        Start(mod, settings, "Gold Pickup Radius", settings.GoldPickup.Enabled, new GoldPickupRadiusTweak());
        Start(mod, settings, "Genesis Tree 3.27", settings.GenesisTree.Enabled, new Genesis327Tweak());
        Start(mod, settings, "Ignore Attribute Requirements", settings.IgnoreAttributeRequirements.Enabled, new IgnoreAttributeRequirementsTweak());
        Start(mod, settings, "Pack Scaling", settings.PackScaling.Enabled, new PackScalingTweak());
        Start(mod, settings, "Retaliation Cooldown", settings.RetaliationCooldown.Enabled, new RetaliationCooldownTweak());
        Start(mod, settings, "Roll Bias", settings.RollBias.Enabled, new RollBiasTweak());
        Start(mod, settings, "Stash Limits", settings.StashLimits.Enabled, new StashLimitsTweak());
        // Passive Multiplier also runs while off: it takes its masteries' tooltip table back out of the client.
        Start(mod, settings, "Passive Multiplier", true, new PassiveMultiplierTweak());

        SyncClientTables(mod, settings);
    }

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
            bool Wanted(string feature) => feature switch
            {
                PyrosTweaks.CosmeticTiers => s.CosmeticTiers.Enabled,
                PyrosTweaks.FoulbornAffinity => s.FoulbornAffinity.Enabled,
                PyrosTweaks.GenesisTree => s.GenesisTree.Enabled && s.GenesisTree.RevertNodes,
                PyrosTweaks.HidePhasingVisual => s.HidePhasingVisual.Enabled,
                _ => false,
            };
            foreach (string line in PyrosTweaks.SyncClientTables(PyrosTweaks.BuiltDir(clientMod), clientMod, Wanted))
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
