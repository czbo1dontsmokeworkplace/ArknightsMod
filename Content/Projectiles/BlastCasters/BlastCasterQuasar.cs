using System;
using ArknightsMod.Common.VisualEffects.HelldiverExplosions;
using ArknightsMod.Content.Items.Weapons.BlastCasters;
using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Players;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Art = ArknightsMod.Common.VisualEffects.HelldiverExplosions.HelldiverExplosionArt;

namespace ArknightsMod.Content.Projectiles.BlastCasters;

internal static class QuasarRules
{
    internal const int Full = 126, Recovery = 90, Radius = 120;
    internal static int Advance(int ticks, bool held) =>
        held ? Math.Min(Full, ticks + 1) : ticks >= Full ? -Recovery : 0;
    // Two charge windows of flame damage pay for charge + recovery, with a small burst bonus.
    internal static double PerTick(int shotDamage, int interval, float attackSpeed, float rate) =>
        shotDamage * (double)attackSpeed * rate / Math.Max(1, interval);
    internal static int Direct(double total) =>
        (int)Math.Clamp(Math.Round(total * 2d, MidpointRounding.AwayFromZero), 1d, int.MaxValue);
}

public sealed partial class BlastCasterHoldout
{
    // ai[1] reserves a non-skill mode. ai[2] counts up while charging, then from -90 to zero.
    internal const int QuasarMode = -1;
    private bool Quasar => Projectile.ai[1] == QuasarMode;
    private int readyAge = -1;
    private double sustainedDamage;
    private Color Primary => BlastCasterRules.Tint(Kind);
    private Color Accent => BlastCasterRules.FluxAccent(Kind);

    private void UpdateQuasar(Player owner, BlastCasterWeapon weapon, Vector2 muzzle, Vector2 aim, bool local)
    {
        if (readyAge >= 0) readyAge++;
        ref float clock = ref Projectile.ai[2];
        if (clock < 0)
        {
            Projectile.Center -= aim * (12 * MathF.Exp(-(QuasarRules.Recovery + clock) * .1f));
            if (++clock >= 0) Projectile.Kill();
            return;
        }
        var state = owner.GetModPlayer<BlastCasterPlayer>();
        if (local && (weapon.EnergyCooldown > 0 || !owner.HasAmmo(weapon.Item)))
        { Projectile.Kill(); return; }
        // Remote clients only animate. The owner samples the real button even after channel ends.
        float before = clock;
        clock = QuasarRules.Advance((int)clock, !local || ChargedOperatorWeapon.SecondaryHeld(owner));
        if (clock == 0) { Projectile.Kill(); return; }
        if (local && clock > before)
        {
            // Sample the same gel, continuous skill and speed modifiers as primary fire.
            // No virtual shot consumes gel or one-use skill stock.
            if (!weapon.PickGel(owner, false, out int baseDamage, out _, out _))
            { Projectile.Kill(); return; }
            int mode = state.Mode(weapon), rank = state.Rank;
            int shot = Math.Max(1, (int)(baseDamage * BlastCasterRules.DamageMultiplier(Kind, mode, rank)));
            sustainedDamage += QuasarRules.PerTick(shot, weapon.Item.useTime,
                owner.GetWeaponAttackSpeed(weapon.Item), BlastCasterRules.RateMultiplier(Kind, mode, rank));
        }
        if (clock < 0)
        {
            if (!weapon.PickGel(owner, true, out _, out float kb, out int ammo))
            { Projectile.Kill(); return; }
            Vector2 offset = muzzle - owner.MountedCenter;
            muzzle = owner.MountedCenter + Collision.TileCollision(owner.MountedCenter - new Vector2(11),
                offset, 22, 22, true, true);
            int id = Projectile.NewProjectile(owner.GetSource_ItemUse_WithPotentialAmmo(weapon.Item, ammo),
                muzzle, aim * 54, ModContent.ProjectileType<BlastCasterQuasar>(), QuasarRules.Direct(sustainedDamage), kb, owner.whoAmI, (int)Kind);
            if (id >= Main.maxProjectiles) { Projectile.Kill(); return; }
            Main.projectile[id].CritChance = owner.GetWeaponCrit(weapon.Item);
            weapon.StartEnergyCooldown();
            Projectile.netUpdate = true;
            return;
        }
        if (Main.dedServ) return;
        float power = clock / QuasarRules.Full;
        if (ticks == 1 || (clock < QuasarRules.Full && ticks % 36 == 0))
            SoundEngine.PlaySound(SoundID.Item15 with { Pitch = power - .6f, Volume = .36f }, muzzle);
        if (clock == QuasarRules.Full && readyAge < 0)
        {
            readyAge = 0;
            SoundEngine.PlaySound(SoundID.Item4 with { Volume = .6f }, muzzle);
            BlastCasterVisuals.Muzzle(muzzle, aim, Kind, ticks);
        }
        Lighting.AddLight(muzzle, Primary.ToVector3() * power);
        if (!BlastCasterVisuals.Visible(muzzle)) return;
        Projectile.Center += aim * (MathF.Sin(ticks * 2.3f) * 2 * power * (1 - power));
        Vector2 radial = (ticks * 2.4f).ToRotationVector2();
        float distance = 64 - 38 * power;
        Dust.NewDustPerfect(muzzle + radial * distance, DustID.TintableDustLighted,
            -radial * (distance / 12), 0, ticks % 3 == 0 ? Accent : Primary,
            .8f + power).noGravity = true;
    }

    // Continues into recoil when the button is released on the first full tick.
    private void DrawReadyRing(Vector2 at)
    {
        float t = readyAge / 18f;
        float radius = 21 + 28 * (1 - (1 - t) * (1 - t));
        float fade = 1 - t;
        var ring = ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/ShpcEnergy/BloomRing",
            AssetRequestMode.ImmediateLoad).Value;
        Main.spriteBatch.Draw(ring, at, null, Art.Add(Color.Lerp(Color.White, Accent, t), fade),
            0, ring.Size() * .5f, 2 * radius / ring.Width, SpriteEffects.None, 0);
        BlastCasterQuasar.LoadArt();
        for (int i = 0; i < 6; i++)
            Art.Glow(Main.spriteBatch, at + (i * MathHelper.Pi / 3 + t * .3f).ToRotationVector2() * radius,
                13 * fade, Primary, fade);
    }

    private void DrawQuasar(Vector2 at)
    {
        BlastCasterQuasar.LoadArt();
        float power = Projectile.ai[2] / QuasarRules.Full;
        float size = 12 + 35 * power + 2 * MathF.Sin(ticks * .3f);
        Art.Glow(Main.spriteBatch, at, size * 2, Primary, .65f);
        Art.Glow(Main.spriteBatch, at, size, Accent, .85f);
        Art.Glow(Main.spriteBatch, at, size * .48f, Color.White, .95f);
        Texture2D ring = ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/ShpcEnergy/BloomRing", AssetRequestMode.ImmediateLoad).Value;
        Main.spriteBatch.Draw(ring, at, null, Art.Add(power >= 1 ? Accent : Primary),
            0, ring.Size() / 2, (92 - power * 48) / ring.Width, SpriteEffects.None, 0);
    }
}

public sealed class BlastCasterQuasar : ModProjectile
{
    private Vector2 previous;
    private BlastCasterKind Kind => (BlastCasterKind)(int)Projectile.ai[0];
    private Color Primary => BlastCasterRules.Tint(Kind);
    private Color Accent => BlastCasterRules.FluxAccent(Kind);
    private int directTarget = -1;
    public override void OnSpawn(Terraria.DataStructures.IEntitySource source) =>
        Projectile.GetGlobalProjectile<ArtsProjectileMarker>().IsArtsDamage = true;
    internal static void LoadArt()
    {
        if (Art.Bloom == null || Art.Bloom.IsDisposed)
            Art.Assign(n => ModContent.Request<Texture2D>(Art.Assets + n, AssetRequestMode.ImmediateLoad).Value);
    }
    public override string Texture => "Terraria/Images/Projectile_0";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 22;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.extraUpdates = 2;
        Projectile.timeLeft = 180;
        Projectile.penetrate = 1;
    }
    public override void AI()
    {
        previous = Projectile.Center;
        if (Main.dedServ) return;
        if (Projectile.timeLeft == 180)
        {
            SoundEngine.PlaySound(SoundID.Item92 with { Pitch = -.35f }, Projectile.Center);
            BlastCasterVisuals.Muzzle(Projectile.Center, Projectile.velocity.SafeNormalize(Vector2.UnitX), Kind, 0);
        }
        if (!BlastCasterVisuals.Visible(Projectile.Center)) return;
        Lighting.AddLight(Projectile.Center, Primary.ToVector3());
        Vector2 side = Projectile.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
        for (int i = 0; i < 3; i++)
        {
            float t = i / 3f;
            Vector2 at = Projectile.Center + Projectile.velocity * t;
            BlastCasterVisuals.FluxWake(at, Projectile.velocity, Kind);
            Vector2 wave = side * (18 * MathF.Sin((180 - Projectile.timeLeft + t) * .52f));
            Dust.NewDustPerfect(at + wave, DustID.TintableDustLighted, -Projectile.velocity * .025f,
                0, i == 0 ? Accent : Primary, 1.35f).noGravity = true;
        }
    }
    public override bool? Colliding(Rectangle box, Rectangle target)
    {
        float distance = 0;
        return box.Intersects(target) || Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(),
            previous, Projectile.Center, 20, ref distance);
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) =>
        directTarget = target.realLife >= 0 ? target.realLife : target.whoAmI;
    public override void OnKill(int timeLeft)
    {
        if (Projectile.owner == Main.myPlayer)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
                ModContent.ProjectileType<BlastCasterBurst>(), Projectile.damage / 2, 0, Projectile.owner, (int)Kind, directTarget);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        LoadArt();
        Art.Plasma(Main.spriteBatch, Projectile.Center - Main.screenPosition, Projectile.velocity,
            180 - Projectile.timeLeft, Primary, 74, Projectile.identity);
        return false;
    }
}

public sealed class BlastCasterBurst : ModProjectile
{
    private HelldiverExplosionEmitter emitter;
    private BlastCasterKind Kind => (BlastCasterKind)(int)Projectile.ai[0];
    private Color Primary => BlastCasterRules.Tint(Kind);
    public override void OnSpawn(Terraria.DataStructures.IEntitySource source) =>
        Projectile.GetGlobalProjectile<ArtsProjectileMarker>().IsArtsDamage = true;
    // The direct target (including all segments) has already received the entire charged hit.
    public override bool? CanHitNPC(NPC target) =>
        (target.realLife >= 0 ? target.realLife : target.whoAmI) == (int)Projectile.ai[1] ? false : null;
    public override string Texture => "Terraria/Images/Projectile_0";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = QuasarRules.Radius * 2;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = 90;
    }
    public override bool? CanDamage() => Projectile.timeLeft >= 89 ? null : false;
    public override bool? Colliding(Rectangle box, Rectangle target) =>
        Vector2.DistanceSquared(Projectile.Center, Vector2.Clamp(Projectile.Center, target.TopLeft(), target.BottomRight()))
        <= QuasarRules.Radius * QuasarRules.Radius;
    public override void AI()
    {
        if (Main.dedServ) return;
        if (emitter == null)
        {
            SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -.3f }, Projectile.Center);
            emitter = new(QuasarRules.Radius, ExplosionStyle.Plasma, Primary, Projectile.identity);
            BlastCasterVisuals.ImpactParticles(Projectile.Center, -Vector2.UnitY, Kind);
        }
        else emitter.Update();
    }
    public override bool PreDraw(ref Color lightColor)
    {
        BlastCasterQuasar.LoadArt();
        Vector2 at = Projectile.Center - Main.screenPosition;
        var batch = Main.spriteBatch;
        int age = 90 - Projectile.timeLeft;
        Color accent = BlastCasterRules.FluxAccent(Kind);
        emitter?.Draw(batch, at);
        if (age >= 44) return false;

        // Two pressure fronts and a short flash. The outer ring marks the real splash radius.
        var ring = ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/ShpcEnergy/BloomRing",
            AssetRequestMode.ImmediateLoad).Value;
        for (int i = 0; i < 2; i++)
        {
            float t = (age - i * 5) / 23f;
            if (t is < 0 or > 1) continue;
            float radius = QuasarRules.Radius * (1 - MathF.Pow(1 - t, 3)) * (1 - i * .24f);
            batch.Draw(ring, at, null, Art.Add(i == 0 ? Primary : accent, .9f * (1 - t)), 0,
                ring.Size() * .5f, radius * 2 / ring.Width, SpriteEffects.None, 0);
        }
        if (age < 9)
        {
            float flash = 1 - age / 9f;
            Art.Glow(batch, at, 135 * flash, Color.White, flash);
            batch.Draw(Art.Bloom, at, null, Art.Add(accent, flash), -.08f, Art.Bloom.Size() * .5f,
                new Vector2(360, 17) * flash / Art.Bloom.Width, SpriteEffects.None, 0);
        }
        // Seeded arcs of incandescent fragments slow down, fall, and fade out separately.
        for (int i = 0; i < 22; i++)
        {
            float t = (age - i % 4) / (float)(26 + i % 6 * 3);
            if (t is < 0 or >= 1) continue;
            Vector2 direction = (i * 2.4f + Projectile.identity * .57f).ToRotationVector2();
            float reach = 74 + i * 37 % 101;
            Vector2 pos = at + direction * (reach * (2 - t) * t) + new Vector2(0, 64 * t * t - 26 * t);
            Vector2 tangent = direction * (2 * reach * (1 - t)) + new Vector2(0, 128 * t - 26);
            float fade = 1 - t;
            Color color = Color.Lerp(i % 3 == 0 ? Color.White : accent, Primary, t);
            batch.Draw(Art.Bloom, pos, null, Art.Add(color, .95f * fade), tangent.ToRotation(),
                Art.Bloom.Size() * .5f, new Vector2(36 * fade + 5, 5) / Art.Bloom.Width, SpriteEffects.None, 0);
            Art.Glow(batch, pos, 11 * fade, color, fade * .8f);
        }
        return false;
    }
}
