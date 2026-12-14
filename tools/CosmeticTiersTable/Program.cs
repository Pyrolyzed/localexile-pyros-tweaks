// Writes a copy of the client's Data/TieredMicrotransactions.datc64 in which every tiered cosmetic's tier thresholds are 0,
// so the Cosmetics panel offers every tier of every tiered cosmetic. Reads the client's own table (Client/ of a
// LocalExile release) through LocalExile's game file reader.
//
// The client decides which tiers it offers by comparing one of the player's stats (the row's stat column: league
// challenges completed, kill count, level, ...) against TierThresholds. The server already takes any tier from 1 to
// TierCount (CosmeticsFeature.SetSlotTier), so the thresholds are the only lock.
//
// Every row's TierThresholds array is pointed at one block of zeros appended to the end of the variable data; the rows'
// counts, every other column and every other byte of the variable data stay as they are (arrays may share bytes with
// other columns, so none are overwritten in place).
//
//   CosmeticTiersTable <LocalExile folder> <output .datc64>
using System.Buffers.Binary;
using GameServer.Data.Ggpk;
using GgDump;

if (args.Length != 2) { Console.Error.WriteLine("usage: CosmeticTiersTable <LocalExile folder> <output>"); return 2; }
string root = Path.GetFullPath(args[0]);
string output = Path.GetFullPath(args[1]);

byte[] file;
Directory.SetCurrentDirectory(root);
using (var decoder = new NodeOodleDecoder(Path.Combine(root, "Tools", "node", "node.exe"), Path.Combine(root, "Tools", "ooz", "ooz_worker.mjs")))
using (var fs = GameFileSystem.Open("Client", decoder))
    file = fs.ReadFile("data/tieredmicrotransactions.datc64");

// PoE 3.29 (PoE 1) row layout, from LocalExile's dat schema: MTX (foreignrow, 16), TierThresholds (i32 array: u64 count,
// u64 offset), ..., TierCount (i32) at 80. 151 bytes a row; checked below.
const int RowLength = 151, Thresholds = 16, TierCount = 80;

int rows = BinaryPrimitives.ReadInt32LittleEndian(file);
int boundary = 4 + rows * RowLength;
if (rows <= 0 || file.Length < boundary + 8 || file.AsSpan(boundary, 8).IndexOfAnyExcept((byte)0xBB) >= 0)
    throw new InvalidDataException($"TieredMicrotransactions: rows are not {RowLength} bytes in this client (a different game build?).");

int variableLength = file.Length - boundary;
int longest = 0, raised = 0, tiers = 0;
for (int r = 0; r < rows; r++)
{
    int at = 4 + r * RowLength;
    ulong count = BinaryPrimitives.ReadUInt64LittleEndian(file.AsSpan(at + Thresholds));
    ulong offset = BinaryPrimitives.ReadUInt64LittleEndian(file.AsSpan(at + Thresholds + 8));
    int tierCount = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at + TierCount));
    if (count > 64 || tierCount < 0 || tierCount > 64 || (count > 0 && offset + count * 4 > (ulong)variableLength))
        throw new InvalidDataException($"TieredMicrotransactions row {r}: thresholds ({count} at {offset}) or tier count ({tierCount}) out of range.");
    longest = Math.Max(longest, (int)count);
    for (int i = 0; i < (int)count; i++)
        if (BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(boundary + (int)offset + i * 4)) > 0) { raised++; break; }
    tiers += tierCount;
}

// The zero block: the new end of the variable data.
int zeros = variableLength;
var result = new byte[file.Length + longest * 4];
file.CopyTo(result, 0);
for (int r = 0; r < rows; r++)
{
    int at = 4 + r * RowLength;
    if (BinaryPrimitives.ReadUInt64LittleEndian(result.AsSpan(at + Thresholds)) > 0)
        BinaryPrimitives.WriteUInt64LittleEndian(result.AsSpan(at + Thresholds + 8), (ulong)zeros);
}

Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllBytes(output, result);
Console.WriteLine($"wrote {output}: {rows} tiered cosmetics ({tiers} tiers), {raised} of them had a threshold above 0; every threshold is now 0.");
return 0;
