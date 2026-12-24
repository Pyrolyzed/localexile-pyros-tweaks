// Gem Picker's messages, compiled into both halves so they cannot drift.
//
// Client to server: a C→S 0x02ca ruleset action (u8 row, compact length, bytes) with a JSON request. Server to client:
// ruleset data (S→C 0x02c9) with a JSON answer. Row 0xf7 is no stock ruleset; a client without the mod drops it.
// Requests: hello (the client half is there and its window can be drawn), take (id, n: the gem of an offer), close (id).
// Answers: offer (id, gem, same, gems: name, of, own, about), done (id), failed (id).
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PyrosTweaksShared;

public static class GemPickerWire
{
    public const ushort RequestOpcode = 0x02ca;
    public const byte Row = 0xf7;
    /// <summary>Halves that differ do not talk: the game's own craft is used.</summary>
    public const int Version = 1;
    public const int MaxBytes = 60_000;

    /// <summary>A 0x02ca payload after the opcode.</summary>
    public static byte[] Request(JsonObject request)
    {
        byte[] json = Bytes(request);
        int n = json.Length;
        if (n >= 0x4000) throw new ArgumentOutOfRangeException(nameof(request), n, "too long for a request");
        byte[] length = n < 0x80 ? [(byte)n] : [(byte)(0x80 | n >> 8), (byte)n];
        return [Row, .. length, .. json];
    }

    public static byte[] Bytes(JsonObject message) => JsonSerializer.SerializeToUtf8Bytes(message);

    public static JsonObject? Read(ReadOnlySpan<byte> json)
    {
        try { return JsonNode.Parse(json, documentOptions: new() { MaxDepth = 8 }) as JsonObject; }
        catch (JsonException) { return null; }
    }

    public static string Text(JsonObject o, string key)
    {
        try { return At(o, key) is { } v && v.TryGetValue(out string? s) ? s : ""; }
        catch (InvalidOperationException) { return ""; }   // half a surrogate pair
    }

    public static int Int(JsonObject o, string key) => At(o, key) is { } v && v.TryGetValue(out int i) ? i : -1;
    public static bool Flag(JsonObject o, string key) => At(o, key) is { } v && v.TryGetValue(out bool b) && b;

    // A repeated key throws the first time an object is read.
    static JsonValue? At(JsonObject o, string key)
    {
        try { return o[key] as JsonValue; }
        catch (ArgumentException) { return null; }
    }
}
