using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using FX = ArknightsMod.Content.Items.BossArsenal.Crazelyseon.CrazelyseonGnawingRRVisualSystem;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

public sealed class CrazelyseonVoidpiercer : CrazelyseonLootWeapon
{
    public override void SetDefaults()
    {
        Item.damage = 3188;
        Defaults(DamageClass.Ranged, 18, 3f);
        Item.noUseGraphic = true;
        Item.channel = true;
        Item.autoReuse = false;
        Item.shoot = ModContent.ProjectileType<CrazelyseonVoidpiercerHoldout>();
        Item.shootSpeed = 1f;
    }

    public override bool CanUseItem(Player player) => player.ownedProjectileCounts[Item.shoot] == 0;
}

public sealed class CrazelyseonVoidpiercerHoldout : ModProjectile
{
    internal const int ChargeTicks = 90;
    private const int FirstStage = 60, RecoilTicks = 17;
    private int ShotDelay => Projectile.ai[0] >= FirstStage ? 3 : 5;
    private const float MuzzleOffset = 34f;
    public override string Texture => CrazelyseonLootWeapon.AssetRoot + nameof(CrazelyseonVoidpiercer);

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.tileCollide = false;
        Projectile.timeLeft = 2;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        bool local = Main.myPlayer == Projectile.owner;
        if (!player.active || player.dead || player.CCed || player.noItems ||
            player.HeldItem.type != ModContent.ItemType<CrazelyseonVoidpiercer>())
        {
            Projectile.Kill();
            return;
        }

        // Short releases fire the energy already stored. The last third of the
        // charge accelerates the volley and finally condenses it into one eclipse.
        if (local && Projectile.ai[1] == 0f && !player.channel && Projectile.ai[0] < ChargeTicks)
        {
            int count = Math.Min(5, 1 + (int)Projectile.ai[0] / 15);
            Projectile.ai[2] = count;
            Projectile.ai[1] = 7 + (count - 1) * ShotDelay;
            Projectile.netUpdate = true;
        }

        Vector2 hand = player.RotatedRelativePoint(player.MountedCenter);
        if (local && Projectile.ai[1] <= 0f && player.channel)
        {
            Vector2 aim = (Main.MouseWorld - hand).SafeNormalize(new Vector2(player.direction, 0f));
            if (Vector2.DistanceSquared(aim, Projectile.velocity) > .0013f)
            {
                Projectile.velocity = aim;
                Projectile.netUpdate = true;
            }
        }
        Vector2 axis = Projectile.velocity.SafeNormalize(new Vector2(player.direction, 0f));
        int facing = axis.X >= 0 ? 1 : -1;
        float charge = Projectile.ai[0] / ChargeTicks;
        float kick = Projectile.ai[1] <= 0 ? 0f : charge >= 1f
            ? 17f * MathF.Pow(Projectile.ai[1] / RecoilTicks, 1.8f)
            : 5f * Math.Min(1f, Projectile.ai[1] / 7f);
        float tremor = Projectile.ai[1] <= 0 ? charge * charge * 2.8f : 0f;
        float phase = (Main.GameUpdateCount % 36000) * 2.47f + Projectile.identity;
        Vector2 shake = new Vector2(MathF.Sin(phase), MathF.Cos(phase * 1.24f)) * tremor;
        Projectile.Center = hand + axis * (12f - kick) + shake;
        Projectile.rotation = axis.ToRotation();
        player.ChangeDir(facing);
        player.heldProj = Projectile.whoAmI;
        player.itemTime = player.itemAnimation = 2;
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, axis.ToRotation() - MathHelper.PiOver2);
        Projectile.timeLeft = 2;
        Vector2 muzzle = Projectile.Center + axis * MuzzleOffset;

        if (Projectile.ai[1] > 0)
        {
            if (local && Projectile.ai[2] > 0f && Projectile.ai[1] == 7f + (Projectile.ai[2] - 1f) * ShotDelay)
            {
                Projectile.ai[2]--;
                if (!Collision.CanHitLine(hand, 1, 1, muzzle, 1, 1)) muzzle = hand + axis * 4f;
                float variance = MathF.Sin(Projectile.ai[2] * 2.4f) * .036f;
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, axis.RotatedBy(variance) * (17f + charge * 5f),
                    ModContent.ProjectileType<CrazelyseonEclipseShard>(), Math.Max(1, (int)(Projectile.damage * (.33f + .075f * charge))),
                    Projectile.knockBack, Projectile.owner, 0f, 0f, charge);
            }
            if (--Projectile.ai[1] <= 0f) Projectile.Kill();
            return;
        }

        if (!local || player.channel)
            Projectile.ai[0] = Math.Min(ChargeTicks, Projectile.ai[0] + 1f);
        float progress = Projectile.ai[0] / ChargeTicks;
        CrazelyseonVoidpiercerVisual.Charge(muzzle, progress);
        if (!Main.dedServ && Projectile.ai[0] < ChargeTicks && Projectile.ai[0] % 15 == 0)
        {
            bool level = Projectile.ai[0] == FirstStage;
            SoundEngine.PlaySound(SoundID.Item15 with { Pitch = -.42f + progress * 1.16f, Volume = level ? .63f : .34f }, muzzle);
            FX.Punch(muzzle, axis, level ? 2.8f : 1f + progress, 7);
            FX.Jet(muzzle, -axis, level ? 13 : 6, 5f, .48f);
        }
        if (Projectile.ai[0] < ChargeTicks) return;
        if (Projectile.localAI[0] == 0)
        {
            Projectile.localAI[0] = 1;
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item4 with { Pitch = .31f, Volume = .65f }, muzzle);
                CrazelyseonVoidpiercerVisual.Burst(muzzle, 18, 4f);
                FX.Punch(muzzle, axis, 3.7f, 10);
                FX.Jet(muzzle, axis, 22, 9f, MathHelper.Pi);
            }
        }
        if (!local || player.channel) return;
        Projectile.ai[1] = RecoilTicks;
        Projectile.netUpdate = true;
        if (!Collision.CanHitLine(hand, 1, 1, muzzle, 1, 1)) muzzle = hand + axis * 4f;
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, axis * 18f,
            ModContent.ProjectileType<CrazelyseonEclipseShot>(), Projectile.damage, Projectile.knockBack, Projectile.owner);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D body = TextureAssets.Projectile[Type].Value;
        float angle = Projectile.rotation;
        SpriteEffects flip = Projectile.velocity.X < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Main.EntitySpriteDraw(body, Projectile.Center - Main.screenPosition, null,
            Color.Lerp(lightColor, new Color(225, 205, 148), Projectile.ai[0] / ChargeTicks * .28f),
            angle, body.Size() * .5f, 1f, flip);
        Texture2D glow = ModContent.Request<Texture2D>(CrazelyseonLootWeapon.AssetRoot + "VoidpiercerGlow").Value;
        Main.EntitySpriteDraw(glow, Projectile.Center - Main.screenPosition, null,
            Color.White * MathHelper.Clamp(Projectile.ai[0] / (float)ChargeTicks, 0f, 1f),
            angle, body.Size() * .5f, 1f, flip);
        if (Projectile.ai[1] <= 0 && Projectile.ai[0] > 6)
        {
            float progress = Projectile.ai[0] / ChargeTicks;
            float size = MathHelper.Lerp(11f, 88f, progress * progress);
            float pulse = MathF.Sin(Main.GlobalTimeWrappedHourly * 22f) * 2.2f;
            Vector2 eye = Projectile.Center + angle.ToRotationVector2() * (MuzzleOffset + size * .13f);
            CrazelyseonVoidpiercerVisual.Orb(eye, size + pulse, Math.Min(1f, progress * 2.2f));
        }
        return false;
    }
}

public sealed class CrazelyseonEclipseShot : ModProjectile
{
    internal const int WaveCount = 6;
    internal const int WaveInterval = 12;
    internal const int AttachedTicks = 99;
    public override string Texture => "Terraria/Images/MagicPixel";
    private NPC Target
    {
        get
        {
            int index = (int)Projectile.ai[0] - 1;
            if ((uint)index >= Main.maxNPCs) return null;
            NPC npc = Main.npc[index];
            return npc.active && npc.life > 0 && npc.type == (int)Projectile.ai[2] ? npc : null;
        }
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 39;
        Projectile.timeLeft = 107;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.friendly = true;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override bool? CanDamage() => Projectile.ai[0] == 0 ? null : false;
    public override bool ShouldUpdatePosition() => Projectile.ai[0] == 0;
    public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
    {
        if (!Main.dedServ)
        {
            SoundEngine.PlaySound(SoundID.Item122 with { Pitch = -.37f, Volume = .74f }, Projectile.Center);
            CrazelyseonVoidpiercerVisual.Burst(Projectile.Center, 24, 8f);
            FX.Punch(Projectile.Center, -Projectile.velocity, 6.2f, 13);
            FX.Jet(Projectile.Center, Projectile.velocity, 26, 17f, .38f);
            FX.Jet(Projectile.Center, -Projectile.velocity, 11, 8f, .75f);
        }
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.ai[0] != 0) return;
        if (Main.myPlayer == Projectile.owner)
            foreach (Projectile old in Main.ActiveProjectiles)
                if (old.owner == Projectile.owner && old.type == Type &&
                    old.whoAmI != Projectile.whoAmI && old.ai[0] == target.whoAmI + 1)
                    old.Kill();

        Projectile.ai[0] = target.whoAmI + 1;
        Projectile.ai[1] = 0;
        Projectile.ai[2] = target.type;
        Projectile.Center = target.Center;
        Projectile.velocity = Vector2.Zero;
        Projectile.tileCollide = false;
        Projectile.timeLeft = AttachedTicks;
        Projectile.netUpdate = true;
    }

    public override void AI()
    {
        if (Projectile.ai[0] == 0)
        {
            if (!Main.dedServ && Main.rand.NextBool(2))
                CrazelyseonVoidpiercerVisual.Mote(Projectile.Center + Main.rand.NextVector2Circular(15f, 15f), Projectile.velocity * -.12f, .9f);
            return;
        }

        NPC target = Target;
        if (target == null) { Projectile.Kill(); return; }
        Projectile.Center = target.Center;
        Projectile.velocity = Vector2.Zero;
        Projectile.tileCollide = false;
        int age = (int)++Projectile.ai[1];
        if (age >= AttachedTicks) { Projectile.Kill(); return; }
        Projectile.timeLeft = AttachedTicks - age + 2;
        if (!Main.dedServ && Projectile.localAI[0]++ == 0)
        {
            CrazelyseonVoidpiercerVisual.Burst(Projectile.Center, 31, 8f);
            FX.Punch(Projectile.Center, Vector2.UnitY, 4.7f, 11);
            FX.Jet(Projectile.Center, Vector2.UnitX, 32, 16f, MathHelper.Pi);
            SoundEngine.PlaySound(SoundID.Item74 with { Pitch = -.28f, Volume = .56f }, Projectile.Center);
        }
        if (!Main.dedServ && age % 3 == 0)
        {
            Vector2 stream = (-.34f + .1f * MathF.Sin(age * .11f)).ToRotationVector2();
            FX.Jet(Projectile.Center + stream * 21f, stream, 3, 10f, .23f);
            FX.Jet(Projectile.Center - stream * 21f, -stream, 3, 10f, .23f);
        }
        if (age < 5 || (age - 5) % WaveInterval != 0) return;
        int wave = (age - 5) / WaveInterval;
        if (wave >= WaveCount) return;

        // Four converging streaks mark each wave. Only one is a damage carrier.
        float angle = wave * 2.39996f + Projectile.identity * .618034f;
        for (int i = 0; i < 4; i++)
        {
            Vector2 ray = (angle + i * MathHelper.PiOver2).ToRotationVector2();
            float reach = 112f + 14f * ((wave + i * 3) % 5);
            Vector2 start = Projectile.Center + ray * reach;
            if (i == 0 && Main.myPlayer == Projectile.owner)
            {
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), start, -ray * 13f,
                    ModContent.ProjectileType<CrazelyseonEclipseShard>(), Math.Max(1, (int)(Projectile.damage * .24f)),
                    0f, Projectile.owner, Projectile.ai[0], Projectile.ai[2]);
            }
            else if (!Main.dedServ && i != 0)
                CrazelyseonVoidpiercerVisual.Streak(start, -ray * (reach / 11f));
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        bool stuck = Projectile.ai[0] != 0;
        float pulse = .85f + .15f * MathF.Sin((float)Main.GlobalTimeWrappedHourly * 22f);
        float fade = MathHelper.Clamp(Projectile.timeLeft / 15f, 0f, 1f);
        if (!stuck && Projectile.velocity.LengthSquared() > 1)
        {
            Vector2 axis = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            for (int i = 4; i > 0; i--)
                CrazelyseonVoidpiercerVisual.Halo(Projectile.Center - axis * (i * 9), 32f - i * 4, .26f / i);
        }
        float diameter = stuck ? 146f + 20f * pulse : 108f;
        CrazelyseonVoidpiercerVisual.Orb(Projectile.Center, diameter * (.67f + .33f * fade), fade);
        return false;
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ) return;
        FX.Jet(Projectile.Center, Vector2.UnitX, 32, 14f, MathHelper.Pi);
        FX.Punch(Projectile.Center, Vector2.UnitY, 3.6f, 9);
        SoundEngine.PlaySound(SoundID.Item14 with { Pitch = .22f, Volume = .55f }, Projectile.Center);
    }
}

public sealed class CrazelyseonEclipseShard : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 14;
        Projectile.timeLeft = 24;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.penetrate = 1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }
    private bool FreeShot => Projectile.ai[0] == 0f;
    public override bool? CanHitNPC(NPC target) =>
        FreeShot || (target.whoAmI == (int)Projectile.ai[0] - 1 && target.type == (int)Projectile.ai[1]) ? null : false;

    public override void AI()
    {
        if (FreeShot)
        {
            Projectile.tileCollide = false;
            if (Projectile.localAI[0]++ == 0)
            {
                Projectile.timeLeft = 42;
                if (Main.dedServ) return;
                SoundEngine.PlaySound(SoundID.Item91 with { Pitch = -.25f + .55f * Projectile.ai[2], Volume = .47f }, Projectile.Center);
                FX.Jet(Projectile.Center, Projectile.velocity, 6, 10f, .32f);
            }
            return;
        }
        int index = (int)Projectile.ai[0] - 1;
        if ((uint)index >= Main.maxNPCs || !Main.npc[index].active ||
            Main.npc[index].life <= 0 || Main.npc[index].type != (int)Projectile.ai[1])
        {
            Projectile.Kill();
            return;
        }
        Vector2 delta = Main.npc[index].Center - Projectile.Center;
        Projectile.velocity = delta.SafeNormalize(Vector2.Zero) * Math.Min(delta.Length(), 19f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 axis = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        CrazelyseonLootFx.Line(Projectile.Center - axis * 26f, Projectile.Center,
            new Color(239, 132, 32) * .52f, 3.8f);
        CrazelyseonLootFx.Line(Projectile.Center - axis * 14f, Projectile.Center,
            new Color(255, 226, 123) * .88f, 2f);
        CrazelyseonVoidpiercerVisual.Halo(Projectile.Center, 13f, .6f);
        return false;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        CrazelyseonVoidpiercerVisual.Burst(Projectile.Center, 8, 5f);
        FX.Jet(Projectile.Center, Projectile.velocity, 9, 9f, 1.18f);
    }
}

internal static class CrazelyseonVoidpiercerVisual
{
    public static void Mote(Vector2 at, Vector2 velocity, float scale)
    {
        if (Main.dedServ) return;
        Dust dust = Dust.NewDustPerfect(at, DustID.GoldFlame, velocity, 25, new Color(255, 184, 47), scale);
        dust.noGravity = true;
        dust.noLight = true;
    }
    public static void Burst(Vector2 at, int n, float speed)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < n; i++)
            Mote(at + Main.rand.NextVector2Circular(6, 6), Main.rand.NextVector2Circular(speed, speed), Main.rand.NextFloat(.66f, 1.2f));
    }
    public static void Charge(Vector2 muzzle, float progress)
    {
        if (Main.dedServ || progress < .07f) return;
        Lighting.AddLight(muzzle, .85f * progress, .52f * progress, .11f);
        for (int i = 0; i < (progress > .66f ? 3 : 1); i++)
        {
            Vector2 offset = Main.rand.NextVector2Unit() * Main.rand.NextFloat(24f, 48f + 43f * progress);
            Mote(muzzle + offset, -offset.RotatedBy(.18f) * Main.rand.NextFloat(.09f, .15f), .55f + progress * .51f);
        }
    }
    public static void Streak(Vector2 start, Vector2 velocity)
    {
        for (int i = 0; i < 3; i++)
            Mote(start - velocity * (.22f * i), velocity * (1f - .08f * i), .75f + .16f * i);
    }
    public static void Halo(Vector2 at, float size, float opacity)
        => FX.Glow(at, 0f, size, size, new Color(253, 150, 25) * opacity);

    public static void Orb(Vector2 at, float size, float opacity)
    {
        float t = Main.GlobalTimeWrappedHourly;
        float tilt = -.31f + .12f * MathF.Sin(t * 4.6f);
        FX.Glow(at, tilt, size * 1.5f, size * .58f, new Color(255, 160, 23) * (.72f * opacity));
        FX.Glow(at, tilt, size * 1.78f, size * .065f, new Color(255, 205, 72) * opacity);
        FX.Disk(at, size, tilt, (int)(Main.GameUpdateCount % 32000), opacity, true);
        for (int i = 0; i < 4; i++)
        {
            Vector2 orbit = (t * 5f + i * MathHelper.PiOver2).ToRotationVector2();
            Vector2 p = at + (orbit * new Vector2(.37f, .106f) * size).RotatedBy(tilt);
            if (Math.Abs(orbit.X) < .40f) continue;
            FX.Glow(p, tilt, size * .27f, size * .05f, new Color(255, 226, 137) * opacity);
            FX.Glow(p, tilt + MathHelper.PiOver2, size * .12f, size * .022f, Color.White * opacity);
        }
    }
}
