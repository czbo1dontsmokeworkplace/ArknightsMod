using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.BlastCasters;

public sealed class IfritScorchField : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.None;
    internal static void Ignite(Projectile flame, Vector2 origin, Vector2 aim)
    {
        if (flame.owner != Main.myPlayer) return;
        Vector2 center = origin + aim * 400f;
        Projectile field = Projectile.NewProjectileDirect(flame.GetSource_FromThis(), center, Vector2.Zero,
            ModContent.ProjectileType<IfritScorchField>(), Math.Max(1, flame.damage / 3), 0f, flame.owner, aim.ToRotation());
        field.CritChance = flame.CritChance;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 816;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 60;
        Projectile.usesIDStaticNPCImmunity = true;
        Projectile.idStaticNPCHitCooldown = 30;
    }
    public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        => Projectile.GetGlobalProjectile<global::ArknightsMod.Systems.Gameplay.Damage.ArtsProjectileMarker>().IsArtsDamage = true;

    // Project the target onto the two local axes and the two world axes (50 × 10 tiles).
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Vector2 axis = Projectile.ai[0].ToRotationVector2();
        Vector2 side = new(-axis.Y, axis.X);
        Vector2 delta = targetHitbox.Center.ToVector2() - Projectile.Center;
        Vector2 half = targetHitbox.Size() * .5f;
        float x = Math.Abs(axis.X), y = Math.Abs(axis.Y);
        return Math.Abs(delta.X) <= 400*x + 80*y + half.X && Math.Abs(delta.Y) <= 400*y + 80*x + half.Y
            && Math.Abs(Vector2.Dot(delta, axis)) <= 400 + half.X*x + half.Y*y
            && Math.Abs(Vector2.Dot(delta, side)) <= 80 + half.X*y + half.Y*x;
    }
    public override bool? CanCutTiles() => false;
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => target.AddBuff(BuffID.OnFire3, 180);
    public override void AI()
    {
        if (Main.dedServ) return;
        Vector2 axis = Projectile.ai[0].ToRotationVector2(), side = new(-axis.Y, axis.X);
        for (int i = 0; i < 6; i++)
        {
            Vector2 at = Projectile.Center + axis * Main.rand.NextFloat(-400,400) + side * Main.rand.NextFloat(-72,72);
            Dust.NewDustPerfect(at, DustID.Torch, new Vector2(.2f, -Main.rand.NextFloat(.6f, 2.2f)),
                25, default, 1.5f).noGravity = true;
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 axis = Projectile.ai[0].ToRotationVector2(), side = new(-axis.Y, axis.X);
        float fade = Math.Min(1, Projectile.timeLeft / 18f);
        for (int i = 0; i < 38; i++)
        {
            Vector2 p = Projectile.Center + axis * (i * 20 - 380) + side * (MathF.Sin(i * 2.45f) * 57);
            float h = 19 + 8 * MathF.Sin(i + Projectile.timeLeft * .23f);
            OperatorStroke.Prism(p, p - Vector2.UnitY * h, Color.OrangeRed, 6, .58f * fade);
        }
        return false;
    }
}
