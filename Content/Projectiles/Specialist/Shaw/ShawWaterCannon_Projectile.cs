using System;
using ArknightsMod.Content.Projectiles.Charged;
using ArknightsMod.Content.Items.Weapons.Specialist.Shaw;
using Terraria.GameContent;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Specialist.Shaw;

// Ordinary right-click. Retain the original projectile ID and sprite.
public sealed class ShawWaterCannon_Projectile : ModProjectile
{
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 10;
        Projectile.timeLeft = 14000; // Beyond the diagonal of a large world at 12 px/tick.
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.tileCollide = Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        if (!WorldGen.InWorld((int)(Projectile.Center.X / 16), (int)(Projectile.Center.Y / 16), 4))
        { Projectile.Kill(); return; }
        if (Main.dedServ || !ChargedOperatorVfx.Visible(Projectile.Center)) return;
        if (Projectile.localAI[0]++ == 0) ShawSplash.Muzzle(Projectile, false);
        Vector2 side = Projectile.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
        for (int i = -1; i <= 1; i += 2)
        {
            Dust d = Dust.NewDustPerfect(Projectile.Center + side * (3 * i), DustID.Water_Snow,
                Projectile.velocity * .22f + side * (i * Main.rand.NextFloat(.2f, 1.4f)), 70, default, 1.18f);
            d.noGravity = true;
        }
    }

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        ShawSplash.Spawn(Projectile, Projectile.Center, ShawAction.Spray);
        return true;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        ShawCombat.Push(Projectile, target, Projectile.velocity.SafeNormalize(Vector2.UnitX), .45f);
        ShawSplash.Spawn(Projectile, target.Center, ShawAction.Spray);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        ShawSplash.DrawJet(Projectile, lightColor, false);
        return false;
    }
}

public sealed class ShawSkillWater : ModProjectile
{
    private ShawAction Action => (ShawAction)Projectile.ai[1];
    public override string Texture => "Terraria/Images/MagicPixel";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 7;
        Projectile.tileCollide = Projectile.ignoreWater = true;
        Projectile.timeLeft = 22;
        Projectile.netImportant = true;
    }

    public override bool? CanDamage() => false;

    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead || player.CCed || player.noItems || player.HeldItem.ModItem is not ShawAxe ||
            Projectile.localAI[0]++ >= MathF.Abs(Projectile.ai[0]))
        {
            Projectile.Kill();
            return;
        }

        Projectile.velocity.Y += .16f;
        bool high = Action == ShawAction.HighPressure;
        if (Projectile.localAI[0] == 1) ShawSplash.Muzzle(Projectile, high);
        if (!Main.dedServ)
            Dust.NewDustPerfect(Projectile.Center, DustID.Water_Snow, -Projectile.velocity * .2f, 75, default, 1.25f).noGravity = true;

        if (Projectile.owner != Main.myPlayer) return;
        NPC primary = ShawCombat.WaterContact(Projectile);
        if (primary == null) return;
        if (Projectile.ai[0] >= 0 || ShawCombat.Spend(player, Action))
        {
            Vector2 at = primary.Center;
            foreach (int id in ShawCombat.Splash(at, primary.whoAmI, high ? int.MaxValue : 2))
                ShawCombat.Hit(Projectile, id, high ? 300 : 150);
            ShawSplash.Spawn(Projectile, at, Action);
        }
        Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        ShawSplash.DrawJet(Projectile, lightColor, Action == ShawAction.HighPressure);
        return false;
    }
}

public sealed class ShawImpact : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.DamageType = DamageClass.MeleeNoSpeed;
        Projectile.friendly = true;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool PreDraw(ref Color lightColor) => false;
    public override bool? CanHitNPC(NPC target) => target.whoAmI == (int)Projectile.ai[0] - 1 && target.active ? null : false;
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) => modifiers.DisableCrit();

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.ai[1] == 100)
        {
            ShawSplash.Spawn(Projectile, target.Center, ShawAction.Swing);
            return;
        }
        ShawCombat.Push(Projectile, target, Projectile.ai[2].ToRotationVector2(), 1f);
    }
}

// One flash per impact point, independent of the number of enemies caught in the splash.
public sealed class ShawSplash : ModProjectile
{
    private const int Life = 14;
    private static readonly Color Aqua = new(68, 222, 252);
    private static readonly Color Blue = new(68, 160, 252);
    public override string Texture => "Terraria/Images/MagicPixel";

    internal static void Spawn(Projectile source, Vector2 at, ShawAction action)
    {
        if (source.owner == Main.myPlayer)
            Projectile.NewProjectile(source.GetSource_FromThis(), at, Vector2.Zero, ModContent.ProjectileType<ShawSplash>(),
                0, 0, source.owner, (int)action, source.velocity.ToRotation());
    }

    internal static void Muzzle(Projectile shot, bool high)
    {
        if (!ChargedOperatorVfx.Visible(shot.Center)) return;
        Vector2 axis = shot.velocity.SafeNormalize(Vector2.UnitX);
        ChargedOperatorVfx.Sparkle(shot.Center, axis * .35f, Aqua, axis.ToRotation(), high ? 1.45f : .86f);
        for (int i = 0; i < (high ? 15 : 8); i++)
            Dust.NewDustPerfect(shot.Center, DustID.Water_Snow,
                axis.RotatedByRandom(.55f) * Main.rand.NextFloat(1f, 4f), 90, default, 1.1f).noGravity = true;
    }

    internal static void DrawJet(Projectile shot, Color light, bool high)
    {
        Vector2 axis = shot.velocity.SafeNormalize(Vector2.UnitX);
        bool basic = shot.ModProjectile is ShawWaterCannon_Projectile;
        float maxTail = basic ? 54f : high ? 34f : 22f;
        float speed = Math.Clamp(shot.velocity.Length(), 1f, 25f);
        float length = Math.Clamp((shot.localAI[0] - .28f) * speed, 1f, maxTail);
        // Narrow, dim headwaters feed a brighter meniscus instead of a flat rectangular bar.
        Vector2 start = shot.Center - axis * length;
        Vector2 prev = start;
        for (int i = 1; i <= 6; i++)
        {
            float t = i / 6f;
            Vector2 next = Vector2.Lerp(start, shot.Center, t);
            float fade = t * t;
            float width = MathHelper.Lerp(.6f, basic ? 8.4f : high ? 6.3f : 4.1f, t);
            ChargedOperatorVfx.Line(prev, next, Blue * (fade * .31f), width * 1.45f);
            ChargedOperatorVfx.Line(prev, next, Aqua * (fade * .74f), width * .62f);
            ChargedOperatorVfx.Line(prev, next, Color.Lerp(Aqua, Color.White, .49f) * (fade * .9f), width * .23f);
            prev = next;
        }
        CombatLight.Spot(shot.Center-axis*5,high?58:31,high?21:13,axis.ToRotation(),Aqua,.58f);
        for(int j=-1;j<=1;j+=2)
        {
            float wobble=2f*MathF.Sin(shot.localAI[0]*.26f+j);
            CombatLight.Arc(shot.Center-axis*length*.5f,axis.ToRotation(),length*.48f,
                (high?12:6)+wobble,j*.29f,j*2.42f,high?4:2.4f,Aqua,.68f,10);
        }
        var tex = TextureAssets.Projectile[ModContent.ProjectileType<ShawWaterCannon_Projectile>()].Value;
        Main.EntitySpriteDraw(tex, shot.Center - Main.screenPosition, null, Color.Lerp(light, Color.White, .64f),
            axis.ToRotation(), tex.Size() * .5f, basic ? 1.07f : high ? 1.22f : .92f, SpriteEffects.None);
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = Life;
    }

    public override bool? CanDamage() => false;

    public override void AI()
    {
        if (Main.dedServ || Projectile.timeLeft != Life) return;
        ShawAction action = (ShawAction)Projectile.ai[0];
        if (action == ShawAction.Swing)
        {
            SoundEngine.PlaySound(SoundID.Item10 with { Volume = .42f, Pitch = -.18f }, Projectile.Center);
            return;
        }
        bool high = action == ShawAction.HighPressure;
        SoundEngine.PlaySound(SoundID.Splash with { Volume = high ? .56f : .32f, Pitch = high ? -.25f : .25f }, Projectile.Center);
        int count = high ? 25 : action == ShawAction.Steam ? 15 : 9;
        for (int i = 0; i < count; i++)
            Dust.NewDustPerfect(Projectile.Center, DustID.Water_Snow, Main.rand.NextVector2Circular(high ? 5f : 3f, 4f),
                60, default, high ? 1.6f : 1.1f).noGravity = true;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        ShawAction action = (ShawAction)Projectile.ai[0];
        float t = 1f - Projectile.timeLeft / (float)Life;
        float scale = action switch { ShawAction.HighPressure => 1.4f, ShawAction.Steam => 1f, _ => .72f };
        float fade = 1f - t;
        Vector2 at = Projectile.Center;
        using var pass = new ChargedOperatorVfx.Pass(true);
        if (action != ShawAction.Swing)
            ChargedOperatorVfx.Sprite("RuptureRing", at, new Vector2((27f + t * 68f) * scale), Blue * (fade * .70f), t * .4f);
        Color glint = action == ShawAction.Swing ? new Color(255, 207, 131) : Aqua;
        ChargedOperatorVfx.Sprite("StarCore", at, new Vector2(59f, 49f) * scale * fade, glint * (fade * .72f), -.6f + t);
        ChargedOperatorVfx.Sprite("LinearSpark", at, new Vector2(76f, 12f) * scale * fade, Color.White * (fade * .78f), Projectile.ai[1] - .42f);
        return false;
    }
}
