using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Lava;

public sealed class LavaBolt : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.None;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.friendly = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 30;
    }

    public override bool? CanDamage() => false;

    public override void AI()
    {
        if (Main.dedServ) return;
        float radius = 66f * Projectile.timeLeft / 30f;
        Lighting.AddLight(Projectile.Center, .9f, .37f, .09f);
        Vector2 spoke = Main.rand.NextVector2Unit();
        Dust.NewDustPerfect(Projectile.Center + spoke * radius, DustID.Torch, -spoke * 2f).noGravity = true;
    }

    public override void OnKill(int timeLeft)
    {
        if (Projectile.owner == Main.myPlayer)
        {
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
                ModContent.ProjectileType<LavaBurst>(), Projectile.damage, Projectile.knockBack,
                Projectile.owner);
        }
        if (!Main.dedServ)
            SoundEngine.PlaySound(SoundID.Item74 with { Volume = .36f }, Projectile.Center);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        float t = Projectile.timeLeft / 30f;
        OperatorStroke.Ring(Projectile.Center, 66f * t, Color.OrangeRed, 1f);
        OperatorStroke.Ring(Projectile.Center, 54f * t, Color.Gold, .75f);
        for (int i = 0; i < 6; i++)
        {
            Vector2 dir = (t * 2f + i * MathHelper.Pi / 3f).ToRotationVector2();
            OperatorStroke.Line(Projectile.Center + dir * (47 * t), Projectile.Center + dir * (74 * t), Color.Orange, 2f);
        }
        return false;
    }
}
