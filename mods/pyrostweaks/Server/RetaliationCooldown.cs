// Pyro's Tweaks, Retaliation Cooldown: multiplies the cooldown of Retaliation skills (Riposte, Vengeance, Reckoning,
// Eviscerate's waves...): 0 is no cooldown, 1 the game's, 5 five times as long.
//
// The game has a stat for exactly this scope: support_expert_retaliation_cooldown_speed_+%_final, Expert Retaliation's
// "more Cooldown Recovery Rate" for Retaliation skills only (Cooldowns.CooldownPlan). GameEvents.Stats gives it to every
// character, so the client, which reads the same stat, shows the same cooldown. A cooldown times m is a recovery rate
// times 1/m: (1/m - 1) x 100 (-80 for 5x, +100 for 0.5x); 0 gets a rate no cooldown survives. It adds to the stat a
// real Expert Retaliation gives. Retaliation skills still need their use window (a block, a hit taken...).
public sealed record RetaliationCooldownSettings(bool Enabled, double CooldownMultiplier);

public sealed class RetaliationCooldownTweak : ITweak
{
    /// <summary>"More recovery rate" for a 0 multiplier: 10,000 times as fast, so a 4 s cooldown is 0.4 ms.</summary>
    const int NoCooldown = 1_000_000;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        double multiplier = Math.Clamp(settings.RetaliationCooldown.CooldownMultiplier, 0, 5);
        int more = RecoveryMorePct(multiplier);
        if (more == 0)
        {
            mod.Log("Retaliation Cooldown: x1, the game's cooldowns.");
            return;
        }
        GameEvents.Stats.Add(mod.Manifest.Id, sheet => sheet.Add(Stat.SupportExpertRetaliationCooldownSpeedPlusPctFinal, more));
        mod.Log($"Retaliation Cooldown: Retaliation skills' cooldowns x{multiplier:0.##} ({more:+#;-#}% more recovery rate). " +
            "Re-enter an area to see it.");
    }

    /// <summary>The "more cooldown recovery rate" that makes a cooldown <paramref name="multiplier"/> times as long.</summary>
    public static int RecoveryMorePct(double multiplier) =>
        multiplier <= 0.0001 ? NoCooldown : (int)Math.Round((1 / multiplier - 1) * 100);

    public void Dispose() { }
}
