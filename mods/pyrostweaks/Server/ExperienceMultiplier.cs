// Pyro's Tweaks, Experience Multiplier: Fast Campaign's kill experience multiplier (LocalExile-Mods' fastcampaign, Apache-2.0), on its
// own and with a decimal multiplier: 1.5 gives half again the experience, 0.5 half of it. Also the passive points a
// level gives, the ascendancy points a Labyrinth gives, the passive points a Book of Skill gives and the Atlas passive
// points each of their sources gives, and how much of the experience penalty for being below or above an area's level
// applies.
//
// Changed from Fast Campaign: only the experience part (no movement speed, /fast or language), the multiplier is a
// number instead of a whole number and may be below 1, and the fraction a kill's experience is left with is rounded at
// random, so the multiplier holds on average even for kills worth a few points. The passive and ascendancy points and
// the level penalties are this mod's own.
//
// Points per level is LocalExile's own Progression.PassivePointsPerLevel (its passive_points_per_level system setting).
// AscendancyRules.AwardPointsHook, QuestStaticRewards.BookPointsHook and AtlasPointRules.PointsHook come with the core
// patch in core-patch/ (progression-hooks.patch), Progression.LevelDifferencePenaltyHook with level-penalty-hook.patch.
using System.Globalization;
using PyrosTweaksShared;

public sealed record ExperienceMultiplierSettings(bool Enabled, double Multiplier, int PassivePointsPerLevel,
    int AscendancyPointsPerLabyrinth, int SkillBookPoints, double AtlasNormalMaps = 1, double AtlasUniqueMaps = 1,
    double AtlasNightmareMaps = 1, double AtlasMavenInvitations = 1, double AtlasPinnacleBosses = 1,
    double LowLevelPenalty = 1, double HighLevelPenalty = 1);

public sealed class ExperienceMultiplierTweak : ITweak
{
    const double Min = 0, Max = 100;
    const double MaxPenalty = 5;
    const int GameAscendancyPoints = 2;

    Func<string, int, int>? _awardPoints;
    Func<int, int>? _bookPoints;
    Func<AtlasPointRules.Source, int, int>? _atlasPoints;
    Func<int, double, double, double>? _levelPenalty;
    bool _setsPointsPerLevel;

    public void Load(IModContext mod, PyrosTweaksSettings all)
    {
        var settings = all.Experience;
        double multiplier = Math.Clamp(settings.Multiplier, Min, Max);
        int perLevel = Math.Clamp(settings.PassivePointsPerLevel, 1, 100);
        int perLabyrinth = Math.Clamp(settings.AscendancyPointsPerLabyrinth, GameAscendancyPoints, 20);
        int perBook = Math.Clamp(settings.SkillBookPoints, 0, 100);
        var atlas = new Dictionary<AtlasPointRules.Source, double>
        {
            [AtlasPointRules.Source.NormalMaps] = Math.Clamp(settings.AtlasNormalMaps, Min, Max),
            [AtlasPointRules.Source.UniqueMaps] = Math.Clamp(settings.AtlasUniqueMaps, Min, Max),
            [AtlasPointRules.Source.NightmareMaps] = Math.Clamp(settings.AtlasNightmareMaps, Min, Max),
            [AtlasPointRules.Source.MavenInvitations] = Math.Clamp(settings.AtlasMavenInvitations, Min, Max),
            [AtlasPointRules.Source.PinnacleBooks] = Math.Clamp(settings.AtlasPinnacleBosses, Min, Max),
        };
        double lowPenalty = Math.Clamp(settings.LowLevelPenalty, 0, MaxPenalty);
        double highPenalty = Math.Clamp(settings.HighLevelPenalty, 0, MaxPenalty);
        string id = mod.Manifest.Id;

        // A change saves the setting, which reloads the mod; the new load reads it back.
        if (multiplier != 1)
            GameEvents.Experience.Add(id, gain => gain.Experience = Multiply(gain.Experience, multiplier));

        // LocalExile sets it from its system settings when it starts and on /reload: set again as an area is entered.
        if (perLevel != 1)
        {
            _setsPointsPerLevel = true;
            GameServer.Core.World.Progression.PassivePointsPerLevel = perLevel;
            GameEvents.PlayerEntered.Add(id, player =>
            {
                GameServer.Core.World.Progression.PassivePointsPerLevel = perLevel;
                return Task.CompletedTask;
            });
        }

        // Two a Labyrinth in the game: every award gives perLabyrinth instead.
        if (perLabyrinth != GameAscendancyPoints)
            AscendancyRules.AwardPointsHook = _awardPoints = (award, points) => perLabyrinth;

        // One a book in the game (a quest reward worth 2: two books' worth).
        if (perBook != 1)
            QuestStaticRewards.BookPointsHook = _bookPoints = points => points * perBook;

        // Each source's Atlas points as the game counts them (one a normal map's bonus objective, up to 100...), times
        // its multiplier, rounded down. The Atlas module asks for the whole total each time, and never takes points
        // back: a lower total only means no new points until the sources earn past it.
        if (atlas.Values.Any(x => x != 1))
            AtlasPointRules.PointsHook = _atlasPoints = (source, points) =>
                atlas.TryGetValue(source, out double times) ? (int)Math.Floor(points * times + 1e-9) : points;

        // The share of a kill's experience the level difference takes, times the setting for the side the character is
        // on: where the game takes 40%, 0.5 takes 20%, 2 takes 80%, 0 nothing. LocalExile keeps at least 1% of it, and
        // applies the reduction from level 95 (whatever the area's level) after this.
        if (lowPenalty != 1 || highPenalty != 1)
            GameServer.Core.World.Progression.LevelDifferencePenaltyHook = _levelPenalty = (playerLevel, monsterLevel, kept) =>
                Math.Max(0, 1 - (1 - kept) * (playerLevel < monsterLevel ? lowPenalty : highPenalty));

        GameEvents.Command(id, "xp_mult", Texts.Of("/xp_mult <{0}-{1}> (kill experience multiplier, decimals allowed)", Min, Max), (conn, args) =>
        {
            if (args.Length != 1 || !TryRead(args[0], out double value) || value < Min || value > Max)
                return conn.Commands!.Reply(Texts.Of("Usage: /xp_mult <{0}-{1}>, e.g. /xp_mult 1.5  now: x{2}", Min, Max, Show(multiplier)));
            value = Math.Round(value, 2);
            mod.SaveSettings(all with { Experience = settings with { Multiplier = value } });
            return conn.Commands!.Reply(Texts.Of("Kill experience is now x{0}.", Show(value)));
        });

        mod.Log($"Experience Multiplier: kill experience x{Show(multiplier)}, {perLevel} passive point(s) per level, " +
            $"{perLabyrinth} ascendancy points per Labyrinth, {perBook} passive point(s) per Book of Skill, Atlas points " +
            $"x{Show(atlas[AtlasPointRules.Source.NormalMaps])} normal maps, x{Show(atlas[AtlasPointRules.Source.UniqueMaps])} " +
            $"unique maps, x{Show(atlas[AtlasPointRules.Source.NightmareMaps])} Nightmare maps, " +
            $"x{Show(atlas[AtlasPointRules.Source.MavenInvitations])} Maven Invitations, " +
            $"x{Show(atlas[AtlasPointRules.Source.PinnacleBooks])} pinnacle bosses, level penalty " +
            $"x{Show(lowPenalty)} below and x{Show(highPenalty)} above the area's level");
    }

    // Unloading (a reload, /mod_disable): the game's points again. GameEvents subscriptions are released by the host.
    public void Dispose()
    {
        if (_awardPoints is not null && AscendancyRules.AwardPointsHook == _awardPoints) AscendancyRules.AwardPointsHook = null;
        if (_bookPoints is not null && QuestStaticRewards.BookPointsHook == _bookPoints) QuestStaticRewards.BookPointsHook = null;
        if (_atlasPoints is not null && AtlasPointRules.PointsHook == _atlasPoints) AtlasPointRules.PointsHook = null;
        if (_levelPenalty is not null && GameServer.Core.World.Progression.LevelDifferencePenaltyHook == _levelPenalty)
            GameServer.Core.World.Progression.LevelDifferencePenaltyHook = null;
        if (_setsPointsPerLevel)
            GameServer.Core.World.Progression.PassivePointsPerLevel = SystemSettings.Default.PassivePointsPerLevel;
    }

    // The experience times the multiplier; a fraction left over adds one point with that chance (2.4 is 2 or 3, 3 at 40%).
    static uint Multiply(uint experience, double multiplier)
    {
        double exact = experience * multiplier;
        if (exact >= uint.MaxValue) return uint.MaxValue;
        double whole = Math.Floor(exact);
        return (uint)whole + (Random.Shared.NextDouble() < exact - whole ? 1u : 0u);
    }

    // "1.5" and, typed with a decimal comma, "1,5".
    static bool TryRead(string text, out double value) =>
        double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);

    static string Show(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
