// Pyro's Tweaks, Map Reveal Radius: what the client half (the reveal itself) and the server half (how far dropped items
// are sent) share.
namespace PyrosTweaksShared;

public static class MapRevealRules
{
    public const double Min = 0.25, Max = 10;

    /// <summary>The client's own reveal radius: 4 terrain tiles of 23 cells (10 cells = 1 m).</summary>
    public const float GameTiles = 4f;
    public const int CellsPerTile = 23;

    public static double Clamp(double multiplier) => double.IsFinite(multiplier) ? Math.Clamp(multiplier, Min, Max) : 1;

    public static float Tiles(double multiplier) => (float)(GameTiles * Clamp(multiplier));

    public static int Cells(double multiplier) => (int)Math.Ceiling(Tiles(multiplier) * CellsPerTile);
}
