using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

// Standalone early-Hardmode placeholders: balance can be tuned here without touching RR
// or any of the other Crazelyseon weapons. All damage goes through normal melee hits.
internal static class CrazelyseonGnawingTuning
{
    internal const int BaseDamage = 38;
    internal const int UseTicks = 46;
    internal const float ThrowSpeed = 24f, ThrowKnockback = 5.5f;
    internal const int ThrowLife = 31, WellLife = 118, BlastLife = 26, ShardLife = 57;
    internal const float ShardDamage = .29f, BlastDamage = 2.1f;
    internal const float MinimumDiameter = 76f, TerminalDiameter = 268f;
    internal const float PullRadius = 225f, PullAcceleration = .17f, PullSpeed = 4.3f;
    internal const float TerminalDamageRadius = 134f;
    internal const int MaxShardsPerOwner = 18, SharedShardImmunity = 8;
    internal static ReadOnlySpan<int> VolleyTimes => [22, 42, 62, 78, 94];
    internal static int VolleySize(int phase) => 2 + phase;
    internal static int ScaledDamage(int source, float factor) => Math.Max(1, (int)MathF.Round(source * factor));
}

public sealed class CrazelyseonCeaselessGnawing : CrazelyseonLootWeapon
{
    public override void SetDefaults()
    {
        Defaults(DamageClass.Melee, CrazelyseonGnawingTuning.BaseDamage, CrazelyseonGnawingTuning.UseTicks,
            CrazelyseonGnawingTuning.ThrowKnockback);
        Item.noUseGraphic = true;
        Item.UseSound = null;
        Item.shootSpeed = CrazelyseonGnawingTuning.ThrowSpeed;
        Item.shoot = ModContent.ProjectileType<CrazelyseonCnSpear>();
    }
    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;

    public override bool AltFunctionUse(Player player) => true;

    public override bool CanUseItem(Player player)
    {
        bool right = player.altFunctionUse == 2;
        Item.useAnimation = Item.useTime = right ? CrazelyseonGnawingTuning.UseTicks : CrazelyseonNadirRules.AttackTime;
        Item.shootSpeed = right ? CrazelyseonGnawingTuning.ThrowSpeed : 1f;
        Item.knockBack = right ? CrazelyseonGnawingTuning.ThrowKnockback : 3.1f;
        Item.shoot = right ? ModContent.ProjectileType<CrazelyseonCnSpear>() : ModContent.ProjectileType<CrazelyseonNadirSwing>();
        Item.autoReuse = true;
        Item.channel = false;
        if (player.ownedProjectileCounts[ModContent.ProjectileType<CrazelyseonNadirSwing>()] != 0) return false;
        return !right || ThrowAvailable(player);
    }
    public override void UseStyle(Player player, Rectangle heldItemFrame)
    {
        if (player.altFunctionUse != 2 || player.itemAnimationMax <= 0) return;
        float t = 1f - player.itemAnimation / (float)player.itemAnimationMax;
        float follow = MathHelper.SmoothStep(0f, 1f, Math.Min(t * 4f, 1f));
        float recover = MathHelper.SmoothStep(0f, 1f, Math.Max(0f, (t - .32f) / .68f));
        float angle = player.itemRotation + (player.direction < 0 ? MathHelper.Pi : 0f);
        angle += (-.51f * (1f - follow) + .86f * recover) * player.direction * player.gravDir;
        player.SetCompositeArmFront(true, recover < .6f ? Player.CompositeArmStretchAmount.Full :
            Player.CompositeArmStretchAmount.Quarter, angle - MathHelper.PiOver2);
    }

    private static bool ThrowAvailable(Player player)
        => player.ownedProjectileCounts[ModContent.ProjectileType<CrazelyseonCnSpear>()] == 0
        && player.ownedProjectileCounts[ModContent.ProjectileType<CrazelyseonCnWell>()] == 0
        && player.ownedProjectileCounts[ModContent.ProjectileType<CrazelyseonCnBurst>()] == 0;

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        if (player.altFunctionUse == 2)
        {
            if (ThrowAvailable(player))
                Projectile.NewProjectile(source, player.MountedCenter, velocity.SafeNormalize(Vector2.UnitX * player.direction) *
                    CrazelyseonGnawingTuning.ThrowSpeed, ModContent.ProjectileType<CrazelyseonCnSpear>(), damage, knockback, player.whoAmI);
        }
        else if (player.ownedProjectileCounts[ModContent.ProjectileType<CrazelyseonNadirSwing>()] == 0)
        {
            int stage = player.GetModPlayer<CrazelyseonNadirCombo>().Consume();
            float rate = Math.Max(.2f, player.GetTotalAttackSpeed(DamageClass.Melee));
            Projectile.NewProjectile(source, player.MountedCenter, velocity.SafeNormalize(Vector2.UnitX * player.direction),
                ModContent.ProjectileType<CrazelyseonNadirSwing>(), damage, knockback, player.whoAmI, stage, rate);
        }
        return false;
    }
}

public sealed class CrazelyseonCnSpear : ModProjectile
{
    private bool opened;
    public override string Texture => CrazelyseonLootWeapon.AssetRoot + nameof(CrazelyseonCeaselessGnawing);
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        CrazelyseonGnawingRRVisualSystem.SpearAfterimage(Projectile, lightColor);
        return false;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 17;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.friendly = true;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = true;
        Projectile.penetrate = 1;
        Projectile.timeLeft = CrazelyseonGnawingTuning.ThrowLife;
    }
    public override void AI()
    {
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
        CrazelyseonGnawingRRVisualSystem.Throw(Projectile);
    }
    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        Projectile.Center -= oldVelocity.SafeNormalize(Vector2.Zero) * 5f;
        return true;
    }
    public override void OnKill(int timeLeft)
    {
        CrazelyseonGnawingRRVisualSystem.SpearHit(Projectile.Center);
        CrazelyseonGnawingRRVisualSystem.Punch(Projectile.Center, Projectile.velocity, 3.7f, 9);
        CrazelyseonGnawingRRVisualSystem.Jet(Projectile.Center, Projectile.velocity, 16, 13f, 1.2f);
        if (opened || Main.myPlayer != Projectile.owner) return;
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead || !WorldGen.InWorld((int)(Projectile.Center.X / 16f),
            (int)(Projectile.Center.Y / 16f), 10)) return;
        if (player.ownedProjectileCounts[ModContent.ProjectileType<CrazelyseonCnWell>()] != 0 ||
            player.ownedProjectileCounts[ModContent.ProjectileType<CrazelyseonCnBurst>()] != 0) return;
        opened = true;
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
            ModContent.ProjectileType<CrazelyseonCnWell>(), Projectile.damage, Projectile.knockBack, Projectile.owner);
    }
}

public sealed class CrazelyseonCnWell : ModProjectile
{
    private bool collapsed;
    public override string Texture => "Terraria/Images/MagicPixel";
    private int Age => CrazelyseonGnawingTuning.WellLife - Projectile.timeLeft;
    private float Growth => MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(Age / 103f, 0f, 1f));
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 220;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 24;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = CrazelyseonGnawingTuning.WellLife;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void AI()
    {
        if (!Main.dedServ && Projectile.localAI[1]++ == 0f)
            SoundEngine.PlaySound(SoundID.Item121 with { Pitch = -.35f, Volume = .58f }, Projectile.Center);
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead)
        {
            Projectile.Kill();
            return;
        }
        if (Age > 10 && Main.netMode != NetmodeID.MultiplayerClient)
        {
            float radius = MathHelper.Lerp(105f, CrazelyseonGnawingTuning.PullRadius, Growth);
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy() || npc.boss || npc.realLife >= 0 || npc.knockBackResist <= .12f ||
                    NPCID.Sets.ShouldBeCountedAsBoss[npc.type])
                    continue;
                Vector2 delta = Projectile.Center - npc.Center;
                float d2 = delta.LengthSquared();
                if (d2 >= radius * radius || d2 < 22f * 22f ||
                    !Collision.CanHitLine(Projectile.Center, 1, 1, npc.Center, 1, 1)) continue;
                Vector2 normal = delta.SafeNormalize(Vector2.Zero);
                float pull = CrazelyseonGnawingTuning.PullAcceleration *
                    MathHelper.Clamp(npc.knockBackResist, .12f, 1f) * (.4f + .6f * Growth);
                float room = CrazelyseonGnawingTuning.PullSpeed - Vector2.Dot(npc.velocity, normal);
                if (room > 0f) npc.velocity += normal * Math.Min(pull, room);
                if (Age % 15 == 0 && Main.netMode == NetmodeID.Server) npc.netUpdate = true;
            }
        }

        CrazelyseonGnawingRRVisualSystem.Orbit(Projectile.Center, Age, Growth);
        if (!Main.dedServ && Age > 103)
        {
            Vector2 ray = Main.rand.NextVector2Unit();
            CrazelyseonCnFx.Mote(Projectile.Center + ray * 122f, -ray * 11f, 1.4f);
            Lighting.AddLight(Projectile.Center, 1.1f, .64f, .12f);
        }
        ReadOnlySpan<int> times = CrazelyseonGnawingTuning.VolleyTimes;
        int phase = times.IndexOf(Age);
        if (phase < 0) return;
        float heading = phase * 2.39996f + Projectile.identity * .67f;
        int count = CrazelyseonGnawingTuning.VolleySize(phase);
        float radius0 = MathHelper.Lerp(13f, 36f, Growth);
        int shardType = ModContent.ProjectileType<CrazelyseonCnHomingShard>();
        int budget = Math.Min(count, CrazelyseonGnawingTuning.MaxShardsPerOwner - owner.ownedProjectileCounts[shardType]);
        for (int i = 0; i < count; i++)
        {
            Vector2 ray = (heading + MathHelper.TwoPi * i / count).ToRotationVector2();
            if (Main.myPlayer == Projectile.owner && i < budget)
            {
                Vector2 at = Projectile.Center + ray * radius0;
                if (!Collision.CanHitLine(Projectile.Center, 1, 1, at, 1, 1)) continue;
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), at, ray.RotatedBy(.32f) * (5.4f + phase * .6f),
                    shardType, CrazelyseonGnawingTuning.ScaledDamage(Projectile.damage, CrazelyseonGnawingTuning.ShardDamage),
                    0f, Projectile.owner, phase);
            }
            if (!Main.dedServ)
                CrazelyseonCnFx.Mote(Projectile.Center + ray * radius0, ray * (1.5f + phase * .32f), .66f + phase * .11f);
        }
    }

    public override void OnKill(int timeLeft)
    {
        if (collapsed || timeLeft > 1 || Main.myPlayer != Projectile.owner) return;
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead) return;
        collapsed = true;
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
            ModContent.ProjectileType<CrazelyseonCnBurst>(), CrazelyseonGnawingTuning.ScaledDamage(Projectile.damage,
                CrazelyseonGnawingTuning.BlastDamage), Projectile.knockBack, Projectile.owner);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float opacity = MathHelper.Clamp(Age / 7f, 0f, 1f);
        float pulse = 1f + (.01f + .028f * Growth) * MathF.Sin(Age * .36f);
        float d = MathHelper.Lerp(CrazelyseonGnawingTuning.MinimumDiameter, CrazelyseonGnawingTuning.TerminalDiameter, Growth) * pulse;
        float contract = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((Age - 108f) / 9f, 0f, 1f));
        d *= 1f - .59f * contract;
        CrazelyseonGnawingRRVisualSystem.BlackHole(Projectile.Center, Age, d, opacity * .64f);
        CrazelyseonGnawingRRVisualSystem.Glow(Projectile.Center, -.24f, d * 1.42f, d * .21f, new Color(255, 160, 36) * opacity);
        CrazelyseonCnFx.Well(Projectile.Center, Age, Projectile.identity, d, opacity);
        return false;
    }
}

public sealed class CrazelyseonCnHomingShard : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private int Age => CrazelyseonGnawingTuning.ShardLife - Projectile.timeLeft;
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 16;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = 1;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = CrazelyseonGnawingTuning.ShardLife;
        Projectile.usesIDStaticNPCImmunity = true;
        Projectile.idStaticNPCHitCooldown = CrazelyseonGnawingTuning.SharedShardImmunity;
    }
    public override bool? CanDamage() => Age < 5 ? false : null;
    public override void AI()
    {
        if (Age >= 5 && Age % 5 == 0)
        {
            NPC target = CrazelyseonLootFx.Target(Projectile.Center, 480f);
            Projectile.localAI[0] = target == null ? 0f : target.whoAmI + 1;
        }
        int i = (int)Projectile.localAI[0] - 1;
        if ((uint)i < Main.maxNPCs && Main.npc[i].CanBeChasedBy())
        {
            Vector2 delta = Main.npc[i].Center - Projectile.Center;
            Vector2 v = delta.SafeNormalize(Vector2.UnitY) * (10.5f + Projectile.ai[0] * .69f);
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, v, .20f);
        }
        Projectile.rotation = Projectile.velocity.ToRotation();
        CrazelyseonGnawingRRVisualSystem.ShardFlight(Projectile.Center, Age);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float fade = Math.Min(1f, Projectile.timeLeft / 12f);
        CrazelyseonGnawingRRVisualSystem.ShardTrail(Projectile, fade);
        Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 at = Projectile.Center;
        CrazelyseonLootFx.Line(at - dir * 16f, at + dir * 8f, new Color(190, 122, 27) * .70f * fade, 6f);
        CrazelyseonLootFx.Line(at - dir * 12f, at + dir * 7f, new Color(14, 9, 18) * fade, 3.8f);
        CrazelyseonCnFx.Image("GnawingNeedle", at, null, Projectile.rotation, 18f, Color.White * fade);
        return false;
    }
}

public sealed class CrazelyseonCnBurst : ModProjectile
{
    private int Age => CrazelyseonGnawingTuning.BlastLife - Projectile.timeLeft;
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 290;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = (int)(CrazelyseonGnawingTuning.TerminalDamageRadius * 2 + 2);
        Projectile.timeLeft = CrazelyseonGnawingTuning.BlastLife;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.friendly = true;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Age <= 3 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Vector2 at = targetHitbox.ClosestPointInRect(Projectile.Center);
        float r = CrazelyseonGnawingTuning.TerminalDamageRadius;
        return Vector2.DistanceSquared(at, Projectile.Center) <= r * r &&
            Collision.CanHitLine(Projectile.Center, 1, 1, at, 1, 1);
    }
    public override void AI()
    {
        if (Main.dedServ || Projectile.localAI[0]++ != 0f) return;
        CrazelyseonGnawingRRVisualSystem.Collapse(Projectile.Center);
        SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -.34f, Volume = .91f }, Projectile.Center);
        SoundEngine.PlaySound(SoundID.Item122 with { Pitch = -.45f, Volume = .81f }, Projectile.Center);
        for (int i = 0; i < 24; i++)
        {
            Vector2 ray = (i * 2.39996f).ToRotationVector2();
            CrazelyseonCnFx.Mote(Projectile.Center + ray * Main.rand.NextFloat(6f, 29f),
                ray * Main.rand.NextFloat(3f, 8f), Main.rand.NextFloat(.6f, 1.18f));
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        float t = Age / (float)CrazelyseonGnawingTuning.BlastLife;
        float softness = 1f - t;
        float spread = 1f - MathF.Pow(1f - t, 3.5f);
        CrazelyseonGnawingRRVisualSystem.Glow(Projectile.Center, -.24f, 445f + 173f * spread, 63f * softness,
            new Color(255, 202, 64) * (softness * softness));
        CrazelyseonGnawingRRVisualSystem.Glow(Projectile.Center, 1.33f, 223f, 32f * softness,
            new Color(255, 225, 171) * softness);
        CrazelyseonCnFx.Image("GnawingShock", Projectile.Center, null, .15f + t * .26f,
            MathHelper.Lerp(112f, 367f, spread), new Color(168, 119, 243) * (.93f * softness));
        CrazelyseonCnFx.Image("GnawingShock", Projectile.Center, null, -.26f - t * .33f,
            MathHelper.Lerp(94f, 323f, spread), new Color(255, 199, 78) * (.91f * softness));
        CrazelyseonCnFx.Image("GnawingNeedle", Projectile.Center, null, t * 3.3f,
            MathHelper.Lerp(142f, 28f, spread), new Color(255, 223, 158) * (.75f * Math.Max(0f, 1f - t * 1.58f)));
        if (t < .61f)
            CrazelyseonCnFx.Image("GnawingFlash", Projectile.Center, null, -.30f + t * .85f,
                MathHelper.Lerp(155f, 285f, spread), new Color(255, 228, 178) * (.82f * MathF.Pow(1f - t / .61f, 1.7f)));
        return false;
    }
}

internal static class CrazelyseonCnFx
{
    public static void Mote(Vector2 at, Vector2 velocity, float scale)
    {
        Dust mote = Dust.NewDustPerfect(at, DustID.GoldFlame, velocity, 42,
            new Color(255, 188, 41), scale);
        mote.noGravity = true;
        mote.noLight = true;
    }
    public static void Image(string name, Vector2 at, Rectangle? frame, float rotation, float width, Color color)
    {
        var texture = CrazelyseonGnawingRRVisualSystem.Artwork(name);
        Vector2 size = frame?.Size() ?? texture.Size();
        Main.EntitySpriteDraw(texture, at - Main.screenPosition, frame, color, rotation,
            size * .5f, width / size.X, SpriteEffects.None);
    }
    public static void Well(Vector2 at, int age, int identity, float diameter, float opacity)
    {
        Image("GnawingShock", at, null, age * -.018f, diameter * .99f, new Color(218, 147, 54) * (.42f * opacity));
        CrazelyseonGnawingRRVisualSystem.Disk(at, diameter, -.29f + .09f * MathF.Sin(age * .07f), age + identity * 2, opacity, true);
    }
}
