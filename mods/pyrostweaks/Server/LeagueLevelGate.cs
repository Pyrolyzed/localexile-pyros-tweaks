// Pyro's Tweaks, League Level Gate: how far a character may be above a campaign area's level and still find its league
// content. Of the league mechanics LocalExile has, only Mercenaries keep the game's gate (character level at most area
// level + 10, in the campaign; maps and the five guaranteed zones have none); every other mechanic already spawns at
// any level. When the gate is what stopped a Mercenary, GameEvents.EncounterSpawn gives the area back its own chance
// (WorldAreaLeagueChances; campaign areas have no map stats to add). No core patch.
public sealed record LeagueLevelGateSettings(bool Enabled, int LevelsAboveArea);

public sealed class LeagueLevelGateTweak : ITweak
{
    /// <summary>The game's gate.</summary>
    const int GameGate = 10;

    /// <summary>At this setting or more, no gate at all.</summary>
    public const int NoGate = 100;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        int gate = Math.Clamp(settings.LeagueLevelGate.LevelsAboveArea, 0, NoGate);
        GameEvents.EncounterSpawn.Add(mod.Manifest.Id, request =>
        {
            if (request.Kind != "mercenary" || request.Vetoed || ServerLevels.IsMapArea(request.AreaId)) return;
            int level = request.Player.Pools.Level, area = request.Level;
            if (request.BaselineAllowed)
            {
                // A lower gate than the game's: stop the ones the game would let through (not the guaranteed zones).
                if (gate < GameGate && !request.Force && level > area + gate) { request.Allowed = false; request.Chance = 0; }
                return;
            }
            // The game's gate stopped it: give the area its own chance back while the character is within the new gate.
            if (level <= area + GameGate || gate < NoGate && level > area + gate) return;
            bool hardMode = Program.LeagueFor(request.Player).HardMode;
            int chance = LeagueChances.Current.ChanceOf(request.AreaId, LeagueChances.Mercenaries, alternate: hardMode).Chance;
            if (chance <= 0) return;
            request.Allowed = true;
            request.Chance = Math.Max(request.Chance, chance);
        });
        mod.Log(gate >= NoGate
            ? "League Level Gate: Mercenaries appear in campaign areas at any character level."
            : $"League Level Gate: Mercenaries appear in campaign areas while the character is at most {gate} levels above the area (the game: {GameGate}).");
    }

    public void Dispose() { }
}
