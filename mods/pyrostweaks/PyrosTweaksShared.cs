// Pyro's Tweaks: what the server half and the client half (Client/) both need. Both compile this file, so the mod id,
// the settings file and the client tables they share cannot drift apart.
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PyrosTweaksShared;

public static class PyrosTweaks
{
    public const string ModId = "pyrostweaks";

    /// <summary>The settings groups (settings.json), one per feature.</summary>
    public const string AutoLevelGems = "autoLevelGems", CosmeticTiers = "cosmeticTiers", Experience = "experience",
        FoulbornAffinity = "foulbornAffinity", GambleCharacterLevel = "gambleCharacterLevel", GenesisTree = "genesisTree",
        HidePhasingVisual = "hidePhasingVisual", PackScaling = "packScaling", PassiveMultiplier = "passiveMultiplier",
        StashLimits = "stashLimits";

    /// <summary>The client mod's folder (Client/Mods/pyrostweaks) from the LocalExile folder.</summary>
    public static string ClientModDir(string localExileRoot) => Path.Combine(localExileRoot, "Client", "Mods", ModId);

    /// <summary>The client tables the features replace: the client half builds them from the client's own stock tables
    /// into <see cref="BuiltDir"/> when the game starts, and they are served to the client from
    /// Client/Mods/pyrostweaks/files/ while their feature is on (both halves keep that in step).</summary>
    public static readonly IReadOnlyList<(string Feature, string Table)> ClientTables =
    [
        (CosmeticTiers, "Data/TieredMicrotransactions.datc64"),
        (FoulbornAffinity, "Data/StashTabAffinities.datc64"),
        (GenesisTree, "Data/PassiveSkills.datc64"),
        (HidePhasingVisual, "Data/BuffVisuals.datc64"),
    ];

    /// <summary>What the mod keeps from the client between starts (Client/Mods/.pyrostweaks): beside the client mod's
    /// folder, not in it, because installing the mod with Waypoint replaces that folder whole. The server half copies the
    /// kept tables into the fresh files/ before the client starts, so an update shows them at its first start. LECE does
    /// not serve a folder whose name starts with a dot.</summary>
    public static string KeptDir(string clientModDir) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(clientModDir).TrimEnd(Path.DirectorySeparatorChar))!, "." + ModId);

    /// <summary>Where the client half keeps the tables it builds (never game data in the mod's own files).</summary>
    public static string BuiltDir(string clientModDir) => Path.Combine(KeptDir(clientModDir), "built");

    /// <summary>Where LECE serves a table from (Client/Mods/pyrostweaks/files/, lower case as its overlay paths are).</summary>
    public static string OverlayPath(string clientModDir, string table) =>
        Path.Combine(clientModDir, "files", table.ToLowerInvariant().Replace('/', Path.DirectorySeparatorChar));

    /// <summary>Puts each table whose feature is on (<paramref name="wanted"/>) where the client reads it, and takes away
    /// the others. Returns one line per table for the log. A file is only written when its bytes differ.</summary>
    public static List<string> SyncClientTables(string tablesDir, string clientModDir, Func<string, bool> wanted)
    {
        var report = new List<string>();
        foreach (var (feature, table) in ClientTables)
        {
            string overlay = OverlayPath(clientModDir, table);
            string built = Path.Combine(tablesDir, table.Replace('/', Path.DirectorySeparatorChar));
            if (!wanted(feature))
            {
                if (File.Exists(overlay)) { File.Delete(overlay); report.Add($"{table} removed ({feature} is off)"); }
                continue;
            }
            if (!File.Exists(built))
            {
                report.Add($"{table} not built yet: the client half builds it at the next game start, and {feature} shows in the client from the start after");
                continue;
            }
            byte[] bytes = File.ReadAllBytes(built);
            if (File.Exists(overlay) && File.ReadAllBytes(overlay).AsSpan().SequenceEqual(bytes)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(overlay)!);
            File.WriteAllBytes(overlay + ".tmp", bytes);
            File.Move(overlay + ".tmp", overlay, overwrite: true);
            report.Add($"{table} served from the next game start");
        }
        return report;
    }
}

/// <summary>The settings as the client half reads them: the user's values (data/mods/pyrostweaks.json of the LocalExile
/// folder) over the defaults of the installed server half's settings.json (Mods/Binaries/pyrostweaks/).</summary>
public sealed class PyrosTweaksSettingsFile
{
    readonly JsonObject? _declared, _user;

    PyrosTweaksSettingsFile(JsonObject? declared, JsonObject? user) { _declared = declared; _user = user; }

    /// <summary>Whether the user's own file was there (else every value is a default).</summary>
    public bool HasUserValues => _user is not null;

    public static PyrosTweaksSettingsFile Read(string localExileRoot) => new(
        ReadObject(Path.Combine(localExileRoot, "Mods", "Binaries", PyrosTweaks.ModId, "settings.json"))?["settings"] as JsonObject,
        ReadObject(Path.Combine(localExileRoot, "data", "mods", PyrosTweaks.ModId + ".json")));

    /// <summary>The setting's value: the user's, else its declared default, else null.</summary>
    public JsonNode? Value(string group, string name)
    {
        if (Get(Get(_user, group) as JsonObject, name) is { } user) return user;
        return Get(Get(Get(Get(_declared, group) as JsonObject, "settings") as JsonObject, name) as JsonObject, "default");
    }

    /// <summary>The feature's "enabled" switch (off when nothing says otherwise, as its default is).</summary>
    public bool Enabled(string group) => Value(group, "enabled") is JsonValue v && v.TryGetValue(out bool on) ? on : false;

    public double? Number(string group, string name) => Value(group, name) is JsonValue v
        ? v.TryGetValue(out double d) ? d
        : v.TryGetValue(out string? s) && double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d) ? d
        : null : null;

    static JsonObject? ReadObject(string path)
    {
        try { return File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path), documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject : null; }
        catch (JsonException) { return null; }
    }

    /// <summary>A property by name, case ignored (as the server reads settings).</summary>
    static JsonNode? Get(JsonObject? obj, string name)
    {
        if (obj is null) return null;
        foreach (var (key, value) in obj)
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) return value;
        return null;
    }
}
