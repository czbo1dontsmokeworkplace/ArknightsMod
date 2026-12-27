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
    public override bool PreDraw(ref Microsoft.Xna.Framework.Color lightColor) => false;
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
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(muzzle, Terraria.ID.DustID.MagicMirror, null, 100, default, 0.85f);
    }
    internal static void HitSplash(NPC target, Vector2 dir, int mode, bool secondPass)
    {
        if (Main.dedServ) return;
        Vector2 at = target.Center - dir * Math.Min(target.width, 40) * .35f;
        OperatorDust.Scatter(at, DustID.Water, mode == 3 ? 12 : 6);
    }

    internal static void PoolBubble(Projectile pool, Color color)
    {
        if (Main.dedServ) return;
        Vector2 point = pool.Center + Vector2.UnitX * Main.rand.NextFloat(-pool.width * .5f, pool.width * .5f);
        point.Y = OperatorReworkVfx.SurfaceNear(point.X, pool.Bottom.Y) - 4;
        Dust.NewDustPerfect(point, DustID.Water, -Vector2.UnitY);
    }

    internal static void DrawPool(Projectile pool, Color body, Color rim, float bodyAlpha, int maxLife) =>
        PoolBubble(pool, body);
}
