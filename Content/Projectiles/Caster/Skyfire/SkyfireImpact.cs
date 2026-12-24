using System;
using ArknightsMod.Common.VisualEffects.HelldiverExplosions;
using ArknightsMod.Content.Buffs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Projectiles.Caster.SpreadArts;
using ArknightsMod.Content.Projectiles.Guard.Reaper.Phoenix;

namespace ArknightsMod.Content.Projectiles.Caster.Skyfire;

/// <summary>火属性范围伤害和短暂爆炸判定；后续余焰只绘制，不重复伤害。</summary>
public sealed class SkyfireImpact : ModProjectile
{
    private const int Lifetime = 25;
    private bool Skyfall => Projectile.ai[0] > 0f;
    private float Age => Projectile.localAI[0];
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.None;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 340;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = Lifetime;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
    {
        // Previous Helldiver explosion route is archived; damage and afterfield remain.
        Vector2 center = Projectile.Center;
        Projectile.width = Projectile.height = Skyfall ? 470 : 400;
        Projectile.Center = center;
        if (Projectile.owner == Main.myPlayer)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, Vector2.Zero,
                ModContent.ProjectileType<SpreadAfterfield>(), DelayedArts.AfterfieldDamage(Projectile, .30f),
                Projectile.knockBack, Projectile.owner, 3f, Skyfall ? 0f : 2f);
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => Age <= 2f ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Vector2 nearest = new(MathHelper.Clamp(Projectile.Center.X, targetHitbox.Left, targetHitbox.Right),
            MathHelper.Clamp(Projectile.Center.Y, targetHitbox.Top, targetHitbox.Bottom));
        return Vector2.DistanceSquared(Projectile.Center, nearest) <= Projectile.width * Projectile.width * .25f;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffID.OnFire3, Skyfall ? 8 * 60 : 5 * 60);
        if (Skyfall) OperatorStunNPC.TryApply(target, (int)Projectile.ai[0] switch { <= 3 => 6, <= 6 => 9, 7 => 12, 8 => 24, 9 => 36, _ => 60 });
    }

    public override void AI()
    {
        if (Projectile.localAI[0]++ != 0f || Main.dedServ) return;
        if (Skyfall) PhoenixFx.Skyfire(Projectile.Center,Skyfall?1.65f:1.15f,Projectile.velocity);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!Skyfall)
        {
            float t=Age/Lifetime, fade=1-t;
            float radius=200*(1-.90f*System.MathF.Pow(fade,4));
            StrikeLight.Ring(Projectile.Center,radius,.14f,.85f,ArtsPulse.Flame,fade);
            StrikeLight.Lens(Projectile.Center,radius*.65f,new Color(244,70,5),fade*.75f);
            StrikeLight.Star(Projectile.Center,109,.2f,ArtsPulse.Gold,fade*fade);
            for(int i=0;i<14;i++)
            {
                float a=i*2.39996f;
                ArtsPulse.Mask("ForwardFlame",Projectile.Center+a.ToRotationVector2()*Age*6,
                    new Vector2(34,103),a+MathHelper.PiOver2,ArtsPulse.Flame,.76f*(1-Age/Lifetime));
            }
        }
        return false;
    }
}
