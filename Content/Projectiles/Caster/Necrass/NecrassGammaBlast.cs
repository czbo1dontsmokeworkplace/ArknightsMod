using ArknightsMod.Content.Items.Weapons.Caster.CoreCasters;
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

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        base.ModifyHitNPC(target, ref modifiers);
        modifiers.FinalDamage *= CoreCasterCadence.DirectHit(null);
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (Main.dedServ) return;
        Vector2 p = Projectile.Center;
        float angle = Projectile.velocity.ToRotation();
        OperatorReworkVfx.Spawn(RfxKind.Star, p, Vector2.Zero, new(9, 44), Lilac, 10, angle);
        OperatorReworkVfx.Spawn(RfxKind.Ring, p, Vector2.Zero, new(12, 28), Violet, 13, angle, grow: 1.06f);
        NecrassVisuals.Embers(p, 5, 1.8f);
    }

    public override void AI()
    {
        bool fullTick = Projectile.numUpdates == 0;
        if (fullTick && IsNormalCast && ++flightTicks > StraightFlightTicks)
            Steer();
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (Main.dedServ || !fullTick) return;

        float scale = IsNormalCast ? VisualScale : 1f;
        Lighting.AddLight(Projectile.Center, .19f * scale, .08f * scale, .38f * scale);
        Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 side = new(-dir.Y, dir.X);
        int tick = (int)Projectile.localAI[0]++;
        float phase = tick * .55f;
        // Add one extra curl each tick, plus a fourth every third tick (2 -> 3 1/3 on average).
        int curls = IsNormalCast ? 3 + (tick % 3 == 0 ? 1 : 0) : 2;
        for (int i = 0; i < curls; i++)
        {
            float separation = i < 2 ? (i == 0 ? -1f : 1f) * MathF.Sin(phase) :
                MathF.Sin(phase + (i == 2 ? 1.55f : -1.55f));
            Vector2 offset = side * (separation * 5f * scale);
            OperatorReworkVfx.Spawn(RfxKind.Tear, Projectile.Center + offset, -dir * .6f + offset * .07f,
                new Vector2(4, 32) * scale, i % 2 == 0 ? Violet : Lilac * .7f, 10,
                Projectile.rotation, grow: .94f);
        }
        if (tick % 3 == 2)
            NecrassVisuals.LingeringWake(Projectile.Center, Projectile.velocity);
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

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 p = Projectile.Center, dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        float a = Projectile.rotation, t = Projectile.localAI[0] * .24f;
        float scale = IsNormalCast ? VisualScale : 1f;
        // Two converging wisps make the normal cast legible against bright skies.
        Vector2 side=new(-dir.Y,dir.X);
        for(int lane=-1;lane<=1;lane+=2)
        {
            Vector2 last=p;
            for(int i=1;i<=9;i++)
            {
                float u=i/9f;
                Vector2 point=p-dir*u*60f+side*lane*(MathF.Sin(t-u*6)*9*u);
                CombatLight.Beam(last,point,3.7f-u*2,Violet,.82f*(1-u));
                last=point;
            }
        }
        StrikeLight.Fleck(p - dir * (8f * scale), new Vector2(39, 13) * scale, a, Ink, 1);
        StrikeLight.Slash(p - dir * (7f * scale), 14f * scale, a + .15f, Ink, Violet, 1, .6f);
        StrikeLight.Ray(p - dir * (16f * scale), a, 56f * scale, 7f * scale, Violet, .9f);
        StrikeLight.Star(p, 17f * scale, t, Lilac, .95f);
        return false;
    }
    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ) return;
        Vector2 p = Projectile.Center;
        float a = Projectile.rotation;
        NecrassVisuals.Embers(p, 10, 3.2f);
        NecrassVisuals.SoulAsh(p, Projectile.velocity, 3);
        OperatorReworkVfx.Spawn(RfxKind.Star, p, Vector2.Zero, new(12, 63), Lilac, 15, a + .43f);
        OperatorReworkVfx.Spawn(RfxKind.Bloom, p, Vector2.Zero, new(65), Violet, 20, grow: 1.025f);
        for (int i = 0; i < 3; i++)
        {
            float turn = a + i * MathHelper.TwoPi / 3;
            OperatorReworkVfx.Crescent(p, 27, turn, 1.54f, 5, Violet, Lilac, 15);
            OperatorReworkVfx.Spawn(RfxKind.Tear, p, turn.ToRotationVector2() * 3.4f, new(5, 28), Violet, 18, turn);
        }
    }
}
