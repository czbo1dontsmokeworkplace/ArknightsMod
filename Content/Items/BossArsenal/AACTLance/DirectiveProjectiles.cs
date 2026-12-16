using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.AACTLance;

public sealed class ExtractionBlade : ModProjectile
{
    internal const int LockTicks = 8, Lifetime = 68;
    private const int ReturnAccelerationTicks = 11, ReturnChaseGraceTicks = 12;
    private const float ReturnMaxSpeed = 43f;
    private Vector2 previousCenter;
    private bool launched;
    private bool Outbound => Projectile.ai[1] == 1f;
    private int flightLifetime = Lifetime;
    private HashSet<int> wormHits;
    private int Age => flightLifetime - Projectile.timeLeft;
    public override string Texture => DirectiveVisuals.SpriteRoot + "ExtractionDirective";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 9;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 24;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.timeLeft = Lifetime;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead) { Projectile.Kill(); return; }
        if (Outbound)
        {
            previousCenter = Projectile.Center;
            launched = true;
            Projectile.rotation = Projectile.velocity.ToRotation();
            return;
        }
        Vector2 back = owner.MountedCenter - Projectile.Center;
        if (Age < LockTicks)
        {
            int index = (int)Projectile.ai[0] - 1;
            if (Main.npc.IndexInRange(index) && DirectiveRules.Hostile(Main.npc[index]))
                Projectile.Center = Main.npc[index].Center;
            Projectile.rotation = back.ToRotation();
            return;
        }

        // Always aims at the moving player's actual location, not the cast origin.
        back = owner.MountedCenter - Projectile.Center;
        // Even a point-blank lock needs one damage update before being caught.
        if (launched && back.LengthSquared() <= 17f * 17f)
        {
            Projectile.Kill();
            return;
        }
        if (!launched)
        {
            // Wide/zoomed-out viewports can lock farther away than the default lifetime can travel.
            int requiredLifetime = LockTicks + ReturnAccelerationTicks
                + (int)Math.Ceiling(back.Length() / ReturnMaxSpeed) + ReturnChaseGraceTicks;
            int extraTicks = Math.Max(0, requiredLifetime - flightLifetime);
            flightLifetime += extraTicks;
            Projectile.timeLeft += extraTicks;
            launched = true;
        }
        previousCenter = Projectile.Center;
        Projectile.velocity = ReturnStep(back, Age);
        Projectile.rotation = Projectile.velocity.ToRotation();
    }
    internal static Vector2 ReturnStep(Vector2 back, int age)
    {
        float speed = MathHelper.Lerp(20f, ReturnMaxSpeed,
            MathHelper.SmoothStep(0, 1, (age - LockTicks) / (float)ReturnAccelerationTicks));
        return back.SafeNormalize(Vector2.Zero) * Math.Min(back.Length(), speed);
    }
    public override bool? CanDamage() => launched ? null : false;
    public override bool? CanHitNPC(NPC target) => DirectiveRules.Hostile(target)
        && wormHits?.Contains(target.realLife >= 0 ? target.realLife : target.whoAmI) != true ? null : false;

    public override bool? Colliding(Rectangle hitbox, Rectangle targetHitbox)
    {
        if (hitbox.Intersects(targetHitbox)) return true;
        float hitPoint = 0;
        Vector2 current = Projectile.Center;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), previousCenter,
            current, 22f, ref hitPoint);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (!Outbound && Age < LockTicks) DirectiveVisuals.Lock(Projectile.Center, Age / (float)LockTicks, false);
        else DirectiveVisuals.Flight(Projectile, .65f, false);
        return false;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        // NPC slots already get permanent local immunity. Also share it across worm segments.
        RecordEnemy(target);
        if (!Main.dedServ) DirectiveVisuals.Sparks(target.Center, Projectile.velocity, 9);
    }
    internal void RecordEnemy(NPC target) =>
        (wormHits ??= new HashSet<int>()).Add(target.realLife >= 0 ? target.realLife : target.whoAmI);
}

public sealed class DirectiveChargeLance : ModProjectile
{
    internal const int Lifetime = 48;
    private int directHit;
    private int Age => Lifetime - Projectile.timeLeft;
    public override string Texture => DirectiveVisuals.SpriteRoot + "ExtractionDirective";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 11;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 22;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.timeLeft = Lifetime;
        Projectile.ignoreWater = Projectile.tileCollide = true;
        Projectile.penetrate = 1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.netImportant = true;
    }
    public override bool? CanHitNPC(NPC target) => DirectiveRules.Hostile(target) ? null : false;
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) =>
        directHit = (target.realLife >= 0 ? target.realLife : target.whoAmI) + 1;

    public override void AI()
    {
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (!Main.dedServ)
        {
            Lighting.AddLight(Projectile.Center, .44f, .07f, .10f);
            if (Age % 3 == 0)
                DirectiveVisuals.Sparks(Projectile.Center, -Projectile.velocity, 2);
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        DirectiveVisuals.Flight(Projectile, .87f, true);
        DirectiveVisuals.Lock(Projectile.Center, Age / (float)Lifetime, true);
        return false;
    }
    public override void OnKill(int timeLeft)
    {
        // Tile collision, expiry and NPC contact converge here, with a sole producer in MP.
        if (Projectile.owner != Main.myPlayer) return;
        int i = Projectile.NewProjectile(Projectile.GetSource_Death(), Projectile.Center, Vector2.Zero,
            ModContent.ProjectileType<DirectiveCollapse>(), Projectile.damage, Projectile.knockBack, Projectile.owner, directHit);
        if (Main.projectile.IndexInRange(i))
        {
            Main.projectile[i].ArmorPenetration = Projectile.ArmorPenetration;
            Main.projectile[i].CritChance = Projectile.CritChance;
        }
    }
}

public sealed class DirectiveCollapse : ModProjectile
{
    internal const int Lifetime = 43, DamageTicks = 12;
    internal const float Radius = 132f;
    private HashSet<int> wormHits;
    private int Age => Lifetime - Projectile.timeLeft;
    public override string Texture => "ArknightsMod/Assets/null";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = (int)Radius * 2;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.timeLeft = Lifetime;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.netImportant = true;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Age <= DamageTicks ? null : false;
    public override bool? CanHitNPC(NPC target) => DirectiveRules.Hostile(target)
        && (target.realLife >= 0 ? target.realLife : target.whoAmI) + 1 != (int)Projectile.ai[0]
        && wormHits?.Contains(target.realLife >= 0 ? target.realLife : target.whoAmI) != true ? null : false;
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) =>
        (wormHits ??= new HashSet<int>()).Add(target.realLife >= 0 ? target.realLife : target.whoAmI);
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float range = FrontAt(Age);
        return DirectiveRules.DistanceToBoxSq(Projectile.Center, targetHitbox) <= range * range;
    }
    internal static float FrontAt(int ticks) => MathHelper.SmoothStep(30f, Radius, ticks / (float)DamageTicks);

    public override void AI()
    {
        if (Main.dedServ) return;
        if (Age == 0)
        {
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = .74f, Pitch = -.20f }, Projectile.Center);
            SoundEngine.PlaySound(SoundID.Item92 with { Volume = .63f, Pitch = -.36f }, Projectile.Center);
            DirectiveVisuals.Sparks(Projectile.Center, Vector2.Zero, 46);
        }
        float fade = 1f - Age / (float)Lifetime;
        Lighting.AddLight(Projectile.Center, new Vector3(.74f, .06f, .11f) * (fade * fade));
    }
    public override bool PreDraw(ref Color lightColor)
    {
        DirectiveVisuals.Collapse(Projectile.Center, Age, Projectile.identity);
        return false;
    }
}

internal static class DirectiveVisuals
{
    internal const string SpriteRoot = "ArknightsMod/Content/Items/BossArsenal/AACTLance/";
    private const string AACTRoot = "ArknightsMod/Content/NPCs/Enemy/RoaringFlare/ImperialArtilleyCoreTargeteer/";
    private static readonly Color Red = new(255, 88, 106), Hot = new(255, 160, 143), Cold = new(77, 223, 253);
    private static Texture2D Native(string art) => ModContent.Request<Texture2D>(AACTRoot + art, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
    private static Texture2D Blade(string suffix = "") => ModContent.Request<Texture2D>(SpriteRoot + "ExtractionDirective" + suffix,
        ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;

    private static void Stamp(Texture2D art, Vector2 at, Color color, float scale, float rotation = 0,
        Rectangle? frame = null)
    {
        Rectangle area = frame ?? art.Bounds;
        Main.EntitySpriteDraw(art, at - Main.screenPosition, frame, color, rotation, area.Size() * .5f,
            scale, SpriteEffects.None, 0f);
    }
    private static Color Glow(Color tint, float multiplier) => (tint with { A = 0 }) * Math.Max(0f, multiplier);

    internal static void Flight(Projectile p, float scale, bool charge)
    {
        Texture2D lance = Blade();
        Texture2D core = Blade("Glow");
        float rotation = p.rotation + MathHelper.PiOver4;
        for (int i = p.oldPos.Length - 1; i >= 1; i--)
        {
            if (p.oldPos[i] == Vector2.Zero) continue;
            float t = 1 - i / (float)p.oldPos.Length;
            Stamp(charge ? lance : core, p.oldPos[i] + p.Size * .5f, Glow(charge ? Red : Cold, t * t * .43f),
                scale * (.61f + .39f * t), p.oldRot[i] + MathHelper.PiOver4);
        }
        Stamp(lance, p.Center, Color.White, scale, rotation);
        Stamp(core, p.Center, Glow(charge ? Hot : Cold, .95f), scale, rotation);
    }

    internal static void Lock(Vector2 at, float completion, bool ahead)
    {
        float amount = .42f + .58f * completion;
        float frame = ahead ? .24f + .15f * completion : .29f + .22f * completion;
        Stamp(Native("HitboxRedFrame"), at, Glow(Red, .55f * amount), frame);
        TileFrame(ahead ? "CollapsedExplodeAim" : "CollapsedHitboxblueCore", at,
            ahead ? Hot : Cold, ahead ? .46f : .71f, completion, .78f);
    }

    // Pure sampler used by collision visual QA and the offline texture composite.
    internal static Vector4 Phase(int age)
    {
        float flash = MathHelper.Clamp(1f - age / 9f, 0f, 1f);
        float residual = MathHelper.Clamp((age - 8) / 8f, 0f, 1f) * MathHelper.Clamp((43f - age) / 24f, 0f, 1f);
        float decay = MathHelper.Clamp(1f - age / 43f, 0f, 1f);
        return new Vector4(flash, residual, decay, DirectiveCollapse.FrontAt(age));
    }
    internal static void Collapse(Vector2 at, int age, int seed)
    {
        Vector4 phase = Phase(age);
        float flash = phase.X, residual = phase.Y, fade = phase.Z, front = phase.W;
        float spin = seed * .643f + age * .033f;
        // AACT native scan plate, dotted field and two atlas cores form distinct phases.
        Stamp(Native("AACTshadering"), at, Color.White * (.64f * residual), .33f);
        Stamp(Native("AACTshadespin"), at, Color.White * (.70f * residual), .34f, spin);
        Stamp(Native("AARD"), at, Glow(Red, (.20f + flash * .37f) * fade), front / 305f, spin * .14f);
        Stamp(Native("ExplodeRingBig"), at, Glow(Red, fade * .90f), 2f * front / 460f);
        Stamp(Native("ExplodeRingSmall"), at, Glow(Hot, flash * .79f), 2f * front / 320f);
        if (flash > 0)
            Stamp(Native("ExplodeAimPro"), at, Glow(Hot, .95f * flash), 1.1f + .4f * flash, MathHelper.PiOver4);
        if (residual > 0)
        {
            TileFrame("CollapsedHitboxblueCore", at, Cold, .55f, (age - 8) / 35f, residual);
            TileFrame("CollapsedFrame", at, Red, .52f, (age - 8) / 35f, residual);
        }
    }
    private static void TileFrame(string name, Vector2 center, Color tint, float scale, float progress, float strength)
    {
        Texture2D atlas = Native(name);
        int height = name == "CollapsedFrame" ? 64 : 110;
        int count = atlas.Height / height;
        int i = Math.Clamp((int)(progress * count), 0, count - 1);
        Stamp(atlas, center, Glow(tint, strength), scale, 0f, new Rectangle(0, i * height, atlas.Width, height));
    }
    internal static void Sparks(Vector2 center, Vector2 direction, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 drift = direction.LengthSquared() < .1f ? Main.rand.NextVector2Unit()
                : direction.SafeNormalize(Vector2.UnitX).RotatedByRandom(1.15f);
            float speed = count > 20 ? Main.rand.NextFloat(4f, 14f) : Main.rand.NextFloat(1f, 5f);
            int type = i % 7 == 0 ? DustID.Firework_Blue : i % 3 == 0 ? DustID.Smoke : DustID.Firework_Red;
            Color tint = i % 7 == 0 ? Cold : i % 3 == 0 ? new Color(42, 32, 40) : Hot;
            Dust dust = Dust.NewDustPerfect(center + Main.rand.NextVector2Circular(7, 7), type, drift * speed,
                i % 3 == 0 ? 100 : 0, tint, Main.rand.NextFloat(.72f, 1.26f));
            dust.noGravity = i % 3 != 0;
        }
    }
}
