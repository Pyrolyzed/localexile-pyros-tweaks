using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Addresses;
using LocalExile.Client.Sdk.Raw;
using PyrosTweaksShared;

namespace PyrosTweaksClient;

/// <summary>
/// The client half of Ignore Level Requirements, for skill gems (from Foreknowledge's client half). The client works out a
/// gem's level requirement itself, from its own gem data, in <c>0x142476ac0</c> (RVA <c>0x2476ac0</c>, the same in 3.29.3c
/// and 3.29.3d): above the character's level it draws the gem red and refuses to socket it. A post-hook makes that
/// function answer 0. Items' level requirements come from the server with each item, so they need nothing here.
/// The setting is read once, when the game starts; while the feature is off nothing is hooked.
/// </summary>
static class IgnoreLevelRequirementsClient
{
    const string GemLevelRequirementSymbol = "items.gem_level_requirement";
    const ulong GemLevelRequirementRva = 0x2476AC0UL;
    // mov [rsp+8], rbx; push rdi; sub rsp, 0x80; mov rax, [rcx+8]
    const string GemLevelRequirementBytes = "48895c2408574881ec80000000488b41";

    public static void Load(IClientContext context, PyrosTweaksSettingsFile settings)
    {
        if (!settings.Enabled(PyrosTweaks.IgnoreLevelRequirements))
        {
            context.Logger.Info("Ignore Level Requirements: off.");
            return;
        }
        var addresses = context.Addresses;
        nint target;
        string bytes = GemLevelRequirementBytes;
        if (addresses.TryGetEntry(GemLevelRequirementSymbol, out AddressEntry? entry) && entry is { IsVerified: true }
            && addresses.TryResolveAddress(GemLevelRequirementSymbol, out nint resolved) && resolved != nint.Zero)
        {
            target = resolved;
            if (!string.IsNullOrWhiteSpace(entry.ExpectedBytes)) bytes = entry.ExpectedBytes;
        }
        else if (addresses.Build is ClientBuildId.Build3293d or ClientBuildId.Build3293c && addresses.ImageBase != nint.Zero)
            target = unchecked((nint)((ulong)addresses.ImageBase + GemLevelRequirementRva));
        else
        {
            context.Logger.Warn($"Ignore Level Requirements: unsupported client build '{addresses.BuildVersion}'; gems keep their level requirements in the client.");
            return;
        }

        try
        {
            context.TrackDisposable(context.Raw.InstallHookChain(target, bytes, HookPhase.Post, call => call.ReturnValue = 0));
            context.Logger.Info($"Ignore Level Requirements: gem level requirement hook armed at 0x{(ulong)target:X} ({addresses.BuildVersion}).");
        }
        catch (Exception ex)
        {
            context.Logger.Error("Ignore Level Requirements: could not hook the gem level requirement; gems keep it in the client.", ex);
        }
    }
}
