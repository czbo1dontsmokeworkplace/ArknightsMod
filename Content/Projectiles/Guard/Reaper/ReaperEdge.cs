using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using ArknightsMod.Players;

namespace ArknightsMod.Content.Projectiles.Guard.Reaper;

public sealed class PlumaEdge : ReaperEdge { protected override int Flight => 16; }
public sealed class HumusEdge : ReaperEdge { protected override int Flight => 27; }

public abstract class ReaperEdge : ModProjectile
{
    protected abstract int Flight { get; }
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 18;
        Projectile.friendly = true;
        // The cutting edge starts at the tip of the scythe, which can
        // already be inside a platform. Let the full arc travel its course.
        Projectile.tileCollide = false;
        Projectile.ownerHitCheck = true;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Flight;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle box)
    {
        var across = Projectile.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2) * 39;
        float along = 0;
        return Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), Projectile.Center - across,
            Projectile.Center + across, 14, ref along);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        var owner = Main.player[Projectile.owner];
        if (owner.HeldItem.ModItem?.Name == (this is HumusEdge ? "HumusScythe" : "LaPlumaScythe"))
            owner.GetModPlayer<ReaperPlayer>().OnCut(target, damageDone);
        ReaperCuts.Scatter(target.Center, this is HumusEdge, 6);
    }

    public override void AI()
    {
        ReaperCuts.Scatter(Projectile.Center, this is HumusEdge, 1);
    }

    public override bool PreDraw(ref Color lightColor) =>
        ClassicWeaponSprite.Draw(Projectile, Terraria.ID.ProjectileID.DemonScythe, lightColor);
}
