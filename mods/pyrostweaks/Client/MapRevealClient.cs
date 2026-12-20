using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Raw;
using PyrosTweaksShared;

namespace PyrosTweaksClient;

/// <summary>
/// Map Reveal Radius. Every frame the client queues a circle of 4 terrain tiles around the player, and the map's renderer
/// takes the queue: it draws each circle into the map's revealed picture, which also hides the icons in unrevealed places.
/// A LECE hook at the start of that renderer function (3.29.3d: 0x1410389e0) gives the player's circles the new radius, so
/// map and icons change together. Circles of another radius (places the game itself reveals) are left alone. The function
/// is found by its bytes, which must match exactly once; otherwise nothing is hooked.
/// </summary>
static class MapRevealClient
{
    const string Pattern = "40 57 48 83 EC 30 48 83 79 40 00 48 8B F9 0F 84 ?? ?? ?? ?? 48 8B 41 70 45 33 DB 48 39 41 68 75";

    // The renderer's queue: begin and end pointers to entries of three floats (x, y, radius in tiles).
    const int QueueBegin = 0x68, QueueEnd = 0x70, EntrySize = 12, EntryRadius = 8, MaxEntries = 4096;

    public static void Load(IClientContext context, PyrosTweaksSettingsFile settings)
    {
        if (!settings.Enabled(PyrosTweaks.MapReveal))
        {
            context.Logger.Info("Map Reveal Radius: off.");
            return;
        }
        try
        {
            double multiplier = MapRevealRules.Clamp(settings.Number(PyrosTweaks.MapReveal, "radiusMultiplier") ?? 1);
            if (multiplier == 1)
            {
                context.Logger.Info("Map Reveal Radius: x1 leaves the radius as it is.");
                return;
            }
            var memory = context.Raw;
            var hits = memory.FindPattern(Pattern, maxResults: 2);
            if (hits.Count != 1)
            {
                context.Logger.Warn($"Map Reveal Radius: the reveal code matched {(hits.Count == 0 ? "nowhere" : "more than once")} in this client build, so the radius stays the game's.");
                return;
            }
            float tiles = MapRevealRules.Tiles(multiplier);
            context.TrackDisposable(memory.InstallHookChain(hits[0], Pattern, HookPhase.Pre,
                call => Scale(memory, unchecked((nint)call.Args[0]), tiles)));
            context.Logger.Info($"Map Reveal Radius: x{multiplier:0.##} ({MapRevealRules.GameTiles:0.##} -> {tiles:0.##} tiles).");
        }
        catch (Exception ex)
        {
            context.Logger.Error("Map Reveal Radius: could not change the radius; it stays the game's.", ex);
        }
    }

    // On the game's own thread, just before it reads the queue, which it empties afterwards.
    static void Scale(IRawMemory memory, nint renderer, float tiles)
    {
        if (renderer == 0 || !memory.TryRead(renderer + QueueBegin, out nint entry) || !memory.TryRead(renderer + QueueEnd, out nint end)) return;
        if (entry == 0 || end <= entry || (end - entry) % EntrySize != 0 || (end - entry) / EntrySize > MaxEntries) return;
        for (; entry < end; entry += EntrySize)
            if (memory.TryRead(entry + EntryRadius, out float radius) && radius == MapRevealRules.GameTiles)
                memory.Write(entry + EntryRadius, tiles);
    }
}
