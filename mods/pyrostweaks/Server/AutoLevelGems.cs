// Pyro's Tweaks, Auto-Level Gems: Shift+click a gem's level-up "+" and that gem levels up by itself from then on, whenever it is ready.
// Locking the gem (right-click the "+") stops it; Shift+click the "+" of a marked gem (shown when it cannot level yet)
// unmarks it; /autolevel lists or clears the marks.
//
// The click (Câ†’S 0x31) carries no modifier keys, so the client half (Client/) sends a Shift+click message (a 0x02ca
// ruleset action, AutoLevelGemsWire) just before the game handles the click. GameEvents.GemLevelUpClicked comes with the
// core patch in core-patch/ (gem-level-up-clicked-hook.patch). A mark is the gem's slot (inventory id), socket and gem type, saved per character: item ids
// change at every login, so they cannot be kept.
using System.Runtime.CompilerServices;
using AutoLevelGemsShared;
using GameServer.Core.Protocol.Instance;
using PyrosTweaksShared;

public sealed class AutoLevelGemsTweak : ITweak
{
    const string SaveKey = "autolevelgems.marks";
    const long ShiftWindowMs = 1500;     // a Shift+click counts for the next gem click within this time
    const double CheckSeconds = 0.5;      // how often marked gems are checked
    const double NextGemSeconds = 0.25;   // the wait after a level-up: each recomputes the player's stats and skills (~50 ms), so one a check
    const byte LockedFlag = 4;            // GemFlags bit the right-click lock sets

    sealed class State
    {
        public readonly Lock Gate = new();
        public long? ShiftClickAt;         // null: no Shift+click is waiting for its gem click
        public HashSet<Mark>? Marks;      // null until read from the character's saved data
        public double UntilCheck = CheckSeconds;
        public Mark? Last;                // the gem levelled last: the next check starts after it, so every ready gem gets its turn
    }

    readonly record struct Mark(uint InventoryId, uint Socket, uint GemType)
    {
        public override string ToString() => $"{InventoryId}:{Socket}:{GemType}";
        public static Mark? Parse(string text) => text.Split(':') is [var a, var b, var c]
            && uint.TryParse(a, out var inv) && uint.TryParse(b, out var socket) && uint.TryParse(c, out var type)
            ? new Mark(inv, socket, type) : null;
    }

    readonly ConditionalWeakTable<Player, State> _states = new();
    IDisposable? _ruleset;
    Action<string> _log = _ => { };

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        string id = mod.Manifest.Id;
        _log = mod.Log;

        _ruleset = Client.OnRuleset(id, AutoLevelGemsWire.RulesetRow, (channel, payload) =>
        {
            if (payload.Length != 1 || payload.Span[0] != AutoLevelGemsWire.ShiftClick) return Task.FromResult(false);
            var state = StateOf(channel.Player);
            lock (state.Gate) state.ShiftClickAt = Environment.TickCount64;
            return Task.FromResult(true);
        });

        GameEvents.GemLevelUpClicked.Add(id, OnGemClicked);
        GameEvents.AreaTick.Add(id, GameEvents.Always(Tick));
        GameEvents.Command(id, "autolevel", Texts.Of("/autolevel [clear]: lists the gems that level up by themselves, or unmarks them all"),
            OnCommand, "clear");
        mod.Log("Auto-Level Gems: loaded.");
    }

    public void Dispose() => _ruleset?.Dispose();

    State StateOf(Player player) => _states.GetValue(player, _ => new State());

    HashSet<Mark> MarksOf(Player player, State state)
    {
        if (state.Marks is { } marks) return marks;
        marks = [];
        var saved = Program.WorldOf(player).CharacterData.Get(SaveKey);
        foreach (var part in (saved ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
            if (Mark.Parse(part) is { } mark) marks.Add(mark);
        return state.Marks = marks;
    }

    static void Save(Player player, HashSet<Mark> marks)
    {
        string text = string.Join(';', marks.Select(m => m.ToString()));
        Program.WorldOf(player).CharacterData.Change(SaveKey, _ => text);
    }

    static Item? GemAt(Player player, uint inventoryId, uint socket, out InventoryItem? host)
    {
        host = null;
        if (PlayerInventories.Row(inventoryId) is not byte row) return null;
        // Gems level from worn items only, and a worn slot holds one item.
        var items = Game.ItemsOf(player).Items(row);
        host = items.Count == 1 ? items[0] : null;
        if (host?.Item is not { } item || socket >= item.Sockets.Count) return null;
        return item.Sockets[(int)socket].Gem;
    }

    async Task OnGemClicked(Player player, InstanceItems.SocketGem click)
    {
        var state = StateOf(player);
        bool shift;
        lock (state.Gate)
        {
            shift = state.ShiftClickAt is { } at && Environment.TickCount64 - at <= ShiftWindowMs;
            state.ShiftClickAt = null;  // one Shift+click marks one gem
        }
        if (!shift) return;

        if (PlayerInventories.Row(click.InventoryId) is not byte row) return;
        var host = Game.ItemsOf(player).Items(row).FirstOrDefault(i => i.Id == click.ItemId);
        if (host?.Item is not { } item || click.Socket >= item.Sockets.Count || item.Sockets[(int)click.Socket].Gem is not { } gem) return;

        var mark = new Mark(click.InventoryId, click.Socket, gem.TypeHash);
        bool added;
        lock (state.Gate)
        {
            var marks = MarksOf(player, state);
            added = marks.Add(mark);
            if (!added) marks.Remove(mark);
            Save(player, marks);
        }
        string name = Game.ItemsFor(player).GemName(gem);
        await Reply(player, Texts.Of(added ? "{0} now levels up by itself." : "{0} no longer levels up by itself.", name));
        _log($"Auto-Level Gems: {name} (inventory {click.InventoryId} socket {click.Socket}) {(added ? "marked" : "unmarked")}");
    }

    async Task Tick(Player player, double seconds)
    {
        var state = StateOf(player);
        List<Mark> marks;
        lock (state.Gate)
        {
            state.UntilCheck -= seconds;
            if (state.UntilCheck > 0) return;
            state.UntilCheck = CheckSeconds;
            var all = MarksOf(player, state);
            if (all.Count == 0) return;
            marks = [.. all];
            int next = state.Last is { } last ? marks.IndexOf(last) + 1 : 0;
            marks = [.. marks.Skip(next), .. marks.Take(next)];
        }

        foreach (var mark in marks)
        {
            // Another gem (or none) in that socket: the mark waits for its gem to come back.
            if (GemAt(player, mark.InventoryId, mark.Socket, out var host) is not { } gem || gem.TypeHash != mark.GemType || host is null) continue;
            string name = Game.ItemsFor(player).GemName(gem);
            if ((gem.GemFlags & LockedFlag) != 0)
            {
                lock (state.Gate)
                {
                    var all = MarksOf(player, state);
                    if (all.Remove(mark)) Save(player, all);
                }
                await Reply(player, Texts.Of("{0} is locked and no longer levels up by itself.", name));
                continue;
            }
            // Ready (a full experience bar) and allowed (level and attribute requirements): what the "+" would do.
            if (!Game.GemLevelUpReady(player, gem) || Game.NextGemLevel(player, gem, out _) is null) continue;
            lock (state.Gate)
            {
                state.Last = mark;
                state.UntilCheck = NextGemSeconds;
            }
            await Game.LevelUpGem(player, new InstanceItems.SocketGem(mark.InventoryId, host.Id, mark.Socket));
            return;
        }
    }

    async Task OnCommand(Player player, string[] args)
    {
        var state = StateOf(player);
        List<Mark> marks;
        lock (state.Gate)
        {
            var all = MarksOf(player, state);
            marks = [.. all];
            if (args is ["clear", ..])
            {
                all.Clear();
                Save(player, all);
            }
        }
        if (args is ["clear", ..])
        {
            await Reply(player, Texts.Of("Unmarked {0} gem(s).", marks.Count));
            return;
        }
        if (marks.Count == 0)
        {
            await Reply(player, Texts.Of("No gem levels up by itself. Shift+click a gem's level-up arrow to mark it."));
            return;
        }
        foreach (var mark in marks)
        {
            var gem = GemAt(player, mark.InventoryId, mark.Socket, out _);
            string what = gem is not null && gem.TypeHash == mark.GemType
                ? Game.ItemsFor(player).GemName(gem)
                : Texts.Of("(gem not in that socket now)");
            await Reply(player, Texts.Of("{0}: inventory {1}, socket {2}", what, mark.InventoryId, mark.Socket));
        }
    }

    static Task Reply(Player player, string text) => player.Commands?.Reply(text) ?? Task.CompletedTask;
}
