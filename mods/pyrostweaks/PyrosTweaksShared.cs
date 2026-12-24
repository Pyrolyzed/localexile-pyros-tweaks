// Pyro's Tweaks: what the server half and the client half (Client/) both need. Both compile this file, so the mod id,
// the settings file and the client tables they share cannot drift apart.
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PyrosTweaksShared;

public static partial class PyrosTweaks
{
    /// <summary>The settings groups (settings.json), one per feature.</summary>
    public const string AutoLevelGems = "autoLevelGems", CosmeticTiers = "cosmeticTiers", Experience = "experience",
        FoulbornAffinity = "foulbornAffinity", GambleCharacterLevel = "gambleCharacterLevel", GemPicker = "gemPicker", GenesisTree = "genesisTree",
        HidePhasingVisual = "hidePhasingVisual", IgnoreLevelRequirements = "ignoreLevelRequirements", JewelRadius = "jewelRadius", MapReveal = "mapReveal", PackScaling = "packScaling", PassiveMultiplier = "passiveMultiplier",
        RestoredNerfs = "restoredNerfs", StashLimits = "stashLimits";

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
        (JewelRadius, JewelRadiusRules.Table),
        (RestoredNerfs, "Data/GrantedEffectStatSetsPerLevel.datc64"),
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
    public static List<string> SyncClientTables(string tablesDir, string clientModDir, Func<string, bool> wanted, string passiveFingerprint)
    {
        var report = new List<string>();
        foreach (var (feature, table) in ClientTables)
        {
            if (table == PassiveTable) continue;   // SyncPassiveTables, below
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
        report.AddRange(SyncPassiveTables(tablesDir, clientModDir, wanted(GenesisTree), passiveFingerprint));
        return report;
    }

    /// <summary>Jewel Radius' three sizes, as the settings have them.</summary>
    public static int[] JewelRadii(PyrosTweaksSettingsFile settings)
    {
        // A number the settings do not allow is the game's own, as the server reads it.
        double Size(int i) => settings.Value(JewelRadius, JewelRadiusRules.Keys[i]) is JsonValue v && v.GetValueKind() == JsonValueKind.Number
            && v.TryGetValue(out double number) && number is >= JewelRadiusRules.Least and <= JewelRadiusRules.Most and var size
            && Math.Floor(size) == size ? size : JewelRadiusRules.Stock[i];
        return JewelRadiusRules.Sizes(Size(0), Size(1), Size(2));
    }

    /// <summary>Puts the current sizes into the kept table of radii, so that a changed size is there at the next game start
    /// instead of the one after. False when there is none yet or it has them.</summary>
    public static bool UpdateJewelRadii(string tablesDir, PyrosTweaksSettingsFile settings)
    {
        string path = Path.Combine(tablesDir, JewelRadiusRules.Table.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path)) return false;
        byte[] table = File.ReadAllBytes(path), changed = JewelRadiusRules.WithSizes(table, JewelRadii(settings));
        if (table.AsSpan().SequenceEqual(changed)) return false;
        File.WriteAllBytes(path + ".tmp", changed);
        File.Move(path + ".tmp", path, overwrite: true);
        return true;
    }

    public const string PassiveTable = "Data/PassiveSkills.datc64";

    /// <summary>The client's language folders under Data/ ("" for English).</summary>
    public static readonly string[] Languages = ["", "French/", "German/", "Japanese/", "Korean/", "Portuguese/", "Russian/",
        "Spanish/", "Thai/", "Traditional Chinese/", "Simplified Chinese/"];

    /// <summary>A table's virtual path in a language ("" or "French/").</summary>
    public static string InLanguage(string table, string language) => table.Replace("Data/", "Data/" + language, StringComparison.Ordinal);

    /// <summary>Where the client half keeps the passive tables the client should read (Genesis Tree, Restored Nerfs and
    /// Passive Multiplier applied), with the settings they were made with (<see cref="PassiveFingerprintFile"/>).</summary>
    public static string PassiveDir(string clientModDir) => Path.Combine(KeptDir(clientModDir), "passive");

    public static string PassiveFingerprintFile(string clientModDir) => Path.Combine(PassiveDir(clientModDir), "settings.txt");

    /// <summary>Where a passive table of <see cref="PassiveDir"/> is kept.</summary>
    public static string KeptPassivePath(string clientModDir, string language) =>
        Path.Combine(PassiveDir(clientModDir), InLanguage(PassiveTable, language).Replace('/', Path.DirectorySeparatorChar));

    /// <summary>The passive tables (every language) where LECE serves them from the client's first read: the client half's
    /// finished ones while they were made with the current settings (<paramref name="fingerprint"/>), else Genesis Tree's
    /// English one while it is <paramref name="genesis"/>, else none. Since LECE 1.8 the client reads PassiveSkills before
    /// client mods load, so a copy served only from the client half's Load comes too late.</summary>
    public static List<string> SyncPassiveTables(string tablesDir, string clientModDir, bool genesis, string fingerprint)
    {
        var report = new List<string>();
        string stamp = PassiveFingerprintFile(clientModDir);
        bool current = File.Exists(stamp) && File.ReadAllText(stamp) == fingerprint;
        foreach (string language in Languages)
        {
            string table = InLanguage(PassiveTable, language);
            string overlay = OverlayPath(clientModDir, table);
            string? source = current && File.Exists(KeptPassivePath(clientModDir, language)) ? KeptPassivePath(clientModDir, language)
                : language.Length == 0 && genesis ? Path.Combine(tablesDir, table.Replace('/', Path.DirectorySeparatorChar)) : null;
            if (source is null || !File.Exists(source))
            {
                if (File.Exists(overlay)) { File.Delete(overlay); report.Add($"{table} removed"); }
                continue;
            }
            byte[] bytes = File.ReadAllBytes(source);
            if (File.Exists(overlay) && File.ReadAllBytes(overlay).AsSpan().SequenceEqual(bytes)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(overlay)!);
            File.WriteAllBytes(overlay + ".tmp", bytes);
            File.Move(overlay + ".tmp", overlay, overwrite: true);
            report.Add($"{table} served from the next game start ({(source == KeptPassivePath(clientModDir, language) ? "multiplied" : "Genesis Tree")})");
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

    /// <summary>A setting outside the groups, as text.</summary>
    public string? Text(string name) =>
        (Get(_user, name) ?? Get(Get(_declared, name) as JsonObject, "default")) is JsonValue v && v.TryGetValue(out string? text) ? text : null;

    /// <summary>What the passive tables depend on: every value of the Passive Multiplier, Genesis Tree and Restored Nerfs
    /// groups. Both halves compute it from the same files, so the server half knows whether the client half's finished
    /// passive tables still fit the settings.</summary>
    public string PassiveFingerprint()
    {
        var parts = new List<string>();
        foreach (string group in new[] { PyrosTweaks.PassiveMultiplier, PyrosTweaks.GenesisTree, PyrosTweaks.RestoredNerfs })
        {
            var keys = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (key, _) in Get(Get(_declared, group) as JsonObject, "settings") as JsonObject ?? []) keys.Add(key);
            foreach (var (key, _) in Get(_user, group) as JsonObject ?? []) keys.Add(key);
            foreach (string key in keys) parts.Add($"{group}.{key}={Value(group, key)?.ToJsonString() ?? "null"}");
        }
        return string.Join("\n", parts);
    }

    /// <summary>The feature's "enabled" switch (off when nothing says otherwise, as its default is).</summary>
    public bool Enabled(string group) => Value(group, "enabled") is JsonValue v && v.TryGetValue(out bool on) ? on : false;

    /// <summary>A feature's own on/off option, off while the feature is.</summary>
    public bool On(string group, string name) =>
        Enabled(group) && Value(group, name) is JsonValue v && v.TryGetValue(out bool on) && on;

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
