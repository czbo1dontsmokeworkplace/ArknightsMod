using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics.Renderers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.MaterialistArsenal;

public sealed class MaterialistEchoRifle : ModItem
{
    internal const int DropDenominator = 4;
    public override string LocalizationCategory => "Items.MaterialistArsenal";
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;
    public override void SetDefaults()
    {
        Item.width = 86; Item.height = 32;
        Item.damage = 160; Item.DamageType = DamageClass.Ranged;
        Item.useTime = Item.useAnimation = 8;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.noMelee = true; Item.autoReuse = true;
        Item.useAmmo = AmmoID.Bullet; Item.shoot = ProjectileID.Bullet;
        Item.shootSpeed = 12f; Item.knockBack = 2f;
        Item.rare = ItemRarityID.Lime; Item.value = Item.sellPrice(gold: 8);
        Item.UseSound = SoundID.Item11;
    }
    public override Vector2? HoldoutOffset() => new Vector2(-22f, -8f);
}

/// <summary>Tag only the actual ammunition fired by the rifle. Children of ammo never inherit it.</summary>
public sealed class MaterialistRifleRound : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private bool ready;
    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        ready = source is EntitySource_ItemUse_WithAmmo { Item.ModItem: MaterialistEchoRifle };
    }
    public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!ready || projectile.owner != Main.myPlayer || damageDone <= 0 || target.friendly) return;
        ready = false;
        Vector2 initial = projectile.velocity.SafeNormalize(Vector2.UnitX) * 6f;
        Projectile.NewProjectile(projectile.GetSource_OnHit(target), projectile.Center, initial,
            ModContent.ProjectileType<MaterialistNullSpark>(),
            Math.Max(1, (int)(projectile.damage * .50f)), projectile.knockBack, projectile.owner);
    }
}

// ReforgedReformed TheEmptyPROJ: native-format cyan pulse and dust, delayed tracking, ghostly impact.
public sealed class MaterialistNullSpark : ModProjectile
{
    private const int Lifetime = 600;
    private const int TrackingThreshold = 500;
    private Vector2 drift;
    private bool IsTracking => Projectile.timeLeft < TrackingThreshold;
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 14;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = Main.getGoodWorld ? -1 : 1;
        Projectile.timeLeft = Lifetime;
        Projectile.light = .5f;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = true;
        Projectile.extraUpdates = 1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 14;
    }
    public override bool? CanDamage() => IsTracking ? null : false;
    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D texture = EffectAlphaMasks.ForAlphaBlend(TextureAssets.Projectile[Type].Value);
        Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, Color.Cyan * .75f,
            Projectile.rotation, texture.Size() * .5f, 1f + .15f * MathF.Sin(Projectile.localAI[0] * .05f),
            SpriteEffects.None, 0);
        return false;
    }
    public override void AI()
    {
        float age = ++Projectile.localAI[0];
        Projectile.rotation += .02f;
        if (!IsTracking)
        {
            // Original wobble cadence. Stable per projectile so visuals don't change path on each multiplayer client.
            if ((int)age % 61 == 0)
                drift = new Terraria.Utilities.UnifiedRandom(unchecked(Projectile.identity * 397 ^ Projectile.owner * 997 ^ (int)age / 61))
                    .NextVector2Circular(3f, 3f);
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, drift, .1f);
        }
        else
        {
            float range = Main.getGoodWorld ? 3800f : 1800f;
            float nearest = range * range;
            NPC target = null;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                float d = npc.DistanceSQ(Projectile.Center);
                if (d >= nearest || !npc.CanBeChasedBy(Projectile)) continue;
                nearest = d;
                target = npc;
            }
            if (target != null)
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, (target.Center - Projectile.Center).SafeNormalize(Vector2.Zero) *
                    (Main.getGoodWorld ? 15f : 12f), .08f);
        }
        if (Main.dedServ) return;
        Lighting.AddLight(Projectile.Center, Color.Cyan.ToVector3() * .55f);
        Vector2 dustPosition = Projectile.Center + Main.rand.NextVector2Circular(24, 24);
        Dust dust = Dust.NewDustDirect(dustPosition, 0, 0, DustID.UltraBrightTorch, 0, 0, 100,
            default, Main.rand.NextFloat(.5f, 1.5f));
        dust.noGravity = true;
        dust.velocity = -Projectile.velocity * 1.2f;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Main.myPlayer == Projectile.owner)
            Projectile.NewProjectile(Projectile.GetSource_OnHit(target), Projectile.Center, Vector2.Zero,
                ModContent.ProjectileType<MaterialistNullImpact>(), 0, 0, Projectile.owner);
    }
}

public sealed class MaterialistNullImpact : ModProjectile
{
    private static ParticlePool<PrettySparkleParticle> sparkles;
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.timeLeft = 6;
    }
    public override bool? CanDamage() => false;
    public override bool PreDraw(ref Color lightColor) => false;
    public override void AI()
    {
        if (Projectile.localAI[0]++ != 0f) return;
        if (Main.dedServ) return;
        sparkles ??= new ParticlePool<PrettySparkleParticle>(128, () => new PrettySparkleParticle());
        int count = Main.rand.Next(3, 7);
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = Main.rand.NextVector2Circular(48f, 80f);
            var sparkle = sparkles.RequestParticle();
            sparkle.ColorTint = new Color(.5f, .8f, 1f, 1f);
            sparkle.LocalPosition = Projectile.Center + offset;
            sparkle.Velocity = (-offset).SafeNormalize(Vector2.Zero).RotatedBy(Main.rand.NextFloat(-.3f,.3f)) * 2f;
            sparkle.Rotation = 0f;
            sparkle.Scale = new Vector2(1.5f);
            sparkle.DrawVerticalAxis = true;
            sparkle.FadeInNormalizedTime = 5E-06f;
            sparkle.FadeOutNormalizedTime = .95f;
            sparkle.TimeToLive = Main.rand.Next(40, 60);
            sparkle.FadeOutEnd = sparkle.TimeToLive;
            sparkle.FadeInEnd = (int)(sparkle.TimeToLive * .3f);
            sparkle.FadeOutStart = (int)(sparkle.TimeToLive * .7f);
            sparkle.AdditiveAmount = .45f;
            Main.ParticleSystem_World_OverPlayers.Add(sparkle);
        }
    }
}
