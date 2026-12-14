// Writes a copy of the client's Data/StashTabAffinities.datc64 with one more row: Foulborn, on StashTabAffinityId row 2
// (UNUSEDFormallyScoutingReports, which no item has), for the tab types the Ritual row allows (normal, premium, quad and
// the other general tabs). The tab settings then list Foulborn with the other affinities. Reads the client's own table
// (Client/ of a LocalExile release) through LocalExile's game file reader.
//
// Row layout (PoE 3.29, LocalExile's dat schema; the client steps 0x2c a row, 0x140a8e7b0): Id (foreignrow to
// StashTabAffinityId: u64 row, u64 key), Name (string: u64 offset of UTF-16 text), StashTypes (i32 array: u64 count, u64
// offset), sort order (i32). The new row's name is appended to the variable data; its array is the Ritual row's.
//
//   FoulbornAffinityTable <LocalExile folder> <output .datc64>
using System.Buffers.Binary;
using System.Text;
using GameServer.Data.Ggpk;
using GgDump;

if (args.Length != 2) { Console.Error.WriteLine("usage: FoulbornAffinityTable <LocalExile folder> <output>"); return 2; }
string root = Path.GetFullPath(args[0]);
string output = Path.GetFullPath(args[1]);

byte[] file;
Directory.SetCurrentDirectory(root);
using (var decoder = new NodeOodleDecoder(Path.Combine(root, "Tools", "node", "node.exe"), Path.Combine(root, "Tools", "ooz", "ooz_worker.mjs")))
using (var fs = GameFileSystem.Open("Client", decoder))
    file = fs.ReadFile("data/stashtabaffinities.datc64");

const int RowLength = 44, Id = 0, Name = 16, Order = 40; // the StashType array: u64 count, u64 offset at 24
const ulong Foulborn = 2;

int rows = BinaryPrimitives.ReadInt32LittleEndian(file);
int boundary = 4 + rows * RowLength;
if (rows <= 0 || file.Length < boundary + 8 || file.AsSpan(boundary, 8).IndexOfAnyExcept((byte)0xBB) >= 0)
    throw new InvalidDataException($"StashTabAffinities: rows are not {RowLength} bytes in this client (a different game build?).");
byte[] data = file[boundary..];

string NameOf(int row)
{
    int at = (int)BinaryPrimitives.ReadUInt64LittleEndian(file.AsSpan(4 + row * RowLength + Name));
    var sb = new StringBuilder();
    for (int i = at; i + 1 < data.Length; i += 2)
    {
        char c = (char)BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(i));
        if (c == 0) break;
        sb.Append(c);
    }
    return sb.ToString();
}

int ritual = -1;
for (int r = 0; r < rows; r++)
{
    int at = 4 + r * RowLength;
    ulong affinity = BinaryPrimitives.ReadUInt64LittleEndian(file.AsSpan(at + Id));
    if (affinity == Foulborn)
    {
        Console.WriteLine($"StashTabAffinities already has a row for affinity {Foulborn} (\"{NameOf(r)}\"): the client table is written as it is.");
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllBytes(output, file);
        return 0;
    }
    if (NameOf(r) == "Ritual") ritual = r;
}
if (ritual < 0) throw new InvalidDataException("StashTabAffinities has no Ritual row to take the tab types from (a different game build?).");

// Name: UTF-16 text and its terminator (4 zero bytes, as the game writes them), at the end of the variable data.
byte[] name = [.. Encoding.Unicode.GetBytes("Foulborn"), 0, 0, 0, 0];
var result = new byte[file.Length + RowLength + name.Length];
BinaryPrimitives.WriteInt32LittleEndian(result, rows + 1);
file.AsSpan(4, rows * RowLength).CopyTo(result.AsSpan(4));
int row = 4 + rows * RowLength;
file.AsSpan(4 + ritual * RowLength, RowLength).CopyTo(result.AsSpan(row));
BinaryPrimitives.WriteUInt64LittleEndian(result.AsSpan(row + Id), Foulborn);
BinaryPrimitives.WriteUInt64LittleEndian(result.AsSpan(row + Id + 8), 0);
BinaryPrimitives.WriteUInt64LittleEndian(result.AsSpan(row + Name), (ulong)data.Length);
// Just after Unique (-100) and before Map (-90) where the list is sorted by it.
BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(row + Order), -95);
data.CopyTo(result.AsSpan(row + RowLength));
name.CopyTo(result.AsSpan(row + RowLength + data.Length));

Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllBytes(output, result);
Console.WriteLine($"wrote {output}: {rows} affinities and Foulborn (affinity {Foulborn}, the tab types of row {ritual}, Ritual).");
return 0;
