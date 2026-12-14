// Pyro's Tweaks, Foulborn Affinity: a stash tab affinity for Foulborn uniques. Tick "Foulborn" in a tab's settings, as for any other
// affinity, and Ctrl + click puts Foulborn uniques there instead of the Unique tab or the tab shown.
//
// The client knows affinities 0-21 (StashTabAffinityId rows) and loops over no more, so the Foulborn affinity takes row 2,
// UNUSEDFormallyScoutingReports, which no item and no tab setting uses. The client table (built by the client half,
// Client/ClientTableBuilder.cs) gives row 2 a StashTabAffinities row named Foulborn for normal, premium and quad tabs: the
// tab settings list it with the others, the tab's tooltip names it and the stash panel turns to the tab after a deposit.
// The client still sends a Foulborn unique's Ctrl + click to the Unique affinity tab or the tab shown (an item's
// affinities come from its base type and class, and a Foulborn unique has a plain unique's), so this script reroutes it on
// the server through GameEvents.StashDepositTabs, the hook core-patch/stash-tab-deposit.patch adds.

public sealed class FoulbornAffinityTweak : ITweak
{
    /// <summary>StashTabAffinityId row 2 (UNUSEDFormallyScoutingReports): the Foulborn affinity's bit in a tab's affinities.</summary>
    public const byte FoulbornAffinity = 2;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        GameEvents.StashDepositTabs.Add(mod.Manifest.Id, (player, stash, item) =>
            item is { Foulborn: true, Rarity: GameServer.Core.Protocol.Instance.ItemRarity.Unique } ? FoulbornTabs(stash) : null);
        mod.Log("Foulborn Affinity: Ctrl + click sends Foulborn uniques to the tab with the Foulborn affinity.");
    }

    public void Dispose() { }

    /// <summary>The shown tabs with the Foulborn affinity, in tab order (the client lets one tab have it at a time).</summary>
    static IReadOnlyList<(int Tab, byte Affinity)> FoulbornTabs(AccountStash stash) =>
        [.. Enumerable.Range(0, stash.Count)
            .Where(t => stash.IsShownTab(t) && (stash.AffinitiesOfTab(t) & 1u << FoulbornAffinity) != 0)
            .Select(t => (t, FoulbornAffinity))];
}
