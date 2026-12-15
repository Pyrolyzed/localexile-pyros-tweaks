// Pyro's Tweaks, Passive Multiplier: the masteries' tooltips. Both halves compile this file.
//
// The client reads Data/PassiveSkillMasteryEffects.datc64 while it starts, before LECE loads client mods, so a virtual
// file registered from the client half's Load comes too late. LECE serves every Client/Mods/<id>/files/ folder from the
// first read on, so the scaled table is kept there: the client half saves the stock table (Client/Mods/.pyrostweaks/stock/,
// which survives a reinstall of the mod) and writes
// the scaled copy; the server half, which starts before the client, writes it again from that stock copy with the
// current settings, so a changed setting reaches the tooltips at the next client start.
using System.Buffers.Binary;

namespace PassiveMultiplierShared;

public static class MasteryTable
{
    /// <summary>PassiveSkillMasteryEffects (PoE 3.29): 70-byte rows; Stats (foreignrow[]: count, offset) at 10; Stat1Value
    /// to Stat3Value at 26, 30, 34.</summary>
    const int RowLength = 70, StatsColumn = 10;
    static readonly int[] ValueColumns = [26, 30, 34];

    public const string TableName = "PassiveSkillMasteryEffects.datc64";

    /// <summary>The client's language folders under Data/ ("" for English).</summary>
    public static readonly string[] Languages = ["", "French/", "German/", "Japanese/", "Korean/", "Portuguese/", "Russian/",
        "Spanish/", "Thai/", "Traditional Chinese/", "Simplified Chinese/"];

    /// <summary>The table's virtual path for a language ("" or "French/").</summary>
    public static string VirtualPath(string language) => "Data/" + language + TableName;

    /// <summary>Where the client mod keeps the stock table of a language (outside its folder, which an install replaces:
    /// PyrosTweaks.KeptDir).</summary>
    public static string StockPath(string clientModDir, string language) =>
        Path.Combine(PyrosTweaksShared.PyrosTweaks.KeptDir(clientModDir), "stock", language.TrimEnd('/'), TableName);

    /// <summary>Where LECE serves the scaled table from at startup (its overlay paths are lower case).</summary>
    public static string OverlayPath(string clientModDir, string language) =>
        Path.Combine(clientModDir, "files", "data", language.TrimEnd('/').ToLowerInvariant(), TableName.ToLowerInvariant());

    /// <summary>A copy of the table whose effects' values are multiplied as the server multiplies a selected effect: by
    /// <paramref name="mastery"/>, drawbacks by <paramref name="downside"/>. <paramref name="statIds"/> and
    /// <paramref name="scalable"/> are indexed by Stats row. Throws when the table is not 3.29's layout.</summary>
    public static (byte[] Table, int Values) Scale(byte[] table, string[] statIds, bool[] scalable, decimal mastery, decimal downside)
    {
        if (table.Length < 4) throw new InvalidDataException("PassiveSkillMasteryEffects: not a table.");
        int rows = BinaryPrimitives.ReadInt32LittleEndian(table);
        long variable = 4 + (long)rows * RowLength;
        if (rows < 0 || table.Length < variable + 8 || table.AsSpan((int)variable, 8).IndexOfAnyExcept((byte)0xBB) >= 0)
            throw new InvalidDataException($"PassiveSkillMasteryEffects: rows are not {RowLength} bytes in this client (a different game build?).");

        var result = (byte[])table.Clone();
        int values = 0;
        for (int r = 0; r < rows; r++)
        {
            int row = 4 + r * RowLength;
            long count = BinaryPrimitives.ReadInt64LittleEndian(table.AsSpan(row + StatsColumn));
            long offset = BinaryPrimitives.ReadInt64LittleEndian(table.AsSpan(row + StatsColumn + 8));
            for (int i = 0; i < count && i < ValueColumns.Length; i++)
            {
                long stat = BinaryPrimitives.ReadInt64LittleEndian(table.AsSpan((int)(variable + offset + i * 16)));
                if (stat < 0 || stat >= scalable.Length || !scalable[stat]) continue;
                int at = row + ValueColumns[i];
                int value = BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(at));
                int scaled = PassiveMultiplierRules.Scale(statIds[stat], value, mastery, downside);
                if (scaled == value) continue;
                BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(at), scaled);
                values++;
            }
        }
        return (result, values);
    }

    /// <summary>Writes (or, when nothing changes, removes) the startup copy of each language whose stock table is kept in
    /// <paramref name="clientModDir"/>. Returns the English table's changed values, or -1 when no stock table is kept.
    /// The file is only rewritten when its bytes differ.</summary>
    public static int WriteOverlays(string clientModDir, string[] statIds, bool[] scalable, decimal mastery, decimal downside)
    {
        int english = -1;
        foreach (string language in Languages)
        {
            string stock = StockPath(clientModDir, language);
            if (!File.Exists(stock)) continue;
            int values = WriteOverlay(clientModDir, language, File.ReadAllBytes(stock), statIds, scalable, mastery, downside);
            if (language.Length == 0) english = values;
        }
        return english;
    }

    /// <summary>Writes the startup copy of one language from its stock bytes, or removes it when the multipliers change
    /// nothing. Returns how many values changed.</summary>
    public static int WriteOverlay(string clientModDir, string language, byte[] stock, string[] statIds, bool[] scalable,
        decimal mastery, decimal downside)
    {
        string path = OverlayPath(clientModDir, language);
        var (table, values) = Scale(stock, statIds, scalable, mastery, downside);
        if (values == 0)
        {
            if (File.Exists(path)) File.Delete(path);
            return 0;
        }
        if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(table)) return values;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + ".tmp";
        File.WriteAllBytes(temp, table);
        File.Move(temp, path, overwrite: true);
        return values;
    }

    /// <summary>The client mod's folder (Client/Mods/pyrostweaks) from the LocalExile folder.</summary>
    public static string ClientModDir(string localExileRoot) => PyrosTweaksShared.PyrosTweaks.ClientModDir(localExileRoot);

    /// <summary>Whether the bytes are a stock 3.29 mastery table this mod can read (used before keeping a copy).</summary>
    public static bool IsTable(byte[] bytes)
    {
        if (bytes.Length < 4) return false;
        int rows = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        long variable = 4 + (long)rows * RowLength;
        return rows >= 0 && bytes.Length >= variable + 8 && bytes.AsSpan((int)variable, 8).IndexOfAnyExcept((byte)0xBB) < 0;
    }

}
