// Pyro's Tweaks, Gold Pickup Radius: multiplies how far from the player gold on the ground is picked up by itself.
//
// The game's radius is LocalExile's gold_auto_loot_radius system setting (20 cells, 2 m). GameHooks.GoldAutoLootRadius
// comes with core-patch/gold-auto-loot-radius-hook.patch; the server caps the result at 1000 cells (100 m).
public sealed record GoldPickupSettings(bool Enabled, double RadiusMultiplier);

public sealed class GoldPickupRadiusTweak : ITweak
{
    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        double multiplier = Math.Max(0, settings.GoldPickup.RadiusMultiplier);
        if (multiplier == 1)
        {
            mod.Log("Gold Pickup Radius: x1 leaves the radius as it is.");
            return;
        }
        GameHooks.GoldAutoLootRadius.Add(mod.Manifest.Id, (player, radius) => radius * multiplier);
        double radius = SystemSettings.Default.GoldAutoLootRadius;
        mod.Log($"Gold Pickup Radius: x{multiplier:0.##} ({radius:0.#} cells -> {Math.Min(radius * multiplier, 1000):0.#}).");
    }

    public void Dispose() { }
}
