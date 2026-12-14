// Writes a copy of the client's Data/PassiveSkills.datc64 whose Genesis Tree nodes have their 3.27 stats, so the tree's
// tooltips show the values the genesis327 mod applies. Reads the client's own tables (Client/ of a LocalExile release)
// through LocalExile's game file reader; every other row and byte stays as it is.
//
//   GenesisClientTable <LocalExile folder> <genesis-3.27-client.json> <output .datc64>
using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using GameServer.Data.Ggpk;
using GgDump;

if (args.Length != 3) { Console.Error.WriteLine("usage: GenesisClientTable <LocalExile folder> <values json> <output>"); return 2; }
string root = Path.GetFullPath(args[0]);
var wanted = JsonSerializer.Deserialize<Dictionary<string, JsonElement[][]>>(File.ReadAllText(args[1]))!
    .ToDictionary(kv => kv.Key, kv => kv.Value.Select(s => (Stat: s[0].GetString()!, Value: s[1].GetInt32())).ToArray());

byte[] passives, stats;
Directory.SetCurrentDirectory(root);
using (var decoder = new NodeOodleDecoder(Path.Combine(root, "Tools", "node", "node.exe"), Path.Combine(root, "Tools", "ooz", "ooz_worker.mjs")))
using (var fs = GameFileSystem.Open("Client", decoder))
{
    passives = fs.ReadFile("data/passiveskills.datc64");
    stats = fs.ReadFile("data/stats.datc64");
}

// PoE 3.29 (PoE 1) row layouts, from LocalExile's dat schema; the row lengths are checked below.
const int PassiveRow = 354, StatsRow = 105;
const int PId = 0, PStats = 16;
int[] valueColumns = [32, 36, 40, 44, 141], hardmodeColumns = [245, 249, 253, 257, 261];

var table = Dat.Parse(passives, PassiveRow, "PassiveSkills");
var statTable = Dat.Parse(stats, StatsRow, "Stats");
var statRows = new Dictionary<string, int>(StringComparer.Ordinal);
for (int r = 0; r < statTable.Rows; r++) statRows.TryAdd(statTable.String(r, 0), r);

// A Stats element is a 16-byte foreign row: the row index, then what every element of this table carries after it.
var tails = new HashSet<long>();
for (int r = 0; r < table.Rows; r++)
    for (int e = 0; e < (int)table.U64(r, PStats); e++)
        tails.Add(BinaryPrimitives.ReadInt64LittleEndian(table.Variable.AsSpan((int)table.U64(r, PStats + 8) + e * 16 + 8)));
if (tails.Count != 1) throw new InvalidDataException($"PassiveSkills' stat references end in {tails.Count} different ways; expected one.");
long elementTail = tails.Single();

var variable = new MemoryStream();
var element = new byte[16];
variable.Write(table.Variable);
int changed = 0;
for (int r = 0; r < table.Rows; r++)
{
    if (!wanted.TryGetValue(table.String(r, PId), out var nodeStats)) continue;
    if (nodeStats.Length > valueColumns.Length) throw new InvalidDataException($"{table.String(r, PId)} has {nodeStats.Length} stats; the table holds 5.");
    // A new array at the end of the variable data: the stock one may be shared with other rows.
    long offset = variable.Length;
    foreach (var (stat, _) in nodeStats)
    {
        if (!statRows.TryGetValue(stat, out int statRow)) throw new InvalidDataException($"No stat '{stat}' in this client's Stats table.");
        BinaryPrimitives.WriteInt64LittleEndian(element, statRow);
        BinaryPrimitives.WriteInt64LittleEndian(element.AsSpan(8), elementTail);
        variable.Write(element);
    }
    table.SetU64(r, PStats, (ulong)nodeStats.Length);
    table.SetU64(r, PStats + 8, (ulong)offset);
    for (int i = 0; i < valueColumns.Length; i++)
    {
        int value = i < nodeStats.Length ? nodeStats[i].Value : 0;
        table.SetI32(r, valueColumns[i], value);
        table.SetI32(r, hardmodeColumns[i], value);
    }
    wanted.Remove(table.String(r, PId));
    changed++;
}
if (wanted.Count > 0) throw new InvalidDataException($"Not in this client's PassiveSkills: {string.Join(", ", wanted.Keys)}.");

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[2]))!);
using (var output = File.Create(args[2]))
{
    Span<byte> count = stackalloc byte[4];
    BinaryPrimitives.WriteInt32LittleEndian(count, table.Rows);
    output.Write(count);
    output.Write(table.Fixed);
    variable.Position = 0;
    variable.CopyTo(output);
}
Console.WriteLine($"wrote {args[2]}: {changed} Genesis Tree nodes at their 3.27 stats");
return 0;

/// <summary>A .datc64 table: the row count, the fixed rows and the variable data (which starts with 8 bytes of 0xBB).</summary>
sealed class Dat(int rows, int rowLength, byte[] fixedRows, byte[] variable)
{
    public int Rows => rows;
    public byte[] Fixed => fixedRows;
    public byte[] Variable => variable;

    public static Dat Parse(byte[] file, int rowLength, string name)
    {
        int rows = BinaryPrimitives.ReadInt32LittleEndian(file);
        int boundary = 4 + rows * rowLength;
        if (file.Length < boundary + 8 || file.AsSpan(boundary, 8).IndexOfAnyExcept((byte)0xBB) >= 0)
            throw new InvalidDataException($"{name}: rows are not {rowLength} bytes in this client (a different game build?).");
        return new Dat(rows, rowLength, file[4..boundary], file[boundary..]);
    }

    public ulong U64(int row, int column) => BinaryPrimitives.ReadUInt64LittleEndian(fixedRows.AsSpan(row * rowLength + column));
    public void SetU64(int row, int column, ulong value) => BinaryPrimitives.WriteUInt64LittleEndian(fixedRows.AsSpan(row * rowLength + column), value);
    public void SetI32(int row, int column, int value) => BinaryPrimitives.WriteInt32LittleEndian(fixedRows.AsSpan(row * rowLength + column), value);

    public string String(int row, int column)
    {
        int start = (int)U64(row, column);
        int end = start;
        while (end + 3 < variable.Length && !(variable[end] == 0 && variable[end + 1] == 0 && variable[end + 2] == 0 && variable[end + 3] == 0)) end += 2;
        return Encoding.Unicode.GetString(variable, start, end - start);
    }
}
