using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Necrass;

// Retain the projectile type used by deployed operators. Its visible core is also its collision point.
public sealed class NecrassGammaBlast : NecrassAttack
{
    internal const float NormalCast = 1f;
    private const int StraightFlightTicks = 12;
    private const float VisualScale = 1.65f;
    private int flightTicks;
    private bool IsNormalCast => Projectile.ai[2] == NormalCast;

    private static readonly Color Violet = new(119, 81, 233);
    private static readonly Color Lilac = new(213, 197, 255);
    private static readonly Color Ink = new(33, 19, 76);

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 190;
        Projectile.extraUpdates = 1;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override void OnSpawn(IEntitySource source) =>
        OperatorDust.Scatter(Projectile.Center, Terraria.ID.DustID.MagicMirror, 5);

    public override void AI()
    {
        bool fullTick = Projectile.numUpdates == 0;
        if (fullTick && IsNormalCast && ++flightTicks > StraightFlightTicks)
            Steer();
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (Main.dedServ || !fullTick) return;
        float scale = IsNormalCast ? VisualScale : 1f;
        Lighting.AddLight(Projectile.Center, .19f * scale, .08f * scale, .38f * scale);
        OperatorDust.Scatter(Projectile.Center, Terraria.ID.DustID.MagicMirror, 2);
    }

    private void Steer()
    {
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        float bestDistance = 420f * 420f;
        Vector2 best = Vector2.Zero;
        foreach (NPC target in Main.ActiveNPCs)
        {
            if (!target.CanBeChasedBy(Projectile)) continue;
            Vector2 delta = target.Center - Projectile.Center;
            float distance = delta.LengthSquared();
            if (distance >= bestDistance || Vector2.Dot(delta, direction) <= 0f ||
                !Collision.CanHitLine(Projectile.position, Projectile.width, Projectile.height,
                    target.position, target.width, target.height)) continue;
            best = delta;
            bestDistance = distance;
        }
        if (best == Vector2.Zero) return;
        float ramp = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((flightTicks - StraightFlightTicks) / 18f, 0f, 1f));
        float bearing = direction.ToRotation();
        float difference = MathHelper.WrapAngle(best.ToRotation() - bearing);
        float turnLimit = MathHelper.Lerp(.008f, .045f, ramp);
        // Retain forward speed and ease in pursuit instead of snapping to targets.
        float turn = MathHelper.Clamp(difference * .18f, -turnLimit, turnLimit);
        Projectile.velocity = (bearing + turn).ToRotationVector2() * Projectile.velocity.Length();
    }

    public override bool PreDraw(ref Color lightColor) =>
        ClassicWeaponSprite.Draw(Projectile, Terraria.ID.ProjectileID.MagicMissile, lightColor);

    public override void OnKill(int timeLeft) =>
        OperatorDust.Scatter(Projectile.Center, Terraria.ID.DustID.MagicMirror, 10);
}
