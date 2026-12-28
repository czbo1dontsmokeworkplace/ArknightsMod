using System;

using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Buffs.Caster.Leonhardt;
using ArknightsMod.Content.Projectiles.Caster.SpreadArts;

namespace ArknightsMod.Content.Projectiles.Caster.Leonhardt;

/// <summary>普通光爆与二技能矩形判定。绘制寿命与判定寿命分开。</summary>
public sealed class LeonhardtDetonation : ModProjectile
{
    private const int Lifetime = 20;
    private float Charge => MathHelper.Clamp(Projectile.ai[0], 0f, 1f);
    private float Radius => Projectile.width * .5f;
    private float Age => Projectile.localAI[0];

    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.None;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 180;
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
        Vector2 center = Projectile.Center;
        bool panel = Projectile.ai[1] > 0f;
        Projectile.width = panel ? 480 : (int)MathHelper.Lerp(116f,250f,Charge);
        Projectile.height = panel ? 320 : Projectile.width;
        Projectile.Center = center;
        if (Projectile.owner == Main.myPlayer)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, Vector2.Zero,
                ModContent.ProjectileType<SpreadAfterfield>(), DelayedArts.AfterfieldDamage(Projectile, .28f),
                Projectile.knockBack, Projectile.owner, 2f, panel ? 1f : 0f);
    }

    public override bool? CanDamage() => Age <= 2f ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Projectile.ai[1] > 0f) return projHitbox.Intersects(targetHitbox);
        Vector2 closest = new(MathHelper.Clamp(Projectile.Center.X, targetHitbox.Left, targetHitbox.Right),
            MathHelper.Clamp(Projectile.Center.Y, targetHitbox.Top, targetHitbox.Bottom));
        return Vector2.DistanceSquared(Projectile.Center, closest) <= Radius * Radius;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.ai[1] > 0f)
            target.AddBuff(ModContent.BuffType<LeonhardtFracture>(), 360);
    }

    public override void AI()
    {
        if (Projectile.localAI[0]++ != 0f) return;
        if (Main.dedServ) return;

        SoundEngine.PlaySound(new SoundStyle("ArknightsMod/Sounds/PramanixDomainHit")
            { Volume = .62f, Pitch = -.24f, MaxInstances = 3 }, Projectile.Center);
        SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode with
            { Volume = .29f, Pitch = .16f }, Projectile.Center);
        Lighting.AddLight(Projectile.Center, .1f, .45f, .65f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Projectile.ai[1] > 0f) DelayedArts.Panel(Projectile.Center, Age);
        else
        {
            float t=Age/Lifetime, fade=1-t;
            Color c=Color.Lerp(ArtsPulse.Gold,ArtsPulse.Mint,MathHelper.Clamp(1.9f*t,0,1));
            for(int k=0;k<4;k++)
                StrikeLight.Ring(Projectile.Center,Radius*(.51f+.5f*t+k*.05f),k*.67f+t*2.4f,.51f,c,fade);
            StrikeLight.Halo(Projectile.Center,Radius*2,c,fade*.6f);
            StrikeLight.Star(Projectile.Center,97,t,c,fade);
        }
        return false;
    }
}
