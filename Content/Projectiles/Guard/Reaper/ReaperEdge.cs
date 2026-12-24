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
        OperatorStroke.Flash(target.Center, this is HumusEdge ? Color.OrangeRed : Color.Lavender);
    }

    internal static void Arc(Vector2 center, float angle, float radius, bool humus, float opacity, float side)
    {
        Color edge = humus ? new Color(255,90,38) : new Color(207,225,255);
        Vector2 last = center + (angle - side * 1.15f).ToRotationVector2() * radius;
        for (int i = 1; i <= 24; i++)
        {
            float t = i / 24f;
            var dir = (angle + (t * 2 - 1) * side * 1.15f).ToRotationVector2();
            Vector2 point = center + dir * radius;
            float width = (.12f + MathF.Sin(t * MathHelper.Pi)) * (humus ? 15 : 18);
            if (!humus) edge = Color.Lerp(new Color(193, 233, 255), new Color(255, 203, 233), t);
            Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, last - Main.screenPosition, new Rectangle(0,0,1,1),
                (humus ? new Color(85,23,19) : new Color(23,20,32)) * opacity, (point-last).ToRotation(),
                new Vector2(0,.5f), new Vector2(Vector2.Distance(point,last)+1,width), 0);
            OperatorStroke.Line(last,point,edge,width*.67f,opacity*.74f);
            OperatorStroke.Line(last+dir*4,point+dir*4,Color.White,width*.30f,opacity);
            if (!humus)
                OperatorStroke.Line(last-dir*7,point-dir*7,edge,width*.14f,opacity*.76f);
            last = point;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 axis = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Arc(Projectile.Center - axis * 42, axis.ToRotation(), 42, this is HumusEdge,
            Math.Min(1, Projectile.timeLeft / 7f), Projectile.ai[0]);
        return false;
    }
}
