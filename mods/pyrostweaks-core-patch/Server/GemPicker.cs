// Pyro's Tweaks, Gem Picker: transfiguring a gem at the Divine Font (the same gem's transfigured version, or a random one
// of its colour) opens a list of every transfigured gem of its colour in the client half's window (Client/GemPickerClient.cs),
// and the one chosen is what the gem becomes. Closing the list costs nothing.
//
// GameHooks.GemTransfiguration comes with core-patch/item-roll-hooks-2.patch; its Commit checks again that the font is
// open, the use is there and the gem is still in it. A client without the client half never says hello, and gets the
// game's own craft.
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using PyrosTweaksShared;

public sealed class GemPickerTweak : ITweak
{
    sealed class State
    {
        public readonly Lock Gate = new();
        public GemTransfigurationOffer? Offer;
        public IReadOnlyList<Item> Shown = [];
        public int Id;
        public bool Busy;
    }

    // Who has the client half is kept with the area, by connection: it says hello once per area, and a reload of this mod
    // (any saved setting) must not forget it.
    static string Key(Player player) => $"pyrostweaks.gempicker.{Client.For(player).ConnectionId}";

    readonly ConditionalWeakTable<Player, State> _states = new();
    IDisposable? _ruleset;
    Action<string> _log = _ => { };

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        _log = mod.Log;
        _ruleset = Client.OnRuleset(mod.Manifest.Id, GemPickerWire.Row, OnRequest);
        GameHooks.GemTransfiguration.Add(mod.Manifest.Id, Offer);
        mod.Log("Gem Picker: loaded.");
    }

    public void Dispose() => _ruleset?.Dispose();

    bool Offer(Player player, GemTransfigurationOffer offer)
    {
        if (player.Instance?.ContentState.ContainsKey(Key(player)) != true)
        {
            _log($"Gem Picker: no window at {player.Character.Name}'s client, so the font works as usual. It needs LECE, DirectX 12 or Vulkan, and a game start with Gem Picker on.");
            return false;
        }
        var (state, channel) = (_states.GetValue(player, _ => new State()), Client.For(player));
        int id;
        var items = Game.ItemsFor(player);
        var shown = offer.Results.Select(r => (r.Item, r.CraftResult, Name: items.GemName(r.Item)))
            .OrderBy(r => r.Name, StringComparer.Ordinal).ToList();
        lock (state.Gate)
        {
            if (state.Busy) return false;
            (state.Offer, state.Shown, id) = (offer, [.. shown.Select(r => r.Item)], ++state.Id);
        }
        byte[] Message(bool about) => GemPickerWire.Bytes(new()
        {
            ["a"] = "offer", ["id"] = id, ["gem"] = items.GemName(offer.Source), ["same"] = offer.SameGem,
            ["gems"] = new JsonArray([.. shown.Select(r => (JsonNode)new JsonObject
            {
                ["name"] = r.Name, ["of"] = items.ByHash(r.Item.TypeHash)?.Name ?? "", ["own"] = r.CraftResult,
                ["about"] = about ? About(r.Name) : "",
            })]),
        });
        byte[] message = Message(about: true);
        if (message.Length > GemPickerWire.MaxBytes) message = Message(about: false);
        if (message.Length > GemPickerWire.MaxBytes) return false;
        _ = Send(channel, message, $"Gem Picker: {shown.Count} gems for {items.GemName(offer.Source)}");
        return true;
    }

    async Task Send(IClientChannel channel, byte[] message, string? log = null)
    {
        try { await channel.SendRuleset(GemPickerWire.Row, message, log); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { _log($"Gem Picker: not sent: {ex.Message}"); }
    }

    async Task<bool> OnRequest(IClientChannel channel, ReadOnlyMemory<byte> payload)
    {
        if (GemPickerWire.Read(payload.Span) is not { } request) return true;
        var player = channel.Player;
        string what = GemPickerWire.Text(request, "q");
        if (what == "hello")
        {
            if (GemPickerWire.Int(request, "v") != GemPickerWire.Version)
            {
                _log("Gem Picker: the client half is another version; restart the game. Until then the font works as usual.");
                return true;
            }
            if (player.Instance is { } area) area.ContentState[Key(player)] = "";
            return true;
        }
        var state = _states.GetValue(player, _ => new State());
        int id = GemPickerWire.Int(request, "id"), at = GemPickerWire.Int(request, "n");
        GemTransfigurationOffer? offer = null;
        Item chosen = null!;
        lock (state.Gate)
        {
            if (state.Busy) return true;   // the take that runs answers
            if (state.Offer is { } open && state.Id == id)
            {
                if (what == "close") { (state.Offer, state.Shown) = (null, []); return true; }
                if (what == "take" && at >= 0 && at < state.Shown.Count) (offer, chosen, state.Busy) = (open, state.Shown[at], true);
            }
        }
        if (offer is null)
        {
            // A window from before a reload: its offer is gone.
            if (what == "take") await Send(channel, GemPickerWire.Bytes(new() { ["a"] = "failed", ["id"] = id }));
            return true;
        }
        bool taken = false;
        try { taken = await offer.Commit(chosen); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { _log($"Gem Picker: the gem was not changed: {ex}"); }
        finally { lock (state.Gate) (state.Busy, state.Offer, state.Shown) = (false, null, []); }
        if (taken) _log($"Gem Picker: {player.Character.Name} chose {Game.ItemsFor(player).GemName(chosen)}.");
        await Send(channel, GemPickerWire.Bytes(new() { ["a"] = taken ? "done" : "failed", ["id"] = id }));
        return true;
    }

    // What each skill does, by its name, from the client's own table.
    static readonly Lazy<Dictionary<string, string>> Abouts = new(() =>
    {
        var about = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in ClientTables.TableOrEmpty("ActiveSkills"))
            if (row.Text("DisplayedName") is { Length: > 0 } name && row.Text("Description") is { Length: > 0 } text) about.TryAdd(name, text);
        return about;
    });

    static string About(string name) => Abouts.Value.GetValueOrDefault(name) ?? "";
}
