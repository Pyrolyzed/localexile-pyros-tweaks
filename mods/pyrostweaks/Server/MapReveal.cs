// Pyro's Tweaks, Map Reveal Radius: multiplies how far around the player the map is revealed. The client draws an icon
// only where the map is revealed, so the icons' radius grows with it. The client half (Client/MapRevealClient.cs) does both.
//
// This half keeps dropped items on the client as far as the map is revealed: LocalExile takes them off it past 241 cells,
// which a multiplier above about 2.4 outgrows. Doors, chests, shrines and other objects are on the client in the whole
// area. Game.GroundItemViewCellsHook comes with core-patch/ground-item-view-hook.patch.
using PyrosTweaksShared;

public sealed record MapRevealSettings(bool Enabled, double RadiusMultiplier = 1);

public sealed class MapRevealTweak : ITweak
{
    Func<Player, int, int>? _itemView;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        double multiplier = MapRevealRules.Clamp(settings.MapReveal.RadiusMultiplier);
        // A tile more: the server measures from the middle of the player's tile.
        int cells = MapRevealRules.Cells(multiplier) + MapRevealRules.CellsPerTile;
        Game.GroundItemViewCellsHook = _itemView = (player, view) => Math.Max(view, cells);
        mod.Log($"Map Reveal Radius: x{multiplier:0.##} ({MapRevealRules.Cells(1)} cells -> {MapRevealRules.Cells(multiplier)}), from the next game start.");
    }

    public void Dispose()
    {
        if (_itemView is not null && Game.GroundItemViewCellsHook == _itemView) Game.GroundItemViewCellsHook = null;
    }
}
