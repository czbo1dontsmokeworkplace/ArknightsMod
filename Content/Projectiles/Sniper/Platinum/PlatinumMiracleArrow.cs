using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Content.NPCs.Enemy.Chapter6.FrostNova;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Platinum;

// RR 幻光斑景: MiracleMatterArrowPROJ, MiracleMatterArrowFire.
// The native trail follows the HeavenlyGale flare envelope (Azafure, LLC / CalamityModPublic).
public sealed class PlatinumMiracleArrow : ModProjectile
{
    private bool split;
    internal static bool IsBasicAmmo(int id) => id is ItemID.WoodenArrow or ItemID.EndlessQuiver;
    public override string Texture => PlatinumMiracleVisuals.Root + "PlatinumMiracleArrow";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 10;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 10;
        Projectile.friendly = Projectile.arrow = true;
        Projectile.ignoreWater = Projectile.tileCollide = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 260;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 14;
        Projectile.scale = .54f;
    }

    public override void AI()
    {
        Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2;
        if (!Main.dedServ) PlatinumMiracleVisuals.Flight(Projectile);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => Split(Projectile.velocity);

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        Split(oldVelocity);
        return true;
    }

    internal static Vector2 SplitVelocity(Vector2 velocity, int lane)
    {
        const float fan = MathHelper.Pi / 12f;
        float angle = (lane >= 2 ? MathHelper.Pi : 0f) + (lane % 2 == 0 ? -fan : fan);
        return velocity.SafeNormalize(Vector2.UnitX).RotatedBy(angle) * PlatinumMiracleWisp.Speed;
    }

    private void Split(Vector2 velocity)
    {
        if (split) return;
        split = true;
        if (!Main.dedServ) PlatinumMiracleVisuals.Impact(Projectile.Center);
        if (Projectile.owner != Main.myPlayer) return;
        int omitted = Main.rand.Next(4);
        for (int lane = 0; lane < 4; lane++)
        {
            if (lane == omitted) continue;
            var wisp = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), Projectile.Center,
                SplitVelocity(velocity, lane), ModContent.ProjectileType<PlatinumMiracleWisp>(),
                Math.Max(1, (int)(Projectile.damage * .23f)), Projectile.knockBack * .20f, Projectile.owner);
            wisp.CritChance = Projectile.CritChance;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        PlatinumMiracleVisuals.Trail(Projectile);
        Texture2D art = TextureAssets.Projectile[Type].Value;
        Vector2 center = Projectile.Center - Main.screenPosition;
        for (int i = 0; i < 8; i++)
        {
            Vector2 off = (MathHelper.TwoPi * i / 8f).ToRotationVector2() * (3f * Projectile.scale);
            Main.EntitySpriteDraw(art, center + off, null, new Color(255, 255, 255, 0) * .30f,
                Projectile.rotation, art.Size() / 2f, Projectile.scale, SpriteEffects.None, 0);
        }
        Main.EntitySpriteDraw(art, center, null, Color.White, Projectile.rotation, art.Size() / 2f,
            Projectile.scale, SpriteEffects.None, 0);
        return false;
    }
}

public sealed class PlatinumMiracleWisp : ModProjectile
{
    internal const int Lifetime = 45, HomingTicks = 23;
    internal const float Speed = 7.8f, SeekRange = 260f;
    private int Age => Lifetime - Projectile.timeLeft;
    public override string Texture => PlatinumMiracleVisuals.Root + "WhiteWisp";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 20;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 7;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = 1;
        Projectile.timeLeft = Lifetime;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override bool? CanDamage() => Age >= 3 ? null : false;

    internal static float TurnAt(int age)
    {
        float remaining = MathHelper.Clamp(1f - age / (float)HomingTicks, 0f, 1f);
        return .092f * remaining * remaining;
    }

    internal static Vector2 Steer(Vector2 velocity, Vector2 desired, int age)
    {
        float amount = TurnAt(age);
        if (amount <= 0f || Vector2.Dot(velocity.SafeNormalize(Vector2.UnitX), desired.SafeNormalize(Vector2.UnitX)) <= 0f)
            return velocity;
        return velocity.ToRotation().AngleTowards(desired.ToRotation(), amount).ToRotationVector2() * velocity.Length();
    }

    public override void AI()
    {
        if (TurnAt(Age) <= 0f) return;
        NPC target = null;
        float rangeSq = SeekRange * SeekRange;
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy(Projectile)) continue;
            Vector2 delta = npc.Center - Projectile.Center;
            float sq = delta.LengthSquared();
            if (sq >= rangeSq || Vector2.Dot(direction, delta) <= 0f) continue;
            rangeSq = sq;
            target = npc;
        }
        if (target != null) Projectile.velocity = Steer(Projectile.velocity, target.Center - Projectile.Center, Age);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        PlatinumMiracleVisuals.Wisp(Projectile);
        return false;
    }
}

internal static class PlatinumMiracleVisuals
{
    internal const string Root = "ArknightsMod/Content/Projectiles/Sniper/Platinum/";
    private static readonly Vector2[] Positions = new Vector2[11];
    private static readonly VertexPositionColorTexture[] Mesh = new VertexPositionColorTexture[22];
    private static Effect material;
    private static Texture2D noise, wisp;
    internal static void Reset() => (material, noise, wisp) = (null, null, null);

    internal static void Flight(Projectile projectile)
    {
        Vector2 forward = projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 tip = projectile.Center + forward * 13f;
        Vector2 across = forward.RotatedBy(MathHelper.PiOver2);
        if (Math.Cos(projectile.rotation) < 0f) across *= -1f;
        if (Main.rand.NextBool(4) && ParticleManager.activeParticles.Count < 900)
            new NitrogenLight(tip + across * 4.3f, -Vector2.UnitY.RotatedByRandom(.39f) * Main.rand.NextFloat(.4f, 1.6f),
                Color.White, .28f * projectile.scale, 25, projectile.scale).Spawn();
        Lighting.AddLight(tip, Color.White.ToVector3() * .39f);
    }

    internal static void Impact(Vector2 center)
    {
        SoundEngine.PlaySound(SoundID.Item158 with { Volume = .80f }, center);
        for (int i = 0; i < 32; i++)
        {
            Vector2 ray = (i * MathHelper.TwoPi / 32f).ToRotationVector2();
            Dust dust = Dust.NewDustPerfect(center + ray * 12.96f, 267, ray * 3.24f, 0, Color.White, 1.2f);
            dust.fadeIn = .5f;
            dust.noGravity = true;
        }
    }

    internal static void Wisp(Projectile p)
    {
        const string source = "CalamityMod/ExtraTextures/SmallGreyscaleCircle";
        wisp ??= ModContent.Request<Texture2D>(ModLoader.HasMod("CalamityMod") && ModContent.HasAsset(source) ? source : Root + "WhiteWisp",
            AssetRequestMode.ImmediateLoad).Value;
        float fade = MathHelper.Clamp(p.timeLeft / 15f, 0f, 1f);
        for (int i = p.oldPos.Length - 1; i >= 0; i--)
        {
            if (p.oldPos[i] == Vector2.Zero) continue;
            float t = 1f - i / (float)p.oldPos.Length;
            float intensity = (.9f + .15f * MathF.Cos(Main.GlobalTimeWrappedHourly * MathHelper.TwoPi))
                * MathHelper.Lerp(.15f, 1f, t) * fade;
            Vector2 at = p.oldPos[i] + p.Size * .5f - Main.screenPosition;
            var outer = new Color(255, 255, 255, 0) * (.40f * intensity);
            Main.EntitySpriteDraw(wisp, at, null, outer, 0f, wisp.Size() * .5f, intensity * .22f, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(wisp, at, null, outer * .5f, 0f, wisp.Size() * .5f, intensity * .154f, SpriteEffects.None, 0);
        }
    }

    internal static void Trail(Projectile p)
    {
        int count = 1;
        Positions[0] = p.Center;
        foreach (Vector2 old in p.oldPos)
        {
            if (old == Vector2.Zero || count >= Positions.Length) break;
            Vector2 at = old + p.Size * .5f;
            float gap = Vector2.DistanceSquared(at, Positions[count - 1]);
            if (gap > 65f * 65f) break;
            if (gap < .25f) continue;
            Positions[count++] = at;
        }
        if (count < 3) return;
        for (int i = 0; i < count; i++)
        {
            Vector2 tangent = (Positions[Math.Max(0, i - 1)] - Positions[Math.Min(count - 1, i + 1)]).SafeNormalize(Vector2.UnitX);
            Vector2 normal = new(-tangent.Y, tangent.X);
            float age = i / (float)(count - 1);
            Vector2 offset = normal * (6.2f * MathHelper.Lerp(1f, .69f, age));
            Vector2 pos = Positions[i] - Main.screenPosition;
            Color opacity = Color.White * .91f;
            Mesh[2 * i] = new(new Vector3(pos + offset, 0), opacity, new(age, 0));
            Mesh[2 * i + 1] = new(new Vector3(pos - offset, 0), opacity, new(age, 1));
        }

        material ??= ModContent.Request<Effect>(Root + "PlatinumWhiteTrail", AssetRequestMode.ImmediateLoad).Value;
        string cal = "CalamityMod/ExtraTextures/GreyscaleGradients/EternityStreak";
        noise ??= ModContent.Request<Texture2D>(ModLoader.HasMod("CalamityMod") && ModContent.HasAsset(cal) ? cal : Root + "WhiteStreak",
            AssetRequestMode.ImmediateLoad).Value;
        material.Parameters["StreakTexture"].SetValue(noise);
        material.Parameters["Transform"].SetValue(Main.GameViewMatrix.TransformationMatrix *
            Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, 0, 1));
        material.Parameters["Time"].SetValue(Main.GlobalTimeWrappedHourly);
        var gpu = Main.spriteBatch.GraphicsDevice;
        Main.spriteBatch.End();
        try
        {
            gpu.BlendState = BlendState.AlphaBlend;
            gpu.DepthStencilState = DepthStencilState.None;
            gpu.RasterizerState = RasterizerState.CullNone;
            material.CurrentTechnique.Passes[0].Apply();
            gpu.DrawUserPrimitives(PrimitiveType.TriangleStrip, Mesh, 0, count * 2 - 2);
        }
        finally
        {
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
                DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }
    }
}

public sealed class PlatinumMiracleVisualSystem : ModSystem
{
    public override void Unload() => PlatinumMiracleVisuals.Reset();
}
