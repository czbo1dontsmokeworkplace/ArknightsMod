using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

public sealed class MostimaChronoWave : ModProjectile
{
    internal const int Lifetime = 46;
    private float Age => Lifetime - Projectile.timeLeft;
    private static float RadiusAt(float age)
    {
        float t = MathHelper.Clamp(age / 13f, 0f, 1f);
        return MathHelper.Lerp(48f, MostimaTemporalDragNPC.Range, 1f - MathF.Pow(1f - t, 3f));
    }
    private float Radius => RadiusAt(Age);
    public override string Texture => MostimaVisuals.Assets + "ChronoCrescentV2";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.timeLeft = Lifetime;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.netImportant = true;
    }
    // velocity stores the cast direction only. The circle center never travels with the front.
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Age <= 16f ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float previous = Age <= 1 ? 0f : RadiusAt(Math.Max(0f, Age - 1f));
        for (int i = 0; i <= 80; i++)
        {
            float angle = Projectile.rotation + MathHelper.Lerp(-MathHelper.PiOver2, MathHelper.PiOver2, i / 80f);
            Vector2 ray = angle.ToRotationVector2();
            float point = 0f;
            if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                Projectile.Center + ray * previous, Projectile.Center + ray * Radius, 40f, ref point))
                return true;
        }
        return false;
    }
    public override void AI()
    {
        Projectile.rotation = Projectile.velocity.SafeNormalize(Vector2.UnitX).ToRotation();
        if (!SpreadVfxBudget.Visible(Projectile.Center, Radius + 80f)) return;
        if (Age <= 15f && ParticleManager.activeParticles.Count < 1700)
        {
            for (int i = 0; i < 12; i++)
            {
                float angle = Projectile.rotation + MathHelper.Lerp(-1.54f, 1.54f, (i + Main.rand.NextFloat(.2f, .8f)) / 12f);
                Vector2 ray = angle.ToRotationVector2();
                Vector2 position = Projectile.Center + ray * Radius;
                OperatorDust.Scatter(position, 15, 1);
                if (i % 4 == 0)
                {
                    Dust dust = Dust.NewDustPerfect(position, DustID.BlueCrystalShard,
                        ray * 2f, 120, MostimaVisuals.Blue, .8f);
                    dust.noGravity = true;
                }
            }
        }
        if (Age is 1f or 5f or 9f)
            OperatorDust.Scatter(Projectile.Center, 15, 10);
        Lighting.AddLight(Projectile.Center, .12f, .35f, .6f);
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        OperatorDust.Scatter(target.Center, 15, 10);
    }
    public override bool PreDraw(ref Microsoft.Xna.Framework.Color lightColor) => false;
}
