using System.Buffers.Binary;
using System.Text;
using PassiveMultiplierShared;

namespace PyrosTweaksClient;

/// <summary>
/// Makes a copy of the client's <c>Data/PassiveSkills.datc64</c> whose small passives and notables have their stat values
/// multiplied, by the same rules the server half applies (<see cref="PassiveMultiplierRules"/>), so the passive and Atlas
/// trees' tooltips show the values the server gives. Only the value columns change: the rows, their stat lists and the
/// variable data stay byte for byte, so the copy can also be made from another mod's table (Genesis Tree 3.27's).
/// Layouts are PoE 3.29's (LocalExile's dat schema); a table of another length is refused.
/// </summary>
public static class PassiveTableScaler
{
    const int PassiveRow = 354, StatsRow = 105;

    // PassiveSkills columns.
    const int PId = 0, PStats = 16, PCharacters = 58, PIsKeystone = 74, PIsJustIcon = 84, PIsJewelSocket = 101,
        PAscendancy = 102, PMastery = 188, PHasHardmode = 244, PStatsHardmode = 265, PIsWormhole = 301, PDescendancy = 302,
        PIsProxy = 183, PBrequelSubTree = 334;
    static readonly int[] ValueColumns = [32, 36, 40, 44, 141], HardmodeColumns = [245, 249, 253, 257, 261];

    // Stats columns.
    const int SId = 0, SSemantics = 11, SIsScalable = 72;

    public sealed record Result(byte[] Table, int CharacterNodes, int AtlasNodes, int GenesisNodes, int Values);

    public static Result Scale(byte[] passiveSkills, byte[] stats, decimal passiveTree, decimal atlasTree, decimal ascendancyNodes = 1, decimal downside = 1,
        decimal genesisTree = 1)
    {
        var p = Dat.Parse(passiveSkills, PassiveRow, "PassiveSkills");
        var (statIds, scalable) = ReadStats(stats);

        var table = (byte[])passiveSkills.Clone();
        int characterNodes = 0, atlasNodes = 0, genesisNodes = 0, values = 0;
        for (int r = 0; r < p.Rows; r++)
        {
            string id = p.String(r, PId);
            bool keystone = p.Bool(r, PIsKeystone);
            if (!p.IsNull(r, PBrequelSubTree))
            {
                if (genesisTree == 1) continue;
                int scaled = ScaleVector(p, table, r, PStats, ValueColumns, scalable,
                    (_, value) => PassiveMultiplierRules.ScaleGenesis(value, genesisTree));
                if (scaled > 0) genesisNodes++;
                values += scaled;
                continue;
            }
            decimal multiplier;
            bool atlas = id.StartsWith("atlas_", StringComparison.Ordinal);
            if (atlas)
            {
                if (!PassiveMultiplierRules.IsAtlasNode(id, keystone, p.Bool(r, PIsWormhole), p.Bool(r, PIsJustIcon))) continue;
                multiplier = atlasTree;
            }
            else
            {
                // Descendancy: as the server reads it, a key above row 0 (PassiveTree.LoadNodes).
                bool ascendancy = !p.IsNull(r, PAscendancy) || (!p.IsNull(r, PDescendancy) && p.U64(r, PDescendancy) > 0);
                if (ascendancy) multiplier = ascendancyNodes;
                else
                {
                    if (!PassiveMultiplierRules.IsCharacterNode(id, keystone, ascendancy, !p.IsNull(r, PMastery),
                            p.Bool(r, PIsJewelSocket), p.U64(r, PCharacters) > 0, p.Bool(r, PIsProxy))) continue;
                    multiplier = passiveTree;
                }
            }
            // The Atlas tree has no downside setting: its drawbacks go with its multiplier.
            decimal drawbacks = atlas ? multiplier : downside;
            if (multiplier == 1 && drawbacks == 1) continue;

            int Scaled(long stat, int value) => PassiveMultiplierRules.Scale(statIds[stat], value, multiplier, drawbacks);
            int changed = ScaleVector(p, table, r, PStats, ValueColumns, scalable, Scaled);
            if (p.Bool(r, PHasHardmode)) changed += ScaleVector(p, table, r, PStatsHardmode, HardmodeColumns, scalable, Scaled);
            if (changed == 0) continue;
            values += changed;
            if (atlas) atlasNodes++; else characterNodes++;
        }
        return new(table, characterNodes, atlasNodes, genesisNodes, values);
    }

    /// <summary>Each Stats row's id, and whether the mod multiplies it (IsScalable and not an on/off flag; the flag
    /// semantics is read from a stat known to be one).</summary>
    public static (string[] Ids, bool[] Scalable) ReadStats(byte[] stats)
    {
        var s = Dat.Parse(stats, StatsRow, "Stats");
        int flag = PassiveMultiplierRules.FlagSemantics;
        for (int r = 0; r < s.Rows; r++)
            if (s.String(r, SId) == "cannot_be_blinded") { flag = s.I32(r, SSemantics); break; }
        var statIds = new string[s.Rows];
        for (int r = 0; r < s.Rows; r++) statIds[r] = s.String(r, SId);
        var scalable = new bool[s.Rows];
        for (int r = 0; r < s.Rows; r++)
            scalable[r] = s.Bool(r, SIsScalable) && s.I32(r, SSemantics) != flag;
        return (statIds, scalable);
    }

    /// <summary>Multiplies the values of one stat vector (Stats or StatsHardmode) of a row, in <paramref name="table"/>.</summary>
    static int ScaleVector(Dat p, byte[] table, int row, int statsColumn, int[] valueColumns, bool[] scalable,
        Func<long, int, int> scale)
    {
        int count = (int)p.U64(row, statsColumn), offset = (int)p.U64(row, statsColumn + 8), changed = 0;
        for (int i = 0; i < count && i < valueColumns.Length; i++)
        {
            long stat = p.VariableI64(offset + i * 16);
            if (stat < 0 || stat >= scalable.Length || !scalable[stat]) continue;
            int at = p.FixedOffset(row, valueColumns[i]);
            int value = BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(at));
            int scaled = scale(stat, value);
            if (scaled == value) continue;
            BinaryPrimitives.WriteInt32LittleEndian(table.AsSpan(at), scaled);
            changed++;
        }
        return changed;
    }

    /// <summary>A .datc64 table read in place: the row count, the fixed rows and the variable data (which starts with 8
    /// bytes of 0xBB).</summary>
    sealed class Dat(byte[] file, int rows, int rowLength, int variable)
    {
        public int Rows => rows;

        public static Dat Parse(byte[] file, int rowLength, string name)
        {
            if (file.Length < 4) throw new InvalidDataException($"{name}: not a table.");
            int rows = BinaryPrimitives.ReadInt32LittleEndian(file);
            long boundary = 4 + (long)rows * rowLength;
            if (rows < 0 || file.Length < boundary + 8 || file.AsSpan((int)boundary, 8).IndexOfAnyExcept((byte)0xBB) >= 0)
                throw new InvalidDataException($"{name}: rows are not {rowLength} bytes in this client (a different game build?).");
            return new Dat(file, rows, rowLength, (int)boundary);
        }

        public int FixedOffset(int row, int column) => 4 + row * rowLength + column;
        public ulong U64(int row, int column) => BinaryPrimitives.ReadUInt64LittleEndian(file.AsSpan(FixedOffset(row, column)));
        public int I32(int row, int column) => BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(FixedOffset(row, column)));
        public bool Bool(int row, int column) => file[FixedOffset(row, column)] != 0;
        public long VariableI64(int offset) => BinaryPrimitives.ReadInt64LittleEndian(file.AsSpan(variable + offset));

        /// <summary>A foreign row key that points nowhere (0xFEFE... in .datc64).</summary>
        public bool IsNull(int row, int column) => U64(row, column) is 0xFEFEFEFEFEFEFEFEUL or ulong.MaxValue;

        public string String(int row, int column)
        {
            int start = variable + (int)U64(row, column), end = start;
            while (end + 1 < file.Length && (file[end] != 0 || file[end + 1] != 0)) end += 2;
            return Encoding.Unicode.GetString(file, start, end - start);
        }
    }
}
