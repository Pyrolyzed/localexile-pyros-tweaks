using System.Text.Json.Nodes;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using PyrosTweaksShared;

namespace PyrosTweaksClient;

/// <summary>Gem Picker's window: the transfigured gems a craft at the Divine Font offers, to choose one from. The server half
/// sends the list and makes the change (<see cref="GemPickerWire"/>). All of it runs on the game's thread.</summary>
public sealed class GemPickerClient(Action<JsonObject> send, Theme theme, Action<string> warn)
{
    sealed record Gem(int At, string Name, string Of, bool Own, string About);

    const int Escape = 0x1B, PatienceMs = 6000;

    readonly List<Gem> _gems = [];
    bool _open, _focus, _same, _greet;
    int _id;
    int? _chosen;
    string _source = "", _filter = "", _problem = "";
    long _openedAt;
    long? _askedAt;

    /// <summary>Open, and for long enough that no press from before it can still be held.</summary>
    bool KeepsClicks => _open && Environment.TickCount64 - _openedAt > 700;

    public static void Load(IClientContext context, PyrosTweaksSettingsFile settings)
    {
        if (!settings.Enabled(PyrosTweaks.GemPicker)) { context.Logger.Info("Gem Picker: off."); return; }
        try
        {
            string? font = Texts.Chinese ? ChineseFont() : null;
            if (Texts.Chinese && font is null)
            {
                context.Logger.Warn("Gem Picker: no font with Chinese letters was found, so its window is in English.");
                Texts.Chinese = false;
            }
            void Send(JsonObject request) => context.Net.SendRaw(GemPickerWire.RequestOpcode, GemPickerWire.Request(request));
            var overlay = context.Game.Overlay;
            var picker = new GemPickerClient(Send, new Theme(overlay, font), context.Logger.Warn);
            context.TrackDisposable(context.Game.PacketObserver.ObserveRulesetPackets(GemPickerWire.Row, packet =>
            {
                if (packet.Direction == PacketDirection.ClientToServer) return;
                byte[] json = packet.Payload.ToArray();
                context.Scheduler.RunOnGameThread(() =>
                {
                    try { if (GemPickerWire.Read(json) is { } answer) picker.Receive(answer); }
                    catch (Exception ex) { context.Logger.Error("Gem Picker: an answer could not be read.", ex); }
                });
            }));
            // Every area joined shakes hands again, and its server has to know that there is a window here.
            Action<LocalExile.Client.Sdk.Protocol.ServerHandshake> joined = _ => context.Scheduler.RunOnGameThread(() =>
            {
                (picker._open, picker._greet) = (false, true);
            });
            context.TrackDisposable(overlay.RegisterRenderer("pyrostweaks.gempicker", picker.Draw, priority: 30, drawWhenHidden: true));
            var guard = new MouseGuard(() => picker.KeepsClicks && overlay.GetState().WantCaptureMouse, context.Game.Input.IsMouseButtonDown);
            context.TrackDisposable(context.Game.Input.OnMouse(guard.On, priority: int.MinValue, allowWhenTextInputFocused: true));
            context.TrackDisposable(context.Game.Input.OnKey(picker.OnKey, priority: int.MinValue, allowWhenTextInputFocused: true));
            context.Net.HandshakeCompleted += joined;
            context.TrackDisposable(new Undo(() => context.Net.HandshakeCompleted -= joined));
            context.Logger.Info("Gem Picker: client half loaded.");
        }
        catch (Exception ex)
        {
            context.Logger.Error("Gem Picker: the client half failed; the Divine Font works as usual.", ex);
        }
    }

    sealed class Undo(Action action) : IDisposable
    {
        public void Dispose() => action();
    }

    /// <summary>A Windows font with Simplified Chinese, or null.</summary>
    static string? ChineseFont()
    {
        string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        if (fonts.Length == 0) fonts = @"C:\Windows\Fonts";
        return new[] { "msyh.ttc", "msyh.ttf", "simhei.ttf", "Deng.ttf", "simsun.ttc", "NotoSansSC-VF.ttf" }.Select(f => Path.Combine(fonts, f)).FirstOrDefault(File.Exists);
    }

    // Escape puts the list away before it closes the font.
    void OnKey(KeyEventArgs e)
    {
        if (!_open || e.VirtualKey != Escape || !e.IsDown) return;
        e.Handled = true;
        if (!e.IsRepeat) Close();
    }

    void Close()
    {
        _open = false;
        Ask(new() { ["q"] = "close", ["id"] = _id });
    }

    bool Ask(JsonObject request)
    {
        try { send(request); return true; }
        catch (Exception ex) { _problem = Texts.Of("Not sent: {0}", ex.Message); return false; }
    }

    void Receive(JsonObject answer)
    {
        int id = GemPickerWire.Int(answer, "id");
        switch (GemPickerWire.Text(answer, "a"))
        {
            case "offer":
                (_id, _source, _same) = (id, GemPickerWire.Text(answer, "gem"), GemPickerWire.Flag(answer, "same"));
                _gems.Clear();
                foreach (var gem in (answer["gems"] as JsonArray ?? []).OfType<JsonObject>())
                    _gems.Add(new(_gems.Count, GemPickerWire.Text(gem, "name"), GemPickerWire.Text(gem, "of"), GemPickerWire.Flag(gem, "own"), GemPickerWire.Text(gem, "about")));
                (_filter, _problem, _chosen, _askedAt) = ("", "", null, null);
                if (!_open) _openedAt = Environment.TickCount64;
                (_open, _focus) = (true, true);
                break;
            case "done" when id == _id: _open = false; break;
            case "failed" when id == _id:
                (_askedAt, _chosen) = (null, null);
                _gems.Clear();
                _problem = Texts.Of("The gem was not changed. Put it into the font again and choose the craft once more.");
                break;
        }
    }

    void Draw(IOverlayDraw d)
    {
        // LECE calls this without a graphics backend too (DirectX 11). Said only once there is one, so that a client that can
        // draw no windows keeps the game's own craft.
        if (_greet && d.State.IsInitialized)
        {
            _greet = false;
            if (!Ask(new() { ["q"] = "hello", ["v"] = GemPickerWire.Version })) warn($"Gem Picker: could not reach the server. {_problem}");
        }
        if (!_open) return;
        float s = Math.Max(0.5f, d.Scale), wide = d.State.DisplayWidth, high = d.State.DisplayHeight;
        if (_askedAt is { } since && Environment.TickCount64 - since > PatienceMs) (_askedAt, _problem) = (null, Texts.Of("The server did not answer."));
        d.SetNextWindowPos((wide - 620 * s) / 2, high * 0.12f);
        d.SetNextWindowSize(Math.Min(620 * s, wide * 0.9f), Math.Min(760 * s, high * 0.76f));
        d.SetNextWindowSizeConstraints(Math.Min(440 * s, wide * 0.9f), Math.Min(320 * s, high * 0.5f), 4000 * s, 4000 * s);
        d.SetNextWindowBgAlpha(1f);
        bool open = true;
        theme.Push(d, s);
        d.BeginWindow($"{Texts.Of("Choose a transfigured gem")}###pyrostweaks.gempicker", ref open, OverlayWindowFlags.NoCollapse);
        theme.Begin(d);
        d.TextWrapped(_problem.Length > 0 ? _problem
            : _same ? Texts.Of("{0} becomes the gem you choose. Its own transfigured versions are first.", _source)
            : Texts.Of("{0} becomes the gem you choose.", _source), _problem.Length > 0 ? Theme.Red : Theme.Grey);
        if (_focus) { d.SetKeyboardFocusHere(); _focus = false; }
        d.SetNextItemWidth(-1);
        d.InputText("###filter", ref _filter, Texts.Of("Type part of the name"), 80);
        d.BeginChild("gems", 0, -48 * s, OverlayChildFlags.Borders);
        d.BeginDisabled(_askedAt is not null);
        string[] words = _filter.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var shown = _gems.Where(g => words.All(w => g.Name.Contains(w, StringComparison.OrdinalIgnoreCase) || g.Of.Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        foreach (var part in _same ? [.. shown.Where(g => g.Own), .. shown.Where(g => !g.Own)] : shown)
        {
            if (d.Selectable($"{Theme.Plain(part.Name)}###gem{part.At}", _chosen == part.At)) _chosen = part.At;
            Theme.Help(d, part.About);
        }
        if (shown.Count == 0 && _gems.Count > 0) d.TextWrapped(Texts.Of("No gem has that in its name."), Theme.Grey);
        d.EndDisabled();
        d.EndChild();
        d.BeginDisabled(_askedAt is not null || _chosen is null);
        if (Theme.Main(d, $"{Texts.Of("Transfigure")}###take", 160 * s) && _chosen is { } at)
        {
            _problem = "";
            if (Ask(new() { ["q"] = "take", ["id"] = _id, ["n"] = at })) _askedAt = Environment.TickCount64;
        }
        d.EndDisabled();
        d.SameLine();
        if (d.Button($"{Texts.Of("Cancel")}###cancel", 120 * s)) open = false;
        if (_chosen is { } picked && picked < _gems.Count) { d.SameLine(); Theme.Label(d, _gems[picked].Name, "picked", Theme.Yellow); }
        theme.End(d);
        d.EndWindow();
        theme.Pop(d);
        if (!open) Close();
    }
}
