using System;
using ArknightsMod.Content.Buffs;
using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Charged;

public sealed class ChargedOperatorShot : ModProjectile
{
    public override string Texture => "ArknightsMod/Content/Textures/ChargedSniper/NitroShot";
    private ChargedOperatorKind Kind => (ChargedOperatorKind)(int)Projectile.ai[0];
    private int Skill => (int)Projectile.ai[2];
    private float distance;
    public override void SetStaticDefaults() { ProjectileID.Sets.TrailCacheLength[Type] = 24; ProjectileID.Sets.TrailingMode[Type] = 2; }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8; Projectile.friendly = true; Projectile.DamageType = DamageClass.Ranged;
        Projectile.timeLeft = 300; Projectile.extraUpdates = 4; Projectile.penetrate = 4;
        Projectile.ignoreWater = true; Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = -1;
    }
    public override void OnSpawn(IEntitySource source)
    {
        Projectile.alpha = 255;
        Projectile.velocity *= 1.2f;
        Projectile.penetrate = 4;
        Projectile.tileCollide = !(Kind == ChargedOperatorKind.Ambriel && Skill == 2);
        int size = 8;
        Vector2 center = Projectile.Center; Projectile.width = Projectile.height = size; Projectile.Center = center;
    }
    public override void AI()
    {
        Projectile.alpha = Math.Max(0, Projectile.alpha - (int)(Projectile.velocity.Length() * .9f));
        if (!Main.dedServ && Kind==ChargedOperatorKind.Ambriel && Projectile.numUpdates%2==0)
        {
            Vector2 dir=Projectile.velocity.SafeNormalize(Vector2.UnitX);
            Dust gleam=Dust.NewDustPerfect(Projectile.Center, DustID.TintableDustLighted, -dir*.18f,65,
                new Color(67,194,255),1.22f);
            gleam.noGravity=true;
        }
        if (!Main.dedServ && Projectile.timeLeft == 297) OperatorDust.Scatter(Projectile.Center, 6, 1);
        distance += Projectile.velocity.Length();
        if (distance >= ChargedOperatorRules.ShotRange(Kind, Skill)) { Projectile.Kill(); return; }
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (!Main.dedServ && ChargedSniperFlightVisuals.UsesHelix(Kind))
        if (Projectile.numUpdates == 0 && !Main.dedServ)
        {
            Color color = ChargedOperatorRules.ColorFor(Kind);
            Lighting.AddLight(Projectile.Center, color.ToVector3() * .35f);
            OperatorDust.Scatter(Projectile.Center, 6, 1);
        }
        else if (!Main.dedServ && Projectile.ai[1] == 0 && Projectile.numUpdates % 2 == 0
            && Kind is ChargedOperatorKind.Ambriel or ChargedOperatorKind.Andreana or ChargedOperatorKind.Firewatch)
            OperatorDust.Scatter(Projectile.Center, 6, 1);
    }
    public override bool? CanHitNPC(NPC target) => Kind == ChargedOperatorKind.Andreana && Skill == 2 && target.life <= target.lifeMax * .5f ? false : null;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float point = 0;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - Projectile.velocity,
            Projectile.Center, 8, ref point);
    }
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Kind == ChargedOperatorKind.Fartooth)
        {
            if (Skill == 3 && distance > 800) modifiers.SourceDamage *= 1.4f;
            if (Skill == 3) modifiers.ArmorPenetration += 35;
        }
        if (Kind == ChargedOperatorKind.Firewatch && target.damage == 0) modifiers.SourceDamage *= 1.25f;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Kind == ChargedOperatorKind.Ambriel && Skill == 1) OperatorStunNPC.TryApply(target, 36);
        if (Kind == ChargedOperatorKind.Andreana && Skill == 2) OperatorStunNPC.TryApply(target, 60);
        if (!Main.dedServ && Kind==ChargedOperatorKind.Andreana)
            for(int j=0;j<20;j++)
            {
                Vector2 spray=Main.rand.NextVector2Circular(6,5);
                Dust ink=Dust.NewDustPerfect(target.Center+spray*2,DustID.TintableDust,spray,
                    0,new Color(32,11,49),Main.rand.NextFloat(1.3f,2.7f));
                ink.noLight=true;
            }
        OperatorDust.Scatter(target.Center, 6, 4);
    }
    public override void OnKill(int timeLeft) => OperatorDust.Scatter(Projectile.Center, 6, 4);
    public override bool PreDraw(ref Color lightColor)
    {
        var shot = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
        Main.EntitySpriteDraw(shot, Projectile.Center - Main.screenPosition, null, lightColor,
            Projectile.velocity.ToRotation() + MathHelper.PiOver2, shot.Size() * .5f,
            new Vector2(1f, .22f) * Projectile.scale, Microsoft.Xna.Framework.Graphics.SpriteEffects.None);
        return false;
    }
}

public sealed class DreadnoughtFragment : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private ChargedOperatorKind Kind => (ChargedOperatorKind)(int)Projectile.ai[0];
    public override void SetStaticDefaults() { ProjectileID.Sets.TrailCacheLength[Type] = 16; ProjectileID.Sets.TrailingMode[Type] = 2; }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 14; Projectile.friendly = true; Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = 1; Projectile.timeLeft = 40; Projectile.ignoreWater = true;
    }
    public override bool? CanHitNPC(NPC target) => target.whoAmI == (int)Projectile.ai[1] && Projectile.timeLeft > 30 ? false : null;
    public override void AI()
    {
        if (Kind == ChargedOperatorKind.NearlRadiant && Projectile.timeLeft < 30)
        {
            NPC target = Projectile.FindTargetWithinRange(280, true);
            if (target != null) Projectile.velocity = Vector2.Lerp(Projectile.velocity, (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * 12, .08f);
        }
        else if (Kind == ChargedOperatorKind.Matoimaru) Projectile.velocity.Y -= .1f;
        else if (Kind == ChargedOperatorKind.Franka) Projectile.velocity *= 1.01f;
        else Projectile.velocity *= .98f;
        Projectile.rotation = Projectile.velocity.ToRotation();
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    { if (Kind == ChargedOperatorKind.Franka) target.AddBuff(BuffID.OnFire3, 120); }
    public override void OnKill(int timeLeft) => OperatorDust.Scatter(Projectile.Center, 6, 4);
    public override bool PreDraw(ref Color lightColor)
    {
        var sprite = Terraria.GameContent.TextureAssets.Projectile[Terraria.ID.ProjectileID.Bullet].Value;
        Terraria.Main.EntitySpriteDraw(sprite, Projectile.Center - Terraria.Main.screenPosition, null,
            lightColor, Projectile.velocity.ToRotation() + Microsoft.Xna.Framework.MathHelper.PiOver2,
            sprite.Size() * 0.5f, Projectile.scale, Microsoft.Xna.Framework.Graphics.SpriteEffects.None);
        return false;
    }
}
