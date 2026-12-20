using GameServer.Core.Protocol.Instance;

// Pyro's Tweaks, Ignore Level Requirements: items and gems ask for no character level, as Foreknowledge (the unique
// amulet, Pyrolyzed/localexile-foreknowledge) does for its wearer, here for everyone.
// - Items: Item.LevelRequirementOf answers 0. The server's own equip, socket and stat checks and the level requirement
//   byte the client is sent with each item all read it (Items.SentLevelRequirement), so the client shows and allows the
//   same. Items whose requirement is recorded on the item (Item.RequiredLevel) keep it.
// - Gems: GameEvents.RequirementLevel (core-patch/requirement-level-hook.patch) has every character count as level 100
//   for socketing and using gems, the requirement a socketed gem adds to its item, and how far gem experience levels a
//   gem. The client checks gem levels itself; the client half (Client/IgnoreLevelRequirementsClient.cs) makes it allow
//   the same.
// Attribute requirements are untouched (Ignore Attribute Requirements does those). Items already on screen show their
// old requirement until the client is sent them again (entering an area).
public sealed class IgnoreLevelRequirementsTweak : ITweak
{
    /// <summary>The character level requirements are checked against: the highest a character can reach.</summary>
    const int Ignored = 100;

    // The wrapper outlives this load when another mod (Foreknowledge) wraps Item.LevelRequirementOf after it, so it
    // reads its state through this box and passes through once this load is disposed.
    sealed class State
    {
        public volatile bool Active = true;
        public Func<Item, int>? Previous;
    }

    State? _state;
    Func<Item, int>? _wrapper;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var state = new State { Previous = Item.LevelRequirementOf };
        _state = state;
        _wrapper = item => state.Active ? 0 : state.Previous?.Invoke(item) ?? 0;
        Item.LevelRequirementOf = _wrapper;

        GameEvents.RequirementLevel.Add(mod.Manifest.Id, (player, level) => level < Ignored ? Ignored : null);
        mod.Log("Ignore Level Requirements: items and gems ask for no character level (re-enter an area to see it on items already shown).");
    }

    public void Dispose()
    {
        if (_state is not { } state) return;
        state.Active = false;
        if (ReferenceEquals(Item.LevelRequirementOf, _wrapper)) Item.LevelRequirementOf = state.Previous;
        _state = null;
        _wrapper = null;
    }
}
