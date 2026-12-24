// Jewel Radius: the sizes of Small, Medium and Large, for both halves.
//
// A jewel keeps the game's own radius (800, 1200 or 1500) on the item; the server half uses the changed size for it and
// sends it to the client, whose tooltip names a radius by looking for the row of Data/PassiveJewelRadii with exactly that
// radius. So the client's table has to hold the same sizes, and no two of its rows the same one.
using System.Buffers.Binary;
using System.Text;

namespace PyrosTweaksShared;

public static class JewelRadiusRules
{
    public const string Table = "Data/PassiveJewelRadii.datc64";
    public static readonly string[] Names = ["Small", "Medium", "Large"];
    /// <summary>The settings, and the game's radii, in the order of <see cref="Names"/>.</summary>
    public static readonly string[] Keys = ["small", "medium", "large"];
    public static readonly int[] Stock = [800, 1200, 1500];
    /// <summary>Very Large's and Massive's, which stay.</summary>
    static readonly int[] Others = [2000, 2400];
    /// <summary>The client looks for passives this far from a jewel.</summary>
    public const int Least = 100, Most = 2400;

    /// <summary>The radii for the three settings: within bounds and each of its own (one that another has is moved by the least
    /// that tells them apart, inwards, too little for a passive to be in or out by it).</summary>
    public static int[] Sizes(double small, double medium, double large)
    {
        var taken = new HashSet<int>(Others);
        var sizes = new int[3];
        double[] wanted = [small, medium, large];
        for (int i = 0; i < 3; i++)
        {
            int size = double.IsFinite(wanted[i]) ? (int)Math.Clamp(Math.Round(wanted[i]), Least, Most) : Stock[i];
            while (!taken.Add(size)) size--;
            sizes[i] = size;
        }
        return sizes;
    }

    /// <summary>The table with these radii in its first three rows, by their names. The rings' columns, which Thread of Hope is
    /// drawn with, stay. Rows: ID (string offset) at 0, RingOuterRadius, RingInnerRadius, Radius (i32) at 8, 12 and 16.</summary>
    public static byte[] WithSizes(byte[] table, IReadOnlyList<int> sizes)
    {
        ReadOnlySpan<byte> mark = [0xbb, 0xbb, 0xbb, 0xbb, 0xbb, 0xbb, 0xbb, 0xbb];
        int rows = table.Length >= 4 ? BinaryPrimitives.ReadInt32LittleEndian(table) : 0, data = table.AsSpan().IndexOf(mark);
        if (rows is < 3 or > 100 || data < 4 || (data - 4) % rows != 0 || (data - 4) / rows < 20)
            throw new InvalidDataException("PassiveJewelRadii has another layout (a different game build?).");
        int length = (data - 4) / rows;
        var result = (byte[])table.Clone();
        for (int size = 0; size < 3; size++)
        {
            int row = Enumerable.Range(0, rows).Where(r => Text(table, data + (int)BinaryPrimitives.ReadInt64LittleEndian(table.AsSpan(4 + r * length))) == Names[size])
                .DefaultIfEmpty(-1).First();
            if (row < 0) throw new InvalidDataException($"PassiveJewelRadii has no {Names[size]} row (a different game build?).");
            BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(4 + row * length + 16), sizes[size]);
        }
        return result;
    }

    static string Text(byte[] file, int at)
    {
        var text = new StringBuilder();
        for (; at >= 0 && at + 1 < file.Length && text.Length < 64; at += 2)
        {
            char c = (char)BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(at));
            if (c == 0) break;
            text.Append(c);
        }
        return text.ToString();
    }
}
