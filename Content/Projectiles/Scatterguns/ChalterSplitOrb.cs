using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Scatterguns;

// Ch'en the Holungday's shotgun pellet. Flight, range, gravity, pierce, falloff and damage decay are the
// original mechanics; only the look changed (2026-12 rework): a high-pressure water slug with a short
// wobbling water tail and spray, hitting with blue-white water blades as in Arknights.
public sealed class ChalterSplitOrb : ModProjectile
{
    internal Color Tint => new(106, 218, 255);
    // 0 none, 1 S1, 2 S2 "Azure Night", 3 S3 "Holiday Storm".
    private int Mode => (int)Projectile.ai[1];
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 18;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.friendly = true; Projectile.DamageType = DamageClass.Ranged;
        Projectile.tileCollide = true; Projectile.ignoreWater = true;
        Projectile.extraUpdates = 1; Projectile.timeLeft = 150; Projectile.penetrate = 5;
        Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = -1;
    }
    public override void OnSpawn(IEntitySource source) => Projectile.rotation = Projectile.velocity.ToRotation();
    public override void AI()
    {
        Projectile.ai[0]++;
        Projectile.ai[2] += Projectile.velocity.Length();
        Projectile.rotation = Projectile.velocity.ToRotation();
        Projectile.velocity.Y += .025f;
        if (Projectile.ai[2] > 1230) { Projectile.Kill(); return; }
        if (Main.dedServ) return;
        Lighting.AddLight(Projectile.Center, ChalterVfx.Water.ToVector3() * .4f);
        if (Projectile.numUpdates != 0) return;
        ScatterVisuals.WaterBubbles(Projectile);
        Vector2 back = -Projectile.velocity.SafeNormalize(Vector2.UnitX);
        if (Main.rand.NextBool(5))
        {
            Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Water, back.RotatedByRandom(.6f) * Main.rand.NextFloat(.5f, 2f),
                60, default, Main.rand.NextFloat(.9f, 1.3f));
            d.noGravity = false;
        }
    }
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        float range = MathHelper.Clamp((Projectile.ai[2] - 120) / 480, 0, 1);
        modifiers.SourceDamage *= MathHelper.Lerp(1.2f, .65f, range);
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffID.Wet, 240);
        if (Mode > 0) target.AddBuff(ModContent.BuffType<HighPressureSoak>(), Mode == 3 ? 180 : Mode == 2 ? 120 : 90);
        // S3 "Holiday Storm": unchanged original field behaviour (spawned on the target, max 3).
        if (Mode == 3 && Projectile.owner == Main.myPlayer
            && Main.player[Projectile.owner].ownedProjectileCounts[ModContent.ProjectileType<ChalterWaterField>()] < 3)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Vector2.Zero,
                ModContent.ProjectileType<ChalterWaterField>(), Math.Max(1, Projectile.damage / 5), 0, Projectile.owner);
        // S2 "Azure Night": harmless slowing slime on the ground under the target, max 4.
        if (Mode == 2 && Projectile.owner == Main.myPlayer)
        {
            Player owner = Main.player[Projectile.owner];
            int type = ModContent.ProjectileType<ChalterSlimePool>();
            if (owner.ownedProjectileCounts[type] < 4 && !ChalterVfx.PoolNearby(type, Projectile.owner, target.Center))
            {
                int id = Projectile.NewProjectile(Projectile.GetSource_FromThis(), ChalterVfx.PoolCenter(target, 60), Vector2.Zero,
                    type, 0, 0, Projectile.owner);
                if (Main.projectile.IndexInRange(id)) owner.ownedProjectileCounts[type]++;
            }
        }
        ChalterVfx.HitSplash(target, Projectile.velocity.SafeNormalize(Vector2.UnitX), Mode, false);
        Projectile.damage = Math.Max(1, (int)(Projectile.damage * .8f));
    }
    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ) return;
        // Water bursting on terrain / at the end of its range.
        Vector2 back = -Projectile.velocity.SafeNormalize(Vector2.UnitX);
        ScatterVisuals.Spray(Projectile.Center, back, 2, 6, 3);
        ScatterVisuals.WaterBubbles(Projectile, 3);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        var sprite = Terraria.GameContent.TextureAssets.Projectile[Terraria.ID.ProjectileID.Bullet].Value;
        Terraria.Main.EntitySpriteDraw(sprite, Projectile.Center - Terraria.Main.screenPosition, null,
            lightColor, Projectile.velocity.ToRotation() + Microsoft.Xna.Framework.MathHelper.PiOver2,
            sprite.Size() * 0.5f, Projectile.scale, Microsoft.Xna.Framework.Graphics.SpriteEffects.None);
        return false;
    }
}
