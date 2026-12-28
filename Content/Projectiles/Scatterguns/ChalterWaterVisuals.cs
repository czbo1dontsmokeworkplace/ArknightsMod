using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Scatterguns;

// "Azure Night" slime: shallow cyan puddle, slows ground enemies for 5 seconds. Deals no damage.
public sealed class ChalterSlimePool : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = 150; Projectile.height = 60;
        Projectile.friendly = false; Projectile.hostile = false;
        Projectile.tileCollide = false; Projectile.ignoreWater = true; Projectile.penetrate = -1;
        Projectile.timeLeft = 300;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        Projectile.ai[0]++;
        if (Projectile.owner == Main.myPlayer && Projectile.ai[0] % 10 == 0)
            foreach (NPC npc in Main.ActiveNPCs)
                if (!npc.friendly && !npc.dontTakeDamage && npc.Hitbox.Intersects(Projectile.Hitbox))
                {
                    npc.AddBuff(ModContent.BuffType<HighPressureSoak>(), 30);
                    npc.AddBuff(BuffID.Wet, 120);
                }
        if (!Main.dedServ && Main.rand.NextBool(7))
            ChalterVfx.PoolBubble(Projectile, new Color(150, 235, 255));
    }
    public override bool PreDraw(ref Color lightColor)
    {
        ChalterVfx.DrawPool(Projectile, new Color(110, 215, 245), new Color(200, 250, 255), .45f, 300);
        return false;
    }
}

internal static class ChalterVfx
{
    internal static readonly Color Water = new(62, 190, 255);
    internal static readonly Color Deep = new(30, 110, 220);
    internal static readonly Color Foam = new(222, 250, 255);
    internal static readonly Color Night = new(112, 92, 255);
    internal static bool PoolNearby(int type, int owner, Vector2 at)
    {
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.type == type && p.owner == owner && Math.Abs(p.Center.X - at.X) < 70 && Math.Abs(p.Center.Y - at.Y) < 90)
                return true;
        return false;
    }
    // Field hitboxes sit on the ground under the target; airborne targets keep the old centred placement.
    internal static Vector2 PoolCenter(NPC target, int height)
    {
        Vector2? ground = OperatorReworkVfx.GroundBelow(target.Bottom - new Vector2(0, 8), 12);
        return ground.HasValue ? ground.Value - new Vector2(0, height * .5f) : target.Center;
    }
    internal static void Muzzle(Vector2 muzzle, Vector2 aim, int mode)
    {
        if (Main.dedServ) return;
        float rot = aim.ToRotation();
        OperatorReworkVfx.Spawn(RfxKind.Bloom, muzzle, aim * 1.5f, new Vector2(38, 24), ChalterVfx.Foam * .9f, 7, rot, .8f, 1.08f);
        for (int i = 0; i < 6; i++)
            OperatorReworkVfx.Spawn(RfxKind.Tear, muzzle, aim.RotatedByRandom(.45f) * Main.rand.NextFloat(3, 7),
                new Vector2(7, Main.rand.NextFloat(16, 26)), ChalterVfx.Foam * .8f, Main.rand.Next(7, 11), 0, .85f);
        if (mode == 2)
        {
            // "Azure Night": white water burst at the muzzle and a vertical elliptic ring pushed forward.
            OperatorReworkVfx.Spawn(RfxKind.Bloom, muzzle, Vector2.Zero, new Vector2(84, 62), Color.White * .85f, 10, rot, .9f, 1.05f);
            OperatorReworkVfx.Spawn(RfxKind.Ring, muzzle + aim * 10, aim * 7.5f, new Vector2(26, 86), new Color(190, 245, 255), 15,
                rot, .9f, 1.045f);
            OperatorReworkVfx.Spawn(RfxKind.Ring, muzzle + aim * 4, aim * 5f, new Vector2(18, 60), ChalterVfx.Water * .9f, 13,
                rot, .9f, 1.04f, delay: 2);
            for (int i = 0; i < 14; i++)
            {
                Dust d = Dust.NewDustPerfect(muzzle, DustID.Water, aim.RotatedByRandom(1.1f) * Main.rand.NextFloat(2, 7), 40, default, 1.5f);
                d.noGravity = Main.rand.NextBool(2);
            }
        }
        else if (mode == 3)
            OperatorReworkVfx.Spawn(RfxKind.Bloom, muzzle, Vector2.Zero, new Vector2(56, 40), ChalterVfx.Night * .7f, 9, rot);
    }
    internal static void HitSplash(NPC target, Vector2 dir, int mode, bool secondPass)
    {
        if (Main.dedServ) return;
        Vector2 at = target.Center - dir * Math.Min(target.width, 40) * .35f;
        float rot = dir.ToRotation();
        float size = mode == 1 ? 1.35f : 1f;
        // Cyan-white wedge "water blades" fanned against the hit direction, as in the original hit frames.
        for (int i = 0; i < 5; i++)
        {
            float a = rot + MathHelper.Pi + MathHelper.Lerp(-1.1f, 1.1f, i / 4f) + Main.rand.NextFloat(-.15f, .15f);
            OperatorReworkVfx.Spawn(RfxKind.Tear, at, a.ToRotationVector2() * Main.rand.NextFloat(1.5f, 3.5f),
                new Vector2(10, Main.rand.NextFloat(28, 40)) * size, Color.Lerp(ChalterVfx.Water, Color.White, .45f), 9, a, .8f);
        }
        OperatorReworkVfx.Spawn(RfxKind.Bloom, at, Vector2.Zero, new Vector2(46) * size, ChalterVfx.Foam * .8f, 8);
        if (mode == 1)
            OperatorReworkVfx.Spawn(RfxKind.Ring, at, Vector2.Zero, new Vector2(30), Color.White * .8f, 12, 0, 1, 1.12f);
        for (int i = 0; i < 8; i++)
        {
            Dust d = Dust.NewDustPerfect(at, DustID.Water, (-dir).RotatedByRandom(1.3f) * Main.rand.NextFloat(1.5f, 5), 50, default,
                Main.rand.NextFloat(1.1f, 1.7f));
            d.noGravity = false;
        }
        if (mode == 3)
        {
            // Holiday Storm: the whole area keeps erupting. 3-5 staggered splash columns around the target.
            // One orb of a 7-orb volley: only some hits erupt, so a full volley still gives 3-5 columns.
            int bursts = Main.rand.NextBool(2) ? Main.rand.Next(1, 3) : 0;
            for (int b = 0; b < bursts; b++)
            {
                Vector2 p = target.Center + new Vector2(Main.rand.NextFloat(-70, 70), Main.rand.NextFloat(-24, 24));
                Vector2? g = OperatorReworkVfx.GroundBelow(p, 6);
                if (g.HasValue) p = g.Value - new Vector2(0, 6);
                int delay = b * 4 + (secondPass ? 2 : 0);
                OperatorReworkVfx.Spawn(RfxKind.Bloom, p, new Vector2(0, -.6f), new Vector2(40, 30), new Color(120, 200, 255) * .75f, 8,
                    0, .9f, 1.06f, delay: delay);
                for (int i = 0; i < 4; i++)
                {
                    float a = -MathHelper.PiOver2 + Main.rand.NextFloat(-.7f, .7f);
                    OperatorReworkVfx.Spawn(RfxKind.Tear, p, a.ToRotationVector2() * Main.rand.NextFloat(3, 6.5f),
                        new Vector2(9, Main.rand.NextFloat(22, 36)), Color.Lerp(ChalterVfx.Water, Color.White, .3f), 10, a, .86f,
                        gravity: .25f, delay: delay);
                }
            }
        }
    }
    internal static void PoolBubble(Projectile pool, Color color)
    {
        Vector2 p = new(pool.Center.X + Main.rand.NextFloat(-pool.width * .45f, pool.width * .45f), pool.Bottom.Y - 4);
        p.Y = OperatorReworkVfx.SurfaceNear(p.X, pool.Bottom.Y) - 4;
        OperatorReworkVfx.Spawn(RfxKind.Bloom, p, new Vector2(0, -Main.rand.NextFloat(.3f, .8f)), new Vector2(Main.rand.NextFloat(6, 11)),
            color * .8f, Main.rand.Next(16, 26), 0, .97f, fadeIn: true);
    }
    // A thin, terrain-hugging sheet of liquid: soft body, bright rim, faint haze above.
    internal static void DrawPool(Projectile pool, Color body, Color rim, float bodyAlpha, int maxLife)
    {
        float age = pool.ai[0];
        float fade = MathHelper.Clamp(Math.Min(age / 12f, pool.timeLeft / 30f), 0, 1);
        float grow = MathHelper.Clamp(age / 10f, .2f, 1f);
        float half = pool.width * .5f * grow;
        float baseY = pool.Bottom.Y;
        const int n = 18;
        var surface = new Vector2[n];
        var rimPts = new Vector2[n];
        var haze = new Vector2[n];
        float time = Main.GlobalTimeWrappedHourly * 3f + pool.identity;
        for (int i = 0; i < n; i++)
        {
            float t = i / (n - 1f);
            float x = pool.Center.X - half + 2 * half * t;
            float y = OperatorReworkVfx.SurfaceNear(x, baseY);
            float wave = MathF.Sin(t * 9f + time) * 1.6f;
            surface[i] = new Vector2(x, y - 3 + wave * .4f);
            rimPts[i] = new Vector2(x, y - 7 + wave);
            haze[i] = new Vector2(x, y - 16 + wave);
        }
        Func<float, float> edge = t => MathF.Pow(MathF.Sin(MathHelper.Pi * t), .35f);
        OperatorReworkVfx.Strip(surface, t => 9f * edge(t), t => body * (bodyAlpha * fade * edge(t) + .05f * fade), false);
        OperatorReworkVfx.Strip(haze, t => 16f * edge(t), t => body * (.16f * fade * edge(t)));
        OperatorReworkVfx.Strip(rimPts, t => 2.6f * edge(t), t => rim * (.85f * fade * edge(t)));
    }
}
