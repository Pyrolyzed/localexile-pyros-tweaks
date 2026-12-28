// Pyro's Tweaks, Socket Bias: how many sockets items get, how many of them are linked and how many are coloured, on new
// items and from Jeweller's Orbs, Orbs of Fusing and Chromatic Orbs.
//
// The bias is Modifier Bias' tier bias (ItemRollBiasTweak.Reweigh): with b > 0 the game's own chance t of "this many or more"
// becomes t^(1 - b), so 0 changes nothing, 0.5 makes a 1% chance 10%, and at 1 only the most is left. b < 0 is the mirror
// image. Only what the game could roll there gets a chance, so the item level's socket limit stands.
//
// SocketRolls comes with core-patch/socket-roll-hooks.patch.
public sealed record SocketBiasSettings(bool Enabled, int Sockets, int Links, int Coloured, int JewellersOrb, int OrbOfFusing,
    int ChromaticOrb);

public sealed class SocketBiasTweak : ITweak
{
    static readonly int[] Counts = [1, 2, 3, 4, 5, 6];

    Action<SocketRolls.Kind, double[]>? _weights;
    Func<double, bool, double>? _nonWhite;

    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        var s = settings.SocketBias;
        double sockets = Fraction(s.Sockets), links = Fraction(s.Links), jewellers = Fraction(s.JewellersOrb), fusing = Fraction(s.OrbOfFusing),
            coloured = Fraction(s.Coloured), chromatic = Fraction(s.ChromaticOrb);
        if (sockets != 0 || links != 0 || jewellers != 0 || fusing != 0)
            SocketRolls.WeightsHook = _weights = (kind, weights) => ItemRollBiasTweak.Reweigh(weights, Counts, kind switch
            {
                SocketRolls.Kind.Sockets => sockets,
                SocketRolls.Kind.Links => links,
                SocketRolls.Kind.JewellersOrb => jewellers,
                SocketRolls.Kind.OrbOfFusing => fusing,
                _ => 0,
            });
        if (coloured != 0 || chromatic != 0)
            SocketRolls.NonWhiteHook = _nonWhite = (chance, orb) => Coloured(chance, orb ? chromatic : coloured);
        mod.Log($"Socket Bias: sockets {s.Sockets:+0;-0;0}%, links {s.Links:+0;-0;0}%, coloured {s.Coloured:+0;-0;0}%, "
            + $"Jeweller's Orb {s.JewellersOrb:+0;-0;0}%, Orb of Fusing {s.OrbOfFusing:+0;-0;0}%, Chromatic Orb {s.ChromaticOrb:+0;-0;0}%.");
    }

    public void Dispose()
    {
        if (_weights is not null && SocketRolls.WeightsHook == _weights) SocketRolls.WeightsHook = null;
        if (_nonWhite is not null && SocketRolls.NonWhiteHook == _nonWhite) SocketRolls.NonWhiteHook = null;
    }

    static double Fraction(int percent) => Math.Clamp(percent, -100, 100) / 100.0;

    /// <summary>The chance of a coloured socket, white being the lower of the two outcomes.</summary>
    internal static double Coloured(double chance, double bias) =>
        chance is <= 0 or >= 1 ? chance : bias > 0 ? Math.Pow(chance, 1 - bias) : 1 - Math.Pow(1 - chance, 1 + bias);
}
