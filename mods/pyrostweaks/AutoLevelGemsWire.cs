// The one message the client half sends the server half, compiled into both so they cannot drift.
//
// It rides a C→S 0x02ca ruleset action (u16 0x02ca, u8 ruleset row, compact-uint length, bytes), which the Gateway hands
// to Client.OnRuleset subscribers of that row. Row 0xf5 is no stock ruleset and no module's; the client sends it with
// INetChannel.SendRaw, so no bridge library is needed on either side.
namespace AutoLevelGemsShared;

public static class AutoLevelGemsWire
{
    public const ushort RulesetActionOpcode = 0x02ca;
    public const byte RulesetRow = 0xf5;

    /// <summary>Shift was held when the player pressed the left mouse button.</summary>
    public const byte ShiftClick = 1;

    /// <summary>The 0x02ca payload after the opcode: row, length 1, the message.</summary>
    public static byte[] ShiftClickPayload() => [RulesetRow, 1, ShiftClick];
}
