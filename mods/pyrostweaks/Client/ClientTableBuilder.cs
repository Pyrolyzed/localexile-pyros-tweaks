using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace PyrosTweaksClient;

/// <summary>
/// Builds the client tables Pyro's Tweaks replaces from the client's own stock tables, so the mod ships no game data.
/// Pure byte work (no client SDK), so it can be checked offline against tables read some other way. Layouts are PoE
/// 3.29's (LocalExile's dat schema); a table of another row length is refused. Every change is appended to the end of the
/// variable data and repointed, since arrays may share bytes with other columns.
/// </summary>
public static class ClientTableBuilder
{
    /// <summary>TieredMicrotransactions with every tier threshold 0, so the Cosmetics panel offers every tier.
    /// MTX (foreignrow, 16), TierThresholds (i32 array: u64 count, u64 offset) at 16, TierCount (i32) at 80; 151 bytes a
    /// row. Every row's thresholds point at one block of zeros appended to the variable data.</summary>
    public static byte[] CosmeticTiers(byte[] file)
    {
        const int RowLength = 151, Thresholds = 16, TierCount = 80;
        int rows = Rows(file, RowLength, "TieredMicrotransactions", out int boundary);
        int variableLength = file.Length - boundary;
        int longest = 0;
        for (int r = 0; r < rows; r++)
        {
            int at = 4 + r * RowLength;
            ulong count = BinaryPrimitives.ReadUInt64LittleEndian(file.AsSpan(at + Thresholds));
            ulong offset = BinaryPrimitives.ReadUInt64LittleEndian(file.AsSpan(at + Thresholds + 8));
            int tierCount = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at + TierCount));
            if (count > 64 || tierCount < 0 || tierCount > 64 || (count > 0 && offset + count * 4 > (ulong)variableLength))
                throw new InvalidDataException($"TieredMicrotransactions row {r}: thresholds ({count} at {offset}) or tier count ({tierCount}) out of range.");
            longest = Math.Max(longest, (int)count);
        }

        int zeros = variableLength;
        var result = new byte[file.Length + longest * 4];
        file.CopyTo(result, 0);
        for (int r = 0; r < rows; r++)
        {
            int at = 4 + r * RowLength;
            if (BinaryPrimitives.ReadUInt64LittleEndian(result.AsSpan(at + Thresholds)) > 0)
                BinaryPrimitives.WriteUInt64LittleEndian(result.AsSpan(at + Thresholds + 8), (ulong)zeros);
        }
        return result;
    }

    /// <summary>StashTabAffinityId row 2 (UNUSEDFormallyScoutingReports, which no item has): the Foulborn affinity.</summary>
    public const ulong FoulbornAffinity = 2;

    /// <summary>StashTabAffinities with a Foulborn row on affinity 2, for the tab types the Ritual row allows, so the tab
    /// settings list it. Rows (44 bytes; the client steps 0x2c, 0x140a8e7b0): Id (foreignrow: u64 row, u64 key), Name
    /// (string offset) at 16, StashTypes (i32 array) at 24, sort order (i32) at 40.</summary>
    public static byte[] FoulbornAffinityTable(byte[] file)
    {
        const int RowLength = 44, Id = 0, Name = 16, Order = 40;
        int rows = Rows(file, RowLength, "StashTabAffinities", out int boundary);
        byte[] data = file[boundary..];

        string NameOf(int row) => Utf16(data, (int)BinaryPrimitives.ReadUInt64LittleEndian(file.AsSpan(4 + row * RowLength + Name)));

        int ritual = -1;
        for (int r = 0; r < rows; r++)
        {
            if (BinaryPrimitives.ReadUInt64LittleEndian(file.AsSpan(4 + r * RowLength + Id)) == FoulbornAffinity) return file;
            if (NameOf(r) == "Ritual") ritual = r;
        }
        if (ritual < 0) throw new InvalidDataException("StashTabAffinities has no Ritual row to take the tab types from (a different game build?).");

        // The name: UTF-16 text and its terminator (4 zero bytes, as the game writes them), at the end of the variable data.
        byte[] name = [.. Encoding.Unicode.GetBytes("Foulborn"), 0, 0, 0, 0];
        var result = new byte[file.Length + RowLength + name.Length];
        BinaryPrimitives.WriteInt32LittleEndian(result, rows + 1);
        file.AsSpan(4, rows * RowLength).CopyTo(result.AsSpan(4));
        int row = 4 + rows * RowLength;
        file.AsSpan(4 + ritual * RowLength, RowLength).CopyTo(result.AsSpan(row));
        BinaryPrimitives.WriteUInt64LittleEndian(result.AsSpan(row + Id), FoulbornAffinity);
        BinaryPrimitives.WriteUInt64LittleEndian(result.AsSpan(row + Id + 8), 0);
        BinaryPrimitives.WriteUInt64LittleEndian(result.AsSpan(row + Name), (ulong)data.Length);
        // Just after Unique (-100) and before Map (-90) where the list is sorted by it.
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(row + Order), -95);
        data.CopyTo(result.AsSpan(row + RowLength));
        name.CopyTo(result.AsSpan(row + RowLength + data.Length));
        return result;
    }

    /// <summary>The 3.27 stats of the Genesis Tree nodes 3.28 and 3.29 changed, by PassiveSkills Id (stat id, value), from
    /// the genesis-3.27-client.json built into this assembly (tools/generate-values.py writes it, with the server's
    /// Genesis327Values.cs).</summary>
    public static Dictionary<string, (string Stat, int Value)[]> GenesisValues()
    {
        using var stream = typeof(ClientTableBuilder).Assembly.GetManifestResourceStream("genesis-3.27-client.json")
            ?? throw new InvalidDataException("genesis-3.27-client.json is not in the assembly.");
        var json = JsonSerializer.Deserialize<Dictionary<string, JsonElement[][]>>(stream)!;
        return json.ToDictionary(kv => kv.Key, kv => kv.Value.Select(s => (s[0].GetString()!, s[1].GetInt32())).ToArray(), StringComparer.Ordinal);
    }

    /// <summary>PassiveSkills whose Genesis Tree nodes have their 3.27 stats (<paramref name="wanted"/>), so the tree's
    /// tooltips show what the server gives.</summary>
    public static byte[] GenesisTree(byte[] passiveSkills, byte[] statsTable, IReadOnlyDictionary<string, (string Stat, int Value)[]> wanted) =>
        WithNodeStats(passiveSkills, statsTable, wanted, hardmode: true);

    /// <summary>PassiveSkills with other stats on some nodes. Each changed node gets a new Stats array at the end of the
    /// variable data and its five values (with <paramref name="hardmode"/>, the hard-mode values too; not for a node that has
    /// Ruthless stats of its own); every other row and byte stays.</summary>
    public static byte[] WithNodeStats(byte[] passiveSkills, byte[] statsTable, IReadOnlyDictionary<string, (string Stat, int Value)[]> wanted, bool hardmode)
    {
        const int PassiveRow = 354, StatsRow = 105, PId = 0, PStats = 16;
        int[] valueColumns = [32, 36, 40, 44, 141], hardmodeColumns = [245, 249, 253, 257, 261];

        var table = Dat.Parse(passiveSkills, PassiveRow, "PassiveSkills");
        var stats = Dat.Parse(statsTable, StatsRow, "Stats");
        var statRows = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int r = 0; r < stats.Rows; r++) statRows.TryAdd(stats.String(r, 0), r);

        // A Stats element is a 16-byte foreign row: the row index, then what every element of this table carries after it.
        var tails = new HashSet<long>();
        for (int r = 0; r < table.Rows; r++)
            for (int e = 0; e < (int)table.U64(r, PStats); e++)
                tails.Add(BinaryPrimitives.ReadInt64LittleEndian(table.Variable.AsSpan((int)table.U64(r, PStats + 8) + e * 16 + 8)));
        if (tails.Count != 1) throw new InvalidDataException($"PassiveSkills' stat references end in {tails.Count} different ways; expected one.");
        long elementTail = tails.Single();

        var left = new HashSet<string>(wanted.Keys, StringComparer.Ordinal);
        var variable = new MemoryStream();
        var element = new byte[16];
        variable.Write(table.Variable);
        for (int r = 0; r < table.Rows; r++)
        {
            string id = table.String(r, PId);
            if (!wanted.TryGetValue(id, out var nodeStats)) continue;
            if (nodeStats.Length > valueColumns.Length) throw new InvalidDataException($"{id} has {nodeStats.Length} stats; the table holds 5.");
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
                if (hardmode) table.SetI32(r, hardmodeColumns[i], value);
            }
            left.Remove(id);
        }
        if (left.Count > 0) throw new InvalidDataException($"Not in this client's PassiveSkills: {string.Join(", ", left)}.");

        var result = new byte[4 + table.Fixed.Length + variable.Length];
        BinaryPrimitives.WriteInt32LittleEndian(result, table.Rows);
        table.Fixed.CopyTo(result, 4);
        variable.GetBuffer().AsSpan(0, (int)variable.Length).CopyTo(result.AsSpan(4 + table.Fixed.Length));
        return result;
    }

    /// <summary>The BuffVisuals rows of the Phasing look: raider_phasing_buff, the visual LocalExile gives every Phasing
    /// buff (kills, Rampage, timed sources, a Quartz Flask without a flask effect cosmetic), whose only effect is the
    /// blue phase_flask/phase.epk. The Phasing buff's own row is just the icon.</summary>
    public static readonly string[] PhasingVisuals = ["raider_phasing_buff"];

    /// <summary>BuffVisuals with the Phasing look's effect list (EPKFiles1) emptied, so Phasing keeps its icon but shows no
    /// effect on the character. Rows (244 bytes): Id (string) at 0, EPKFiles1 (string array: u64 count, u64 offset) at 16.
    /// Only the count changes.</summary>
    public static byte[] HidePhasingVisual(byte[] file)
    {
        const int RowLength = 244, Id = 0, EpkFiles1 = 16;
        var table = Dat.Parse(file, RowLength, "BuffVisuals");
        var left = new HashSet<string>(PhasingVisuals, StringComparer.Ordinal);
        for (int r = 0; r < table.Rows && left.Count > 0; r++)
            if (left.Remove(table.String(r, Id))) table.SetU64(r, EpkFiles1, 0);
        if (left.Count > 0) throw new InvalidDataException($"Not in this client's BuffVisuals: {string.Join(", ", left)}.");

        var result = (byte[])file.Clone();
        table.Fixed.CopyTo(result, 4);
        return result;
    }

    /// <summary>GrantedEffectStatSetsPerLevel with other values for one skill level: the rows whose AdditionalStats are
    /// <paramref name="stats"/> with the values <paramref name="before"/> get <paramref name="after"/>, written at the end of the
    /// variable data. Rows (184 bytes): AdditionalStatsValues (i32 array: u64 count, u64 offset) at 56, AdditionalStats
    /// (foreignrow array, 16 bytes each) at 136. A table that already has the new values comes back as it is.</summary>
    public static byte[] SkillLevelValues(byte[] file, byte[] statsTable, string[] stats, int[] before, int[] after)
    {
        const int RowLength = 184, Values = 56, Stats = 136, StatsRow = 105;
        var table = Dat.Parse(file, RowLength, "GrantedEffectStatSetsPerLevel");
        var statTable = Dat.Parse(statsTable, StatsRow, "Stats");
        var statRows = new Dictionary<string, long>(StringComparer.Ordinal);
        for (int r = 0; r < statTable.Rows; r++) statRows.TryAdd(statTable.String(r, 0), r);
        var keys = stats.Select(s => statRows.TryGetValue(s, out long row) ? row
            : throw new InvalidDataException($"No stat '{s}' in this client's Stats table.")).ToArray();

        bool Has(int row, int[] values)
        {
            if (table.U64(row, Stats) != (ulong)keys.Length || table.U64(row, Values) != (ulong)keys.Length) return false;
            int statsAt = (int)table.U64(row, Stats + 8), valuesAt = (int)table.U64(row, Values + 8);
            for (int i = 0; i < keys.Length; i++)
                if (BinaryPrimitives.ReadInt64LittleEndian(table.Variable.AsSpan(statsAt + i * 16)) != keys[i]
                    || BinaryPrimitives.ReadInt32LittleEndian(table.Variable.AsSpan(valuesAt + i * 4)) != values[i]) return false;
            return true;
        }

        int changed = 0;
        bool already = false;
        for (int r = 0; r < table.Rows; r++)
            if (Has(r, before)) { table.SetU64(r, Values + 8, (ulong)table.Variable.Length); changed++; }
            else if (Has(r, after)) already = true;
        if (changed == 0)
            return already ? file : throw new InvalidDataException("GrantedEffectStatSetsPerLevel has no row with " +
                $"{string.Join(", ", stats)} = {string.Join(", ", before)} (a different game build?).");

        var result = new byte[file.Length + after.Length * 4];
        file.CopyTo(result, 0);
        table.Fixed.CopyTo(result, 4);
        for (int i = 0; i < after.Length; i++) BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(file.Length + i * 4), after[i]);
        return result;
    }

    static int Rows(byte[] file, int rowLength, string name, out int boundary)
    {
        int rows = file.Length >= 4 ? BinaryPrimitives.ReadInt32LittleEndian(file) : -1;
        boundary = 4 + rows * rowLength;
        if (rows <= 0 || file.Length < boundary + 8 || file.AsSpan(boundary, 8).IndexOfAnyExcept((byte)0xBB) >= 0)
            throw new InvalidDataException($"{name}: rows are not {rowLength} bytes in this client (a different game build?).");
        return rows;
    }

    static string Utf16(byte[] data, int at)
    {
        var sb = new StringBuilder();
        for (int i = at; i + 1 < data.Length; i += 2)
        {
            char c = (char)BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(i));
            if (c == 0) break;
            sb.Append(c);
        }
        return sb.ToString();
    }

    /// <summary>A .datc64 table: the row count, the fixed rows and the variable data (which starts with 8 bytes of 0xBB).</summary>
    sealed class Dat(int rows, int rowLength, byte[] fixedRows, byte[] variable)
    {
        public int Rows => rows;
        public byte[] Fixed => fixedRows;
        public byte[] Variable => variable;

        public static Dat Parse(byte[] file, int rowLength, string name)
        {
            int count = Rows(file, rowLength, name, out int boundary);
            return new Dat(count, rowLength, file[4..boundary], file[boundary..]);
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
}
