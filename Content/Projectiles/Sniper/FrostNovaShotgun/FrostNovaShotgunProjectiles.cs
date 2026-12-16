using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Items.BossArsenal.FrostNovaShotgun;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.FrostNovaShotgun;

// A single visual projectile per shot. It never holds itemTime open or handles input.
public sealed class FrostNovaWhiteoutHoldout : ModProjectile
{
    public override string Texture => FrostNovaWhiteoutShotgun.AssetRoot + "FrostNovaWhiteoutShotgun";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = FrostNovaWhiteoutShotgun.RightTicks;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;
    private static float Arm(Player owner, Vector2 direction) =>
        direction.ToRotation() * owner.gravDir - MathHelper.PiOver2;
    internal static Vector2 Muzzle(Player owner, Vector2 aim) =>
        owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, Arm(owner, aim))
        + aim * FrostNovaWhiteoutShotgun.MuzzleDistance + Vector2.UnitY * owner.gfxOffY;

    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        int duration = Math.Max(1, (int)Projectile.ai[0]);
        int tick = (int)Projectile.ai[2]++;
        if (!owner.active || owner.dead || owner.HeldItem.ModItem is not FrostNovaWhiteoutShotgun || tick >= duration)
        {
            Projectile.Kill();
            return;
        }

        Projectile.timeLeft = duration - tick;
        owner.heldProj = Projectile.whoAmI;
        int facing = Projectile.velocity.X < 0f ? -1 : 1;
        owner.ChangeDir(facing);
        Projectile.spriteDirection = facing * (int)owner.gravDir;
        float t = tick * FrostNovaWhiteoutShotgun.LeftTicks / (float)duration;
        float lift = t < 4f ? MathHelper.SmoothStep(0f, 1f, t / 4f)
            : 1f - MathHelper.SmoothStep(0f, 1f, (t - 4f) / 20f);
        float kick = MathHelper.ToRadians(Projectile.ai[1] == 2 ? 21f : 15f) * lift;
        Vector2 barrel = Projectile.velocity.RotatedBy(-kick * Projectile.spriteDirection);
        Projectile.rotation = barrel.ToRotation();
        owner.itemRotation = (barrel * facing).ToRotation();
        float arm = Arm(owner, barrel);
        var stretch = lift > .5f ? Player.CompositeArmStretchAmount.ThreeQuarters : Player.CompositeArmStretchAmount.Full;
        owner.SetCompositeArmFront(true, stretch, arm);
        owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, arm - .2f * facing);
        Projectile.Center = owner.GetFrontHandPosition(stretch, arm) + Vector2.UnitY * owner.gfxOffY;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D image = TextureAssets.Projectile[Type].Value;
        bool flipped = Projectile.spriteDirection < 0;
        // Trigger (24,21), barrel tip (72,12) in the 76x32 texture.
        Vector2 grip = new(24f, flipped ? image.Height - 21f : 21f);
        float angle = Projectile.rotation + MathF.Atan2(9f, 48f) * Projectile.spriteDirection;
        Main.EntitySpriteDraw(image, Projectile.Center - Main.screenPosition, null, lightColor, angle, grip,
            Projectile.scale, flipped ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);
        return false;
    }
}

// Body and linear spark composition: RR EndothermicEnergyBulletPROJ, and optional
// native DrainLineBloom.png from the installed Calamity Mod (Azafure, LLC).
// https://github.com/CalamityTeam/CalamityModPublic
public sealed class FrostNovaCryogenicPellet : ModProjectile
{
    internal const int Size = 4, Updates = 4, Life = 300, Penetration = 1;
    internal const float Range = 100f * 16f;
    private static readonly Color Ice = Color.Cyan;
    public override string Texture => FrostNovaWhiteoutShotgun.AssetRoot + "DrainLineFallback";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 6;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = Size;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = Penetration;
        Projectile.timeLeft = Life;
        Projectile.MaxUpdates = Updates;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    internal static bool EmitsAt(int timeLeft) => timeLeft <= 295 && timeLeft % 3 == 0;

    public override void AI()
    {
        // MaxUpdates and the randomized pellet speed affect flight time, never the range.
        if (Projectile.ai[0] >= Range)
        {
            Projectile.Kill();
            return;
        }
        float remaining = Range - Projectile.ai[0];
        float step = Projectile.velocity.Length();
        if (step >= remaining)
            Projectile.velocity *= remaining / step;
        Projectile.ai[0] += Math.Min(step, remaining);
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
        if (Main.dedServ) return;
        Lighting.AddLight(Projectile.Center, Color.Lerp(Color.Blue, Color.AliceBlue, .5f).ToVector3() * .49f);
        if (!EmitsAt(Projectile.timeLeft)) return;
        int count = Main.rand.Next(1, 3);
        for (int i = 0; i < count && ParticleManager.activeParticles.Count < 2200; i++)
            new FrostNovaCryogenicLine(Projectile.Center - Projectile.velocity * 3f, -Projectile.velocity * .05f).Spawn();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D tex = EffectAlphaMasks.ForAlphaBlend(FrostNovaCryogenicArt.Line);
        Vector2 origin = tex.Size() / 2f;
        for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
        {
            if (Projectile.oldPos[i] == Vector2.Zero) continue;
            float fade = (Projectile.oldPos.Length - i) / (float)Projectile.oldPos.Length;
            Vector2 at = Projectile.oldPos[i] + Projectile.Size * .5f - Main.screenPosition;
            Main.EntitySpriteDraw(tex, at, null, (Ice with { A = 0 }) * (.7f * fade),
                Projectile.oldRot[i], origin, Projectile.scale, SpriteEffects.None, 0f);
        }
        Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, Ice with { A = 0 },
            Projectile.rotation, origin, Projectile.scale, SpriteEffects.None, 0f);
        return false;
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ || timeLeft <= 0) return;
        for (int i = 0; i < 5; i++)
        {
            Dust snow = Dust.NewDustPerfect(Projectile.Center, i % 2 == 0 ? DustID.IceTorch : DustID.Snow,
                Main.rand.NextVector2Circular(2.1f, 2.1f), 90, Color.White, Main.rand.NextFloat(.45f, .72f));
            snow.noGravity = true;
        }
    }
}

internal static class FrostNovaCryogenicArt
{
    private static Texture2D line;
    internal static Texture2D Line
    {
        get
        {
            const string source = "CalamityMod/Particles/DrainLineBloom";
            return line ??= ModContent.Request<Texture2D>(ModLoader.HasMod("CalamityMod") && ModContent.HasAsset(source)
                ? source : FrostNovaWhiteoutShotgun.AssetRoot + "DrainLineFallback", AssetRequestMode.ImmediateLoad).Value;
        }
    }
    internal static void Reset() => line = null;
}

public sealed class FrostNovaCryogenicLine : Particle
{
    public override string TexturePath => FrostNovaWhiteoutShotgun.AssetRoot + "DrainLineFallback";
    public override BlendState DrawBlendState => BlendState.Additive;

    public FrostNovaCryogenicLine(Vector2 at, Vector2 drift)
    {
        Position = at;
        Velocity = drift;
        Scale = 2f;
        Lifetime = 5;
    }

    public override void Update()
    {
        Scale *= .95f;
        Color = Color.Cyan * (.65f * (1 - MathF.Pow(LifetimeRatio, 3)));
        Velocity *= .95f;
        Rotation = Velocity.ToRotation() + MathHelper.PiOver2;
    }

    public override void Draw()
    {
        Texture2D tex = FrostNovaCryogenicArt.Line;
        Vector2 at = Position - Main.screenPosition;
        Vector2 scale = new Vector2(.5f, 1.6f) * Scale;
        Main.spriteBatch.Draw(tex, at, null, Color, Rotation, tex.Size() / 2f, scale, SpriteEffects.None, 0f);
        Main.spriteBatch.Draw(tex, at, null, Color, Rotation, tex.Size() / 2f, scale * new Vector2(.45f, 1f), SpriteEffects.None, 0f);
    }
}

public sealed class FrostNovaShotgunVisualSystem : ModSystem
{
    public override void Unload() => FrostNovaCryogenicArt.Reset();
}

// Copy of the timing, dimensions, flight/collision and debuff rules of RR BrassBeastHeavySmoke.
// Only the emitted dust kinds and colors are inverted into ice and snow.
public sealed class FrostNovaWhiteoutCloud : ModProjectile
{
    internal const int NormalSize = 300, LateSize = 660, Updates = 10, Life = 120, TargetCooldown = 2;
    internal const int DustMinimum = 38, DustMaximum = 51, ImpactPerLayer = 12;
    private ulong lastImpactFx = ulong.MaxValue;
    internal const float Speed = 10f;
    private static readonly SoundStyle Discharge = new(FrostNovaWhiteoutShotgun.AssetRoot + "WhiteoutDischarge") { Volume = 2f };
    public override string Texture => "ArknightsMod/Assets/null";
    private Vector2 direction;

    internal static int SizeFor(bool moonLordDown) => moonLordDown ? LateSize : NormalSize;

    public override void SetDefaults()
    {
        // RR's GetGood 1660 assignment is overwritten with 660, including GetGood worlds.
        Projectile.width = Projectile.height = SizeFor(NPC.downedMoonlord);
        Projectile.friendly = true;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = -1;
        Projectile.MaxUpdates = Updates;
        Projectile.timeLeft = Life;
        Projectile.usesIDStaticNPCImmunity = true;
        Projectile.idStaticNPCHitCooldown = TargetCooldown;
    }

    public override void OnSpawn(IEntitySource source)
    {
        direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        if (Main.dedServ) return;
        SoundEngine.PlaySound(Discharge, Projectile.Center);
        float strength = 25f * Utils.GetLerpValue(1000f, 0f, Vector2.Distance(Projectile.Center, Main.LocalPlayer.Center), true);
        if (Main.LocalPlayer.active) Main.LocalPlayer.GetModPlayer<FrostNovaWhiteoutShake>().Add(strength);
    }

    public override void AI()
    {
        if (Main.dedServ || Projectile.numUpdates != -1) return;
        if (direction == Vector2.Zero) direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        int count = Main.rand.Next(DustMinimum, DustMaximum + 1);
        for (int i = 0; i < count; i++)
        {
            float angle = MathHelper.ToRadians(-45 + Main.rand.NextFloat(90f));
            Vector2 velocity = direction.RotatedBy(angle) * Main.rand.NextFloat(10f, 40f);
            bool sparkle = Main.rand.NextBool();
            Dust dust = Dust.NewDustPerfect(Projectile.Center, sparkle ? DustID.IceTorch : DustID.Snow,
                velocity, 100, sparkle ? new Color(151, 224, 255) : Color.White,
                Main.rand.NextFloat(1.75f, 3.2f));
            dust.noGravity = true;
        }
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        // Original RR gameplay, independent of the frosty presentation.
        target.AddBuff(BuffID.OnFire, 300);
        target.AddBuff(BuffID.CursedInferno, 300);
        if (NPC.downedMoonlord)
        {
            target.AddBuff(BuffID.Daybreak, 300);
            if (ModLoader.TryGetMod("CalamityMod", out Mod calamity))
            {
                Apply("ElementalMix");
                Apply("HolyFlames");
                if (Main.getGoodWorld)
                {
                    Apply("Dragonfire");
                    Apply("GodSlayerInferno");
                }
                void Apply(string name)
                {
                    if (calamity.TryFind<ModBuff>(name, out var buff))
                        target.AddBuff(buff.Type, 300);
                }
            }
        }
        if (Main.dedServ || lastImpactFx == Main.GameUpdateCount) return;
        lastImpactFx = Main.GameUpdateCount;
        Burst(target.Center, DustID.IceTorch, 6f, 10f, new Color(144, 219, 255));
        Burst(target.Center, DustID.Snow, 4f, 8f, Color.White);
    }

    private static void Burst(Vector2 at, int type, float min, float max, Color tint)
    {
        for (int i = 0; i < ImpactPerLayer; i++)
        {
            float angle = MathHelper.ToRadians(-30 + Main.rand.NextFloat(60f));
            Vector2 velocity = -Vector2.UnitY.RotatedBy(angle) * Main.rand.NextFloat(min, max);
            Dust.NewDustPerfect(at, type, velocity, 100, tint, Main.rand.NextFloat(1.25f, 2.2f)).noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor) => false;
}

public sealed class FrostNovaWhiteoutShake : ModPlayer
{
    private float strength;
    internal void Add(float strength) => this.strength = Math.Max(this.strength, strength);
    public override void ModifyScreenPosition()
    {
        if (strength <= .05f) { strength = 0f; return; }
        Main.screenPosition += Main.rand.NextVector2Circular(strength, strength);
        strength *= .76f;
    }
}
