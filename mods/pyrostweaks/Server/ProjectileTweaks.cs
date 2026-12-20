// Pyro's Tweaks, Shotgunning and Fireball Return Explosion: two changes to the projectile profile a player skill fires,
// through GatewayProjectileSkillProfiles.ResolvedHook (core patch skill-combat-hooks.patch). Both groups share the one
// hook: ProjectileProfiles installs it while either is on.
//
// Shotgunning: a projectile's hit rule has a scope. Emission (the default) lets a target be hit once per cast, whatever
// the number of projectiles (Volley, Greater Multiple Projectiles, a shotgun of Caustic Arrows); Projectile once per
// projectile, which is what the game's projectiles_can_shotgun stat gives the few skills that may. This sets every hit
// rule and impact area of a player skill's projectiles, its child projectiles included, to Projectile.
//
// Fireball Return Explosion: since 3.21 a Fireball that returns (Nimis, Returning Projectiles) turns around without
// exploding and explodes only when its return ends. Before, it exploded where it hit, then again at the end of the
// return. The profile's EndAreaOnReturnTurnaround (Kinetic Blast's) brings the first explosion back; the two are
// separate hit groups (outbound and return), so both can hit the same enemy.
using GameServer.Core.Projectiles;

public sealed record ShotgunningSettings(bool Enabled);
public sealed record FireballReturnExplosionSettings(bool Enabled);

static class ProjectileProfiles
{
    const string FireballExplosion = "fireball-explosion";

    static readonly object Gate = new();
    static bool _shotgun, _fireball;
    static Func<string, ProjectileProfile, Func<uint, int>, ProjectileProfile>? _hook;

    public static void Set(bool? shotgun = null, bool? fireball = null)
    {
        lock (Gate)
        {
            _shotgun = shotgun ?? _shotgun;
            _fireball = fireball ?? _fireball;
            if (_shotgun || _fireball)
            {
                if (_hook is null || GatewayProjectileSkillProfiles.ResolvedHook != _hook)
                    GatewayProjectileSkillProfiles.ResolvedHook = _hook = Apply;
            }
            else if (_hook is not null)
            {
                if (GatewayProjectileSkillProfiles.ResolvedHook == _hook) GatewayProjectileSkillProfiles.ResolvedHook = null;
                _hook = null;
            }
        }
    }

    static ProjectileProfile Apply(string effect, ProjectileProfile p, Func<uint, int> get)
    {
        // Only a Fireball that returns turns around, so the others are unchanged.
        if (_fireball && p.EndArea is { Stage: FireballExplosion }) p = p with { EndAreaOnReturnTurnaround = true };
        if (_shotgun) p = Shotgun(p, 0);
        return p;
    }

    static ProjectileProfile Shotgun(ProjectileProfile p, int depth) => p with
    {
        HitRule = p.HitRule with { Scope = ProjectileHitScope.Projectile },
        ReturnHitRule = p.ReturnHitRule is { } back ? back with { Scope = ProjectileHitScope.Projectile } : null,
        LaunchArea = PerProjectile(p.LaunchArea),
        ContactArea = PerProjectile(p.ContactArea),
        EndArea = PerProjectile(p.EndArea),
        EndEmission = p.EndEmission is { } emission && depth < 4
            ? emission with { Child = Shotgun(emission.Child, depth + 1) } : p.EndEmission,
    };

    static ProjectileAreaRecipe? PerProjectile(ProjectileAreaRecipe? area) =>
        area is { Scope: ProjectileHitScope.Emission } ? area with { Scope = ProjectileHitScope.Projectile } : area;
}

public sealed class ShotgunningTweak : ITweak
{
    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        ProjectileProfiles.Set(shotgun: true);
        mod.Log("Shotgunning: every projectile of a player skill can hit the same enemy. Applies to skills used from now on.");
    }

    public void Dispose() => ProjectileProfiles.Set(shotgun: false);
}

public sealed class FireballReturnExplosionTweak : ITweak
{
    public void Load(IModContext mod, PyrosTweaksSettings settings)
    {
        ProjectileProfiles.Set(fireball: true);
        mod.Log("Fireball Return Explosion: a returning Fireball explodes where it turns and again where its return ends.");
    }

    public void Dispose() => ProjectileProfiles.Set(fireball: false);
}
