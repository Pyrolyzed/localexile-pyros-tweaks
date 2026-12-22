// Pyro's Tweaks, Hiveblood: multiplies the Hiveblood each award gives and how much of it an account can hold (100,000).
//
// BreachHiveblood.GainHook and CapacityHook come with core-patch/monster-scarab-hiveblood-hooks.patch. The client draws
// its gauge against 100,000 whatever the cap. A cap below what is stored keeps it and adds nothing until some is spent.
using GameServer.Modules.Breach;

public sealed record HivebloodSettings(bool Enabled, double GainMultiplier, double CapMultiplier);

public sealed class HivebloodTweak : ITweak
{
    Func<Player, int, int>? _gain, _capacity;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        double gain = Math.Clamp(settings.Hiveblood.GainMultiplier, 0, 100);
        double cap = Math.Clamp(settings.Hiveblood.CapMultiplier, 0.1, 100);
        if (gain != 1) BreachHiveblood.GainHook = _gain = (_, amount) => Scale(amount, gain);
        if (cap != 1) BreachHiveblood.CapacityHook = _capacity = (_, amount) => Scale(amount, cap);
        mod.Log($"Hiveblood: gained x{gain:0.##}, cap x{cap:0.##}.");
    }

    /// <summary>Rounded, and at least 1 unless the multiplier is 0.</summary>
    static int Scale(int amount, double multiplier) => multiplier == 0 || amount <= 0 ? 0
        : (int)Math.Clamp(Math.Round(amount * multiplier), 1, int.MaxValue);

    public void Dispose()
    {
        if (_gain is not null && BreachHiveblood.GainHook == _gain) BreachHiveblood.GainHook = null;
        if (_capacity is not null && BreachHiveblood.CapacityHook == _capacity) BreachHiveblood.CapacityHook = null;
    }
}
