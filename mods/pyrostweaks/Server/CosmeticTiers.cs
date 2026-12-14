// Pyro's Tweaks, Cosmetic Tiers Unlocked: every tier of every tiered cosmetic, and every Currency Orb Charge Effect.
//
// The Cosmetics panel offers a tiered cosmetic's tiers by comparing one of the player's stats (league challenges
// completed, kill count, level, ...) with the TierThresholds of its TieredMicrotransactions row. The client table
// (Data/TieredMicrotransactions.datc64, built by the client half from the stock one, Client/ClientTableBuilder.cs) is the client's own with
// every threshold 0, so every tier is offered; the server already takes any tier from 1 to the cosmetic's TierCount and
// sends the stats the tier gives.
//
// The Currency Orb Charge Effect offers an orb only for a currency the account has used (Game.UsedCurrencyBits, the
// Player component's 9 bytes at +0x1e8), and the server keeps only such a pick. Through Game.UsedCurrencyBitsHook
// (core-patch/used-currency-bits-hook.patch) every orb a TieredMicrotransactionsVisuals row names counts as used.
using GameServer.Core;

public sealed class CosmeticTiersTweak : ITweak
{
    /// <summary>The currency bits TieredMicrotransactionsVisuals names stay below this (66 is none).</summary>
    const int NoCurrency = 66;

    Func<Player, byte[], byte[]>? _bits;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var all = new byte[9];
        if (ClientTables.Has("TieredMicrotransactionsVisuals"))
            foreach (var row in ClientTables.Table("TieredMicrotransactionsVisuals"))
                if (row.IntOrNull("__col4") is int bit and >= 0 and < NoCurrency) all[bit >> 3] |= (byte)(1 << (bit & 7));
        int orbs = all.Sum(b => System.Numerics.BitOperations.PopCount(b));
        Game.UsedCurrencyBitsHook = _bits = (_, used) =>
        {
            var bits = (byte[])used.Clone();
            for (int i = 0; i < bits.Length; i++) bits[i] |= all[i];
            return bits;
        };
        mod.Log($"Cosmetic Tiers: every tier offered (client table), every Currency Orb Charge Effect too ({orbs} orbs).");
    }

    public void Dispose()
    {
        if (_bits is not null && Game.UsedCurrencyBitsHook == _bits) Game.UsedCurrencyBitsHook = null;
    }
}
