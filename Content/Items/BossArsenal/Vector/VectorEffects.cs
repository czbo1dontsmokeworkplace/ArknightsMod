using System;
using ArknightsMod.Content.Projectiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.Vector;

internal static class VectorEffects
{
    internal static readonly Color Ice = new(83, 204, 251);
    internal static readonly Color Amber = new(244, 185, 111);
    internal static readonly Color White = new(228, 251, 255);

    internal static bool Touches(Rectangle box, Vector2 c, float radius) =>
        Vector2.DistanceSquared(box.ClosestPointInRect(c), c) <= radius * radius;

    internal static bool Crosses(Rectangle box, Vector2 a, Vector2 b, float width)
    {
        float contact = 0;
        return Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), a, b, width, ref contact);
    }

    internal static void Grip(Player owner, int facing, float rotation)
    {
        owner.ChangeDir(facing);
        owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, rotation - MathHelper.PiOver2);
    }

    internal static void Impact(Vector2 at, float strength)
    {
        if (Main.dedServ || Main.LocalPlayer.DistanceSQ(at) > 1500 * 1500) return;
        SoundEngine.PlaySound(SoundID.DD2_MonkStaffGroundImpact with {
            Pitch = -.35f, Volume = .57f * strength, MaxInstances = 3
        }, at);
        if (strength >= 1)
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(at, Vector2.UnitY, 2.3f,
                5f, 9, 840, "FaultlineStrike"));
        for (int j = 0; j < 14 * strength; j++)
        {
            Vector2 v = new(Main.rand.NextFloat(-5, 5), Main.rand.NextFloat(-6, -.6f));
            Dust.NewDustPerfect(at + new Vector2(v.X * 5, 0), j % 3 == 0 ? DustID.Smoke : DustID.Stone,
                v, 36, new Color(154, 144, 128), Main.rand.NextFloat(1, 1.7f));
        }
    }

    internal static void Crescent(Vector2 center, float angle, float radius, float halfAngle, float energy)
    {
        Vector2 prev = center + (angle - halfAngle).ToRotationVector2() * radius;
        for (int k = 1; k <= 18; k++)
        {
            Vector2 unit = (angle + (k / 9f - 1) * halfAngle).ToRotationVector2();
            Vector2 next = center + unit * radius;
            float fade = energy * MathF.Sin((k - .5f) * MathHelper.Pi / 18);
            OperatorStroke.Line(prev, next, Ice, 12 * fade, fade * .34f);
            OperatorStroke.Line(prev, next, White, 3 * fade, fade);
            if (k % 3 == 0) OperatorStroke.Line(next, next - unit * 15, Ice, 2, fade);
            prev = next;
        }
    }
}

public abstract class VectorAttack : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    protected Player Owner => Main.player[Projectile.owner];
    protected bool Local => Projectile.owner == Main.myPlayer;
    protected void Prepare(DamageClass category, int size, int lifetime, int cooldown = -1)
    {
        Projectile.width = Projectile.height = size;
        Projectile.friendly = true;
        Projectile.DamageType = category;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.timeLeft = lifetime;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = cooldown;
    }
}
