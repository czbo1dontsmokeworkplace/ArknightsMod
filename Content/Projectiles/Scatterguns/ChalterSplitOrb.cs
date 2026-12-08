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
        // Spray shed from the slug: small droplets that fall away, plus the odd vanilla water drop.
        if (Main.rand.NextBool(2))
            OperatorReworkVfx.Spawn(RfxKind.Bloom, Projectile.Center + Main.rand.NextVector2Circular(3, 3),
                back.RotatedByRandom(.8f) * Main.rand.NextFloat(.6f, 1.8f) + new Vector2(0, .3f),
                new Vector2(Main.rand.NextFloat(4, 7)), Color.Lerp(ChalterVfx.Water, ChalterVfx.Foam, Main.rand.NextFloat(.6f)) * .75f,
                Main.rand.Next(10, 18), 0, .95f, .96f, gravity: .12f);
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
        OperatorReworkVfx.Spawn(RfxKind.Bloom, Projectile.Center, Vector2.Zero, new Vector2(26), ChalterVfx.Foam * .7f, 7);
        for (int i = 0; i < 5; i++)
        {
            float a = back.ToRotation() + Main.rand.NextFloat(-1.1f, 1.1f);
            OperatorReworkVfx.Spawn(RfxKind.Tear, Projectile.Center, a.ToRotationVector2() * Main.rand.NextFloat(1.5f, 3.5f),
                new Vector2(7, Main.rand.NextFloat(14, 24)), Color.Lerp(ChalterVfx.Water, Color.White, .4f), 9, a, .85f, gravity: .15f);
        }
        ScatterVisuals.Spray(Projectile.Center, back, 2, 6, 3);
        ScatterVisuals.WaterBubbles(Projectile, 3);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        // Short water tail built from the recent trail only (about 60-80 px), so it reads as a flying slug, not a beam.
        var pts = new System.Collections.Generic.List<Vector2>(12) { Projectile.Center };
        float length = 0;
        for (int i = 0; i < Projectile.oldPos.Length && pts.Count < 12; i++)
        {
            Vector2 saved = Projectile.oldPos[i];
            if (saved == Vector2.Zero || !OperatorFlightVfx.Finite(saved)) break;
            Vector2 point = saved + Projectile.Size * .5f;
            float step = Vector2.Distance(pts[^1], point);
            if (step > 60) break;
            if (step < .5f) continue;
            length += step;
            if (length > 78) break;
            pts.Add(point);
        }
        float fadeIn = MathHelper.Clamp(Projectile.ai[0] / 6f, 0, 1);
        Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 normal = dir.RotatedBy(MathHelper.PiOver2);
        float time = Main.GlobalTimeWrappedHourly * 22f + Projectile.identity * 1.7f;
        if (pts.Count >= 3)
        {
            for (int i = 1; i < pts.Count; i++)
                pts[i] += normal * MathF.Sin(time - i * 1.1f) * (1.2f + i * .25f);
            // Deep blue body (alpha), bright water sheen (additive), white foam core.
            OperatorReworkVfx.Strip(pts, t => (7.5f - 4.5f * t) * (t < .12f ? .75f + 2f * t : 1f),
                t => ChalterVfx.Deep * (.55f * fadeIn * (1 - t)), false);
            OperatorReworkVfx.Strip(pts, t => 6f * (1 - t * .8f), t => ChalterVfx.Water * (.7f * fadeIn * (1 - t)));
            OperatorReworkVfx.Strip(pts, t => 2.2f * (1 - t), t => ChalterVfx.Foam * (.9f * fadeIn * (1 - t * 1.1f)));
        }
        // Head: an irregular, slightly wobbling water blob.
        var tex = OperatorReworkVfx.Tex("ArknightsMod/Content/Textures/ShpcEnergy/BloomCircle");
        Vector2 c = Projectile.Center - Main.screenPosition;
        float wob = 1 + MathF.Sin(time * .6f) * .12f;
        Color water = ChalterVfx.Water; water.A = 0;
        Color foam = ChalterVfx.Foam; foam.A = 0;
        Main.spriteBatch.Draw(tex, c, null, water * (.75f * fadeIn), Projectile.rotation, tex.Size() * .5f,
            new Vector2(20f * wob / tex.Width, 13f / wob / tex.Height), Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0);
        Main.spriteBatch.Draw(tex, c + dir * 2, null, foam * (.9f * fadeIn), Projectile.rotation, tex.Size() * .5f,
            new Vector2(10f / tex.Width, 6f * wob / tex.Height), Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0);
        return false;
    }
}
