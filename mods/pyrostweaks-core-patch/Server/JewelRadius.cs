// Pyro's Tweaks, Jewel Radius: other sizes for the Small, Medium and Large radius of jewels, for every jewel that has one
// (Timeless Jewels are Large, Impossible Escape is Small). Thread of Hope's rings have a stat of their own and stay.
//
// RadiusJewelCatalogue.RadiusHook gives the server's passives the size; Item.SentModsOf gives it to the client, which
// draws the circle and marks the passives by the radius on the jewel; the saved item keeps the game's own radius, so
// turning this off leaves nothing behind. The client's table of radii (JewelRadiusRules) keeps the tooltip's names.
// Both hooks come with core-patch/item-roll-hooks-2.patch.
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using PyrosTweaksShared;

public sealed record JewelRadiusSettings(bool Enabled, double Small, double Medium, double Large);

public sealed class JewelRadiusTweak : ITweak
{
    Func<int, int>? _radius;
    Func<Item, IReadOnlyList<ItemMod>, IReadOnlyList<ItemMod>>? _sent;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.JewelRadius;
        int[] sizes = JewelRadiusRules.Sizes(s.Small, s.Medium, s.Large);
        int Size(int radius) => Array.IndexOf(JewelRadiusRules.Stock, radius) is >= 0 and var i ? sizes[i] : radius;
        if (!sizes.SequenceEqual(JewelRadiusRules.Stock))
        {
            // Which value of a modifier is the radius, by the modifier's hash.
            var at = new Dictionary<ushort, int>();
            foreach (var row in ClientTables.TableOrEmpty("Mods"))
                for (int n = 1, value = 0; n <= 8; n++)
                {
                    if (row.IntOrNull($"StatsKey{n}") is not int stat) continue;
                    if (stat + 1 == Stat.LocalJewelEffectBaseRadius && row.IntOrNull("HASH16") is int hash) at.TryAdd((ushort)hash, value);
                    value++;
                }
            RadiusJewelCatalogue.RadiusHook = _radius = Size;
            Item.SentModsOf = _sent = (_, mods) =>
            {
                ItemMod[]? changed = null;
                for (int i = 0; i < mods.Count; i++)
                {
                    if (!at.TryGetValue(mods[i].Hash, out int value) || value >= mods[i].Values.Count) continue;
                    int radius = mods[i].Values[value], size = Size(radius);
                    if (size == radius) continue;
                    int[] values = [.. mods[i].Values];
                    values[value] = size;
                    (changed ??= [.. mods])[i] = mods[i] with { Values = values };
                }
                return changed ?? mods;
            };
        }
        mod.Log($"Jewel Radius: Small {sizes[0]}, Medium {sizes[1]}, Large {sizes[2]}. Jewels already socketed follow at the next login.");
    }

    public void Dispose()
    {
        if (_radius is not null && RadiusJewelCatalogue.RadiusHook == _radius) RadiusJewelCatalogue.RadiusHook = null;
        if (_sent is not null && Item.SentModsOf == _sent) Item.SentModsOf = null;
    }
}
