using AutoLevelGemsShared;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using PyrosTweaksShared;

namespace PyrosTweaksClient;

/// <summary>
/// The client half of Pyro's Tweaks. It reads the mod's settings once, when the game starts (the server half's
/// data/mods/pyrostweaks.json over its settings.json), and runs the client parts of the features that are on:
/// Auto-Level Gems' Shift+click message and Passive Multiplier's tree tooltips. The replaced client tables (Cosmetic
/// Tiers, Foulborn Affinity, Genesis Tree) are files the server half puts in this mod's files/ folder, which LECE serves.
/// </summary>
public sealed class PyrosTweaksClientMod : IClientMod
{
    public void Load(IClientContext context)
    {
        PyrosTweaksSettingsFile settings;
        try
        {
            // The client half lives in <LocalExile>/Client/Mods/pyrostweaks/.
            settings = PyrosTweaksSettingsFile.Read(Path.GetFullPath(Path.Combine(context.ModDirectory, "..", "..", "..")));
        }
        catch (Exception ex)
        {
            context.Logger.Error("Pyro's Tweaks: could not read the settings; the client parts are off.", ex);
            return;
        }

        if (settings.Enabled(PyrosTweaks.AutoLevelGems)) LoadAutoLevelGems(context);
        else context.Logger.Info("Auto-Level Gems: off.");

        // Also while off: it takes its masteries' tooltip table back to the game's.
        PassiveMultiplierClient.Load(context, settings);
    }

    public void Unload() { }

    /// <summary>The gem level-up click (C→S 0x31) carries no modifier keys, so on every Shift+left-click this tells the
    /// server that Shift was held. The message is queued before the game handles the click, so the server reads it
    /// before the 0x31 the click may send. The click itself still reaches the game unchanged.</summary>
    static void LoadAutoLevelGems(IClientContext context)
    {
        try
        {
            context.TrackDisposable(context.Game.Input.OnMouse(args =>
            {
                if (args.Kind != InputEventKind.Down || args.Button != MouseButton.Left) return;
                if ((args.Modifiers & KeyModifiers.Shift) == 0 || args.IsTextInputFocused) return;
                try { context.Net.SendRaw(AutoLevelGemsWire.RulesetActionOpcode, AutoLevelGemsWire.ShiftClickPayload()); }
                catch (Exception ex) { context.Logger.Warn($"Auto-Level Gems: could not send the Shift+click: {ex.Message}"); }
            }));
            context.Logger.Info("Auto-Level Gems: client half loaded.");
        }
        catch (Exception ex)
        {
            context.Logger.Error("Auto-Level Gems: the client half failed; the game is unchanged.", ex);
        }
    }
}
