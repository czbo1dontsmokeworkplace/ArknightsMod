using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.MaterialistBoomerang;

public sealed class MaterialistFluxBlade : ModProjectile
{
    internal const int BatteryCount = 8;
    internal const float BladeSpeedMultiplier = 2f;
    private const int OutboundTicks = 26;
    private const int MaximumLife = 125;
    private MaterialistFluxBoomerang sourceWeapon;
    // ai[0]: returning, ai[1]: has impacted, ai[2]: snapshot of charge at throw.
    internal bool Returning => Projectile.ai[0] > 0f;
    private bool visualImpact;
    private int Age => MaximumLife - Projectile.timeLeft;
    public override string Texture => MaterialistFluxBoomerang.ArtRoot + "MaterialistFluxBoomerang";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 12;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 34;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.friendly = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = MaximumLife;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.netImportant = true;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (source is EntitySource_ItemUse itemSource && itemSource.Item.ModItem is MaterialistFluxBoomerang item)
            sourceWeapon = item;
    }

    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead || Projectile.DistanceSQ(player.Center) > 2800f * 2800f)
        { Projectile.Kill(); return; }

        if (Age >= OutboundTicks || Returning)
        {
            StartReturn();
            Vector2 delta = player.MountedCenter - Projectile.Center;
            if (delta.LengthSquared() <= 24f * 24f)
            {
                Projectile.Kill();
                return;
            }
            Projectile.velocity = ReturnVelocity(Projectile.velocity, delta);
        }

        Projectile.rotation += .44f + Projectile.velocity.Length() * .007f;
        if (Main.dedServ) return;
        if (Projectile.ai[1] > 0f && !visualImpact)
        {
            visualImpact = true;
            MaterialistFluxVisuals.Impact(Projectile.Center, returningBlade: true);
        }
        Lighting.AddLight(Projectile.Center, new Vector3(.08f, .35f, .48f));
        if (Age % 2 == 0)
            MaterialistFluxVisuals.SpiralDust(Projectile, Age, Returning ? 12f : 19f, compact: false);
    }

    internal static Vector2 ReturnVelocity(Vector2 velocity, Vector2 delta)
    {
        // Ease the bend while remote from owner; close in directly so no small circular overshoot is possible.
        Vector2 desired = delta.SafeNormalize(Vector2.UnitX) * (Math.Clamp(delta.Length() * .15f, 13f, 27f) * BladeSpeedMultiplier);
        return delta.LengthSquared() <= 72f * 72f ? desired : Vector2.Lerp(velocity, desired, .34f);
    }

    internal static Vector2 BatteryVelocity(float angle, int i)
        => (angle + MathHelper.TwoPi * i / BatteryCount).ToRotationVector2() * 6.7f;

    private void StartReturn()
    {
        Projectile.tileCollide = false;
        if (Returning) return;
        Projectile.ai[0] = 1f;
        Projectile.netUpdate = true;
    }


    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffID.Electrified, 300);
        if (damageDone > 0 && !Returning) ImpactOnce(Projectile.velocity);
    }

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        StartReturn();
        Projectile.velocity = oldVelocity * .65f;
        return false;
    }

    internal static bool CanImpact(float spent, bool returning) => spent == 0f && !returning;

    private void ImpactOnce(Vector2 inbound)
    {
        if (!CanImpact(Projectile.ai[1], Returning))
            return;
        Projectile.ai[1] = 1f;
        StartReturn();
        Projectile.velocity = inbound;
        if (Projectile.owner != Main.myPlayer)
            return;

        if (sourceWeapon != null)
            sourceWeapon.AddCharge(Main.rand.NextFloat(3f, 5f), Main.player[Projectile.owner]);
        float angle = inbound.ToRotation();
        int damage = Math.Max(1, (int)(Projectile.damage * .58f));
        for (int i = 0; i < BatteryCount; i++)
        {
            Vector2 v = BatteryVelocity(angle, i);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center + v.SafeNormalize(Vector2.UnitX) * 13f,
                v, ModContent.ProjectileType<MaterialistFluxBattery>(), damage, Projectile.knockBack * .34f,
                Projectile.owner, i, Projectile.Center.X, Projectile.Center.Y);
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D texture = TextureAssets.Projectile[Type].Value;
        MaterialistFluxVisuals.BladeTrail(Projectile, texture, lightColor);
        return false;
    }
}

public sealed class MaterialistFluxBattery : ModProjectile
{
    private const int Lifetime = 46, FanTicks = 14, DamageWarmup = 4;
    private int Age => Lifetime - Projectile.timeLeft;
    public override string Texture => MaterialistFluxBoomerang.ArtRoot + "FluxBattery";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = 16;
        Projectile.height = 18;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = 3;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = Lifetime;
    }

    public override bool? CanDamage() => Age < DamageWarmup ? false : null;

    public override void AI()
    {
        int lane = (int)Projectile.ai[0];
        Vector2 impact = new(Projectile.ai[1], Projectile.ai[2]);
        Vector2 delta = impact - Projectile.Center;
        if (ReachedImpact(Age, delta))
        {
            Projectile.Center = impact;
            Projectile.Kill();
            return;
        }
        Projectile.velocity = FlightVelocity(Projectile.velocity, delta, Age, lane);
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
        if (!Main.dedServ)
        {
            Lighting.AddLight(Projectile.Center, new Vector3(.23f, .29f, .39f));
            if (Age % 2 == 0)
                MaterialistFluxVisuals.SpiralDust(Projectile, Age + lane * 5, 6f, compact: true);
        }
    }

    internal static bool ReachedImpact(int age, Vector2 offset) => age >= FanTicks + 6 && offset.LengthSquared() <= 11f * 11f;

    internal static Vector2 FlightVelocity(Vector2 velocity, Vector2 delta, int age, int lane)
    {
        if (age < FanTicks) return velocity * 1.018f;
        if (age < FanTicks + 4) return velocity * .89f;
        Vector2 inward = delta.SafeNormalize(velocity.SafeNormalize(Vector2.UnitX));
        float spiral = (lane % 2 == 0 ? 1f : -1f) * Utils.GetLerpValue(38f, 18f, age, true) * .72f;
        Vector2 target = inward.RotatedBy(spiral) * Math.Clamp(delta.Length() * .13f, 4f, 10.4f);
        return Vector2.Lerp(velocity, target, .28f);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        => target.AddBuff(BuffID.Electrified, 300);

    public override void OnKill(int timeLeft)
    {
        if (!Main.dedServ) MaterialistFluxVisuals.Impact(Projectile.Center, returningBlade: false);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        MaterialistFluxVisuals.Battery(Projectile, TextureAssets.Projectile[Type].Value);
        return false;
    }
}

public sealed class MaterialistFluxLightning : ModProjectile
{
    internal const int MaximumHits = 6;
    internal const float SeekRadius = 760f;
    private const int Lifetime = 124;
    private int Age => Lifetime - Projectile.timeLeft;
    public override string Texture => MaterialistFluxBoomerang.ArtRoot + "FluxCore";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 14;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 56;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = MaximumHits;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = Lifetime;
        Projectile.netImportant = true;
    }

    public override void AI()
    {
        if (Projectile.owner == Main.myPlayer && Age >= 5 && Age % 4 == 0)
        {
            int best = Seek();
            if ((int)Projectile.ai[1] != best + 1)
            {
                Projectile.ai[1] = best + 1;
                Projectile.netUpdate = true;
            }
        }

        int target = (int)Projectile.ai[1] - 1;
        if (target >= 0 && target < Main.maxNPCs && Main.npc[target].CanBeChasedBy())
        {
            Vector2 delta = Main.npc[target].Center - Projectile.Center;
            Projectile.velocity = Pursuit(Projectile.velocity, delta);
        }
        Projectile.rotation += .12f;
        if (!Main.dedServ)
        {
            Lighting.AddLight(Projectile.Center, new Vector3(.23f, .52f, .76f));
            MaterialistFluxVisuals.SpiralDust(Projectile, Age, 27f, compact: false);
        }
    }

    internal static Vector2 Pursuit(Vector2 current, Vector2 delta)
    {
        Vector2 want = delta.SafeNormalize(current.SafeNormalize(Vector2.UnitX)) * Math.Clamp(current.Length() + .09f, 11f, 18f);
        return Vector2.Lerp(current, want, .14f);
    }

    private int Seek()
    {
        int exclude = (int)Projectile.ai[0] - 1;
        float distance = SeekRadius * SeekRadius;
        int best = -1;
        foreach (NPC enemy in Main.ActiveNPCs)
        {
            if (!enemy.CanBeChasedBy() || enemy.whoAmI == exclude || Projectile.localNPCImmunity[enemy.whoAmI] != 0)
                continue;
            float candidate = enemy.DistanceSQ(Projectile.Center);
            if (candidate >= distance) continue;
            distance = candidate;
            best = enemy.whoAmI;
        }
        return best;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffID.Electrified, 300);
        if (!Main.dedServ)
            MaterialistFluxVisuals.Impact(target.Center, returningBlade: false);

        if (Projectile.owner != Main.myPlayer) return;
        Projectile.ai[0] = target.whoAmI + 1;
        int next = Seek();
        Projectile.ai[1] = next + 1;
        if (next >= 0)
        {
            float speed = Math.Clamp(Projectile.velocity.Length(), 11f, 18f);
            // Same on-hit ricochet priority as RR: immediately choose another enemy, not the last one struck.
            Projectile.velocity = (Main.npc[next].Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * speed;
        }
        else
            Projectile.velocity = Projectile.velocity.RotatedBy(.88f);
        Projectile.netUpdate = true;
    }

    public override void OnKill(int timeLeft)
    {
        if (!Main.dedServ) MaterialistFluxVisuals.Impact(Projectile.Center, returningBlade: true);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        MaterialistFluxVisuals.LightningBall(Projectile, Age, Lifetime, TextureAssets.Projectile[Type].Value);
        return false;
    }
}
