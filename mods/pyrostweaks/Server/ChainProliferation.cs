// Pyro's Tweaks, Chain Proliferation: a proliferated ailment proliferates again. In the game an ignite (or chill,
// freeze, shock) that spreads from enemy 1 to enemy 2 stops there: the copy on enemy 2 has no radius. With this on the
// copy keeps the radius it came with and spreads to enemy 3, and so on. Every copy still ends when the first ailment
// does, so a chain cannot keep an ailment alive. Static switches on MonsterIgnites and MonsterElementalAilments (core
// patch skill-combat-hooks.patch).
public sealed record ChainProliferationSettings(bool Enabled, bool Ignites, bool ElementalAilments);

public sealed class ChainProliferationTweak : ITweak
{
    bool _ignites, _elemental;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.ChainProliferation;
        if (s.Ignites) MonsterIgnites.ProliferatedCopiesSpread = _ignites = true;
        if (s.ElementalAilments) MonsterElementalAilments.ProliferatedCopiesSpread = _elemental = true;
        mod.Log($"Chain Proliferation: ignites {(s.Ignites ? "chain" : "as in the game")}, chills, freezes and shocks " +
            $"{(s.ElementalAilments ? "chain" : "as in the game")}.");
    }

    public void Dispose()
    {
        if (_ignites) MonsterIgnites.ProliferatedCopiesSpread = false;
        if (_elemental) MonsterElementalAilments.ProliferatedCopiesSpread = false;
    }
}
