using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.SpreadArts;

// A one-second damage field. ai[0] selects the caster and its area.
public sealed class SpreadAfterfield : ModProjectile
{
    private const int Lifetime = 60;
    private int Kind => Math.Clamp((int)Projectile.ai[0], 0, 3);
    private int Age => Lifetime - Projectile.timeLeft;
    private int Diameter => Kind switch { 0 or 1 => 300, 2 => 400, _ => 500 };
    public override string Texture => "Terraria/Images/Projectile_0";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 300;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = Lifetime;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 10;
    }

    public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
    {
        Vector2 center = Projectile.Center;
        Projectile.width = Projectile.ai[1] == 1 ? 480 : Projectile.ai[1] == 2 ? 400 : Diameter;
        Projectile.height = Projectile.ai[1] == 1 ? 320 : Projectile.width;
        Projectile.Center = center;
    }

    public override bool? Colliding(Rectangle box, Rectangle target)
    {
        if (Projectile.ai[1] != 2) return null;
        return Vector2.DistanceSquared(target.ClosestPointInRect(Projectile.Center),Projectile.Center) <= 200*200;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Kind is 0 or 3)
            target.AddBuff(BuffID.OnFire3, 120);
    }


    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        if (Age % 4 == 0) OperatorDust.Scatter(Projectile.Center, Kind == 1 ? 172 : Kind == 2 ? 15 : 6, 3);
    }
    public override bool PreDraw(ref Color lightColor) => false;
}
