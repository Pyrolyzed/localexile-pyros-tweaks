// Pyro's Tweaks Core Patch: the features that need LocalExile's core patches in core-patch/, added to the ones of
// mods/pyrostweaks. build.ps1 puts both folders together; this one alone is not a mod.
public sealed partial record PyrosTweaksSettings
{
    public HivebloodSettings Hiveblood { get; init; } = new(false, 1, 1);
    public MonsterMultipliersSettings MonsterMultipliers { get; init; } = new(false, 1, 1, 1, 1, 1, 1);
    public ScarabPowerSettings ScarabPower { get; init; } = new(false, 1);
}

public sealed partial class PyrosTweaksMod
{
    partial void StartCorePatchFeatures(IModContext mod, PyrosTweaksSettings settings)
    {
        Start(mod, settings, "Hiveblood", settings.Hiveblood.Enabled, new HivebloodTweak());
        Start(mod, settings, "Monster Multipliers", settings.MonsterMultipliers.Enabled, new MonsterMultipliersTweak());
        Start(mod, settings, "Scarab Power", settings.ScarabPower.Enabled, new ScarabPowerTweak());
    }
}
