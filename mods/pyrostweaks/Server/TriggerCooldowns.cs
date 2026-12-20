// Pyro's Tweaks, Trigger Cooldowns: multiplies the cooldowns of triggered skills, one setting per trigger support gem
// and one for every item that triggers its socketed spells (Mjolner, Cospri's Malice, Poet's Pen, Svalinn...): 0 is
// (almost) no cooldown, 1 the game's, 5 five times as long.
//
// A trigger's cooldown is its support's GrantedEffectsPerLevel Cooldown (Cast On Critical Strike 150 ms, the uniques'
// 250 ms), which every trigger path reads through SkillCatalog.CooldownMs; SkillCatalog.CooldownHook (core patch
// skill-combat-hooks.patch) scales it by the support's Id. A triggered spell's own cooldown, when longer, still applies,
// as in the game. Cast While Channelling has an interval instead (cast_while_channelling_time_ms, 0.35 s), which
// GameHooks.SkillStats scales on the channelled skill. The client still shows the game's cooldowns in gem tooltips.
public sealed record TriggerCooldownsSettings(bool Enabled, double CastOnCriticalStrike, double CastWhileChannelling,
    double CastOnMeleeKill, double CastWhenDamageTaken, double CastWhenStunned, double CastOnWardBreak,
    double Spellslinger, double MarkOnHit, double ManaforgedArrows, double IntuitiveLink, double Autoexertion,
    double Snipe, double Items);

public sealed class TriggerCooldownsTweak : ITweak
{
    /// <summary>The item-granted trigger supports (no support gem has them), from GrantedEffectsPerLevel rows with a
    /// cooldown that no SkillGems row grants.</summary>
    public static readonly string[] ItemSupports =
    [
        "SupportCastOnLifeSpent", "SupportCastOnManaSpent", "SupportCastWhileChannelingBladeFlurryOrChargedDash",
        "SupportTriggerBowSkillOnBowAttack", "SupportTriggerElementalSpellOnBlock", "SupportTriggerFireSpellOnHit",
        "SupportTriggerSpellFromHelmet", "SupportTriggerSpellOnAttack", "SupportTriggerSpellOnBowAttack",
        "SupportTriggerSpellOnBowAttackFreezeHit", "SupportTriggerSpellOnKill", "SupportTriggerSpellOnSkillUse",
        "SupportTriggerSpellOnUnarmedMeleeCriticalHit", "SupportUniqueBowMinionSpellsCastOnKill",
        "SupportUniqueCastCurseOnCurse", "SupportUniqueCosprisMaliceColdSpellsCastOnMeleeCriticalStrike",
        "SupportUniqueMjolnerLightningSpellsCastOnHit", "SupportUniqueTriggerWarcryFromEnduranceChargeLost",
        "SupportUniqueVirulenceSpellsCastOnBlock", "UniqueWeaponTrigger",
    ];

    /// <summary>The shortest Cast While Channelling interval, in ms.</summary>
    const int MinimumChannelIntervalMs = 10;

    Func<string, int, int, int>? _hook;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.TriggerCooldowns;
        static double M(double value) => Math.Clamp(value, 0, 5);
        var multipliers = new Dictionary<string, double>(StringComparer.Ordinal)
        {
            ["SupportCastOnCritTriggered"] = M(s.CastOnCriticalStrike),
            ["SupportCastOnCritTriggeredPlus"] = M(s.CastOnCriticalStrike),
            ["SupportCastOnMeleeKillTriggered"] = M(s.CastOnMeleeKill),
            ["SupportCastWhenDamageTaken"] = M(s.CastWhenDamageTaken),
            ["SupportCastWhenStunned"] = M(s.CastWhenStunned),
            ["SupportCastOnWardBreak"] = M(s.CastOnWardBreak),
            ["SupportSpellslinger"] = M(s.Spellslinger),
            ["SupportMarkOnHit"] = M(s.MarkOnHit),
            ["SupportManaforgedArrows"] = M(s.ManaforgedArrows),
            ["SupportIntuitiveLink"] = M(s.IntuitiveLink),
            ["SupportAutoexertion"] = M(s.Autoexertion),
            ["ChannelledSnipeSupport"] = M(s.Snipe),
        };
        foreach (string id in ItemSupports) multipliers[id] = M(s.Items);
        foreach (var id in multipliers.Where(e => e.Value == 1).Select(e => e.Key).ToList()) multipliers.Remove(id);

        if (multipliers.Count > 0)
        {
            SkillCatalog.CooldownHook = _hook = (id, _, ms) =>
                multipliers.TryGetValue(id, out double m) ? (int)Math.Round(ms * m) : ms;
        }

        double channel = M(s.CastWhileChannelling);
        if (channel != 1)
        {
            GameHooks.SkillStats.Add(mod.Manifest.Id, (_, _, _, _, _, _, _, stats) =>
            {
                if (stats.TryGetValue(Stat.CastWhileChannellingTimeMs, out int ms) && ms > 0)
                    stats[Stat.CastWhileChannellingTimeMs] = Math.Max(MinimumChannelIntervalMs, (int)Math.Round(ms * channel));
            });
        }

        mod.Log(multipliers.Count == 0 && channel == 1
            ? "Trigger Cooldowns: every multiplier is 100%, the game's cooldowns."
            : $"Trigger Cooldowns: {multipliers.Count} trigger supports changed, Cast While Channelling x{channel:0.##}. " +
              "Re-socket a gem or re-enter an area to see a skill's new interval.");
    }

    public void Dispose()
    {
        if (_hook is not null && SkillCatalog.CooldownHook == _hook) SkillCatalog.CooldownHook = null;
    }
}
