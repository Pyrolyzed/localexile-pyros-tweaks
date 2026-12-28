// Pyro's Tweaks Core Patch: the features that need LocalExile's core patches in core-patch/, added to the ones of
// mods/pyrostweaks. build.ps1 puts both folders together; this one alone is not a mod.
public sealed partial record PyrosTweaksSettings
{
    public GamblingSettings Gambling { get; init; } = new(false, 1, 1, 1, 0, 0, 0);
    public Toggle GemPicker { get; init; } = new();
    public HivebloodSettings Hiveblood { get; init; } = new(false, 1, 1);
    public JewelRadiusSettings JewelRadius { get; init; } = new(false, 800, 1200, 1500);
    public KingsmarchMappingSettings KingsmarchMapping { get; init; } = new(false, 1, 1, 1, 1, 1);
    public ModifierBiasSettings ModifierBias { get; init; } = new(false, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public MonsterMultipliersSettings MonsterMultipliers { get; init; } = new(false, 1, 1, 1, 1, 1, 1);
    public ScarabPowerSettings ScarabPower { get; init; } = new(false, 1);
    public SocketBiasSettings SocketBias { get; init; } = new(false, 0, 0, 0, 0, 0, 0);
}

public sealed partial class PyrosTweaksMod
{
    partial void StartCorePatchFeatures(IModContext mod, PyrosTweaksSettings settings)
    {
        Start(mod, settings, "Gambling and Modifier Bias", settings.Gambling.Enabled || settings.ModifierBias.Enabled, new ItemRollBiasTweak());
        Start(mod, settings, "Gem Picker", settings.GemPicker.Enabled, new GemPickerTweak());
        Start(mod, settings, "Hiveblood", settings.Hiveblood.Enabled, new HivebloodTweak());
        Start(mod, settings, "Jewel Radius", settings.JewelRadius.Enabled, new JewelRadiusTweak());
        Start(mod, settings, "Kingsmarch Mapping", settings.KingsmarchMapping.Enabled, new KingsmarchMappingTweak());
        Start(mod, settings, "Monster Multipliers", settings.MonsterMultipliers.Enabled, new MonsterMultipliersTweak());
        Start(mod, settings, "Scarab Power", settings.ScarabPower.Enabled, new ScarabPowerTweak());
        Start(mod, settings, "Socket Bias", settings.SocketBias.Enabled, new SocketBiasTweak());
    }
}
