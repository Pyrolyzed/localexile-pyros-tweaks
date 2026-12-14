// Pyro's Tweaks, Ignore Attribute Requirements: items and gems ask for no Strength, Dexterity or Intelligence, like
// Supreme Ostentation's "Ignore Attribute Requirements", without its "Gain no inherent bonuses from Attributes".
//
// Granting keystone_supreme_prodigy would bring both halves, so this does what the keystone does for requirements only:
// - The server's checks (equipping, worn items staying active, socketing and using gems) read the attribute through
//   GameEvents.RequirementAttribute, which gets a value no requirement reaches.
// - The client checks only virtual_{strength,dexterity,intelligence}_for_requirements, which the server publishes from
//   the attributes unless a source already set them (StatSnapshotCache): GameEvents.Stats sets them to the value the
//   server publishes for the keystone. The character's own attributes, and what they give, are unchanged.
// Level requirements are untouched. Turning it on or off applies when the character's stats are next rebuilt (equipping
// something, or entering an area).
public sealed class IgnoreAttributeRequirementsTweak : ITweak
{
    /// <summary>The attribute value requirements are checked against: StatSnapshotCache's for Supreme Ostentation.</summary>
    const int Ignored = 10000;

    static readonly uint[] Attributes = [Stat.Strength, Stat.Dexterity, Stat.Intelligence];
    static readonly uint[] ClientStats =
        [Stat.VirtualStrengthForRequirements, Stat.VirtualDexterityForRequirements, Stat.VirtualIntelligenceForRequirements];

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        GameEvents.RequirementAttribute.Add(mod.Manifest.Id, (player, attribute, value) =>
            Attributes.Contains(attribute) && value < Ignored ? Ignored : null);
        GameEvents.Stats.Add(mod.Manifest.Id, sheet =>
        {
            foreach (uint stat in ClientStats) sheet.Add(stat, Ignored);
        });
        mod.Log("Ignore Attribute Requirements: items and gems ask for no attributes (re-enter an area to see it).");
    }

    public void Dispose() { }
}
