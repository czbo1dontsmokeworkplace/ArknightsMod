using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Astrology;

internal enum StarEffect : byte
{
    Crosscut, Wave, Reprisal, Satellite, Lance, Ricochet, FlareMine,
    GravityWell, Prism, ManaDrop, Chorus, Medic, WhipSeal, Return, Ambush, Thread, Afterimage
}

// One bounded owner-spawned effect type. No copying the original projectile AI, drops,
// summon/minion slots or hit callbacks. The skill code explicitly excludes this type.
public sealed class AstesiaEcho : ModProjectile
{
    public override string Texture => "ArknightsMod/Content/Astrology/Art/Sparkle";
    private StarEffect Mode => (StarEffect)(int)Projectile.ai[0];
    private int Age => (int)Projectile.ai[2];
    private Player Owner => Main.player[Projectile.owner];
    private StarPath Path => Mode switch
    {
        StarEffect.Crosscut or StarEffect.Wave or StarEffect.Reprisal => StarPath.Melee,
        StarEffect.Satellite or StarEffect.Lance or StarEffect.Ricochet or StarEffect.FlareMine => StarPath.Ranged,
        StarEffect.GravityWell or StarEffect.Prism or StarEffect.ManaDrop => StarPath.Magic,
        StarEffect.Chorus or StarEffect.Medic or StarEffect.WhipSeal => StarPath.Summon,
        _ => StarPath.Rogue
    };
    private int Life => Mode switch
    {
        StarEffect.Crosscut => 31, StarEffect.Wave => 29, StarEffect.Reprisal => 24,
        StarEffect.Thread => 16, StarEffect.Ambush => 22, StarEffect.Return => 78,
        StarEffect.GravityWell => 120, StarEffect.FlareMine => 58, StarEffect.WhipSeal => 72,
        StarEffect.ManaDrop or StarEffect.Medic => 180, _ => 78
    };
    private int Windup => Mode switch
    {
        StarEffect.FlareMine => 48, StarEffect.Crosscut => 14, StarEffect.Prism => 11,
        StarEffect.Afterimage => 8, _ => 0
    };
    private float Radius => Mode switch
    {
        StarEffect.GravityWell => 104, StarEffect.FlareMine => 76, StarEffect.WhipSeal => 61, _ => 0
    };
    private static Texture2D Art(string key) =>
        ModContent.Request<Texture2D>("ArknightsMod/Content/Astrology/Art/" + key).Value;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 770;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.timeLeft = 195;
        Projectile.friendly = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override bool ShouldUpdatePosition() => Mode != StarEffect.Thread && (Mode == StarEffect.Prism || Age > Windup);
    public override bool CanHitPvp(Player target) => false;
    public override bool? CanDamage() => Mode is StarEffect.ManaDrop or StarEffect.Medic || Age <= Windup ? false : null;

    public override bool? CanHitNPC(NPC target)
    {
        if (Mode is StarEffect.Ricochet or StarEffect.Prism or StarEffect.Chorus or StarEffect.Satellite or StarEffect.Afterimage)
            if (target.whoAmI != (int)Projectile.ai[1]) return false;
        return null;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Mode is StarEffect.Ricochet or StarEffect.Prism or StarEffect.Chorus or StarEffect.Satellite or StarEffect.Afterimage)
            Projectile.Kill();
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (CanDamage() == false) return false;
        if (Radius > 0)
        {
            Vector2 nearest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
            return Projectile.DistanceSQ(nearest) <= Radius * Radius;
        }
        if (Mode == StarEffect.Thread)
        {
            float d = 0;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                Projectile.Center, Projectile.Center + Projectile.velocity, 10, ref d);
        }
        return null;
    }

    public override void AI()
    {
        if ((uint)Projectile.owner >= Main.maxPlayers || !Owner.active || Owner.dead || Owner.ghost ||
            !Main.hardMode || ++Projectile.ai[2] > Life)
        {
            Projectile.Kill();
            return;
        }
        if (Mode is StarEffect.ManaDrop or StarEffect.Medic)
        {
            Pickup();
            return;
        }
        if (Mode is StarEffect.GravityWell or StarEffect.WhipSeal)
        {
            Projectile.localNPCHitCooldown = Mode == StarEffect.GravityWell ? 30 : 24;
            if (Mode == StarEffect.GravityWell && Main.netMode != NetmodeID.MultiplayerClient && Age % 4 == 0)
            {
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (n.boss || n.realLife >= 0 || n.knockBackResist <= 0 || !n.CanBeChasedBy() ||
                        n.DistanceSQ(Projectile.Center) > 144f * 144f) continue;
                    Vector2 pull = Projectile.Center - n.Center;
                    if (pull.LengthSquared() > 20 * 20)
                        n.velocity += pull.SafeNormalize(Vector2.Zero) * Math.Min(1.3f, n.knockBackResist * 2.2f);
                }
            }
        }
        if (Mode is StarEffect.Ricochet or StarEffect.Prism or StarEffect.Chorus or StarEffect.Satellite or StarEffect.Afterimage)
        {
            int index = (int)Projectile.ai[1];
            if ((uint)index >= Main.maxNPCs || !Main.npc[index].CanBeChasedBy())
            {
                if (Projectile.owner != Main.myPlayer) return;
                NPC next = AstesiaObserver.Closest(Projectile.Center, 480);
                if (next == null) { Projectile.Kill(); return; }
                index = next.whoAmI;
                Projectile.ai[1] = index;
                Projectile.netUpdate = true;
            }
            if (Age > Windup)
            {
                Vector2 to = Main.npc[index].Center - Projectile.Center;
                Vector2 desired = to.SafeNormalize(Vector2.UnitY) * 14f;
                Projectile.velocity = to.LengthSquared() < 72 * 72 ? desired : Vector2.Lerp(Projectile.velocity, desired, .32f);
            }
        }
        if (Mode == StarEffect.Return)
        {
            Vector2 to = Owner.Center - Projectile.Center;
            if (to.LengthSquared() < 18 * 18) { Projectile.Kill(); return; }
            Projectile.velocity = to.SafeNormalize(Vector2.UnitY) * 16;
        }
        if (!Main.dedServ && Age <= Windup + 6)
            Lighting.AddLight(Projectile.Center, AstesiaChart.Hue(Path).ToVector3() * .35f);
    }

    private void Pickup()
    {
        bool healing = Mode == StarEffect.Medic;
        Vector2 delta = Owner.Center - Projectile.Center;
        if (Age < 13) Projectile.velocity *= .91f;
        else if (healing || delta.LengthSquared() < 90 * 90)
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, delta.SafeNormalize(Vector2.Zero) * Math.Min(14f, delta.Length()), .42f);
        else Projectile.velocity = Vector2.UnitY * MathF.Sin(Age * .09f) * .35f;
        if (Projectile.owner != Main.myPlayer || delta.LengthSquared() >= 22 * 22) return;
        if (healing)
        {
            if (!Owner.moonLeech && Owner.statLife < Owner.statLifeMax2)
                Owner.Heal(Math.Min(8, Owner.statLifeMax2 - Owner.statLife));
        }
        else Owner.GetModPlayer<AstesiaObserver>().RestoreMana(10);
        Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 p = Projectile.Center - Main.screenPosition;
        Color ink = AstesiaChart.Hue(Path);
        ink.A = 0;
        float fade = MathHelper.Clamp((Life - Age + 1) / 8f, 0, 1);
        float strength = Age <= Windup ? .35f + .42f * Age / Math.Max(1, Windup) : 1f;
        float rotation = Age * .085f;
        Texture2D star = Art("Sparkle");
        Texture2D glow = Art("BloomCircle");
        if (Radius > 0)
        {
            Texture2D ring = Art("BloomRing");
            float k = Windup > 0 && Age <= Windup ? .44f + .56f * Age / Windup : 1f;
            float radius = Radius * k;
            Main.EntitySpriteDraw(ring, p, null, ink * (strength * .72f * fade), rotation,
                ring.Size() * .5f, radius * 2 / ring.Width, SpriteEffects.None);
            for (int i = 0; i < 6; i++)
            {
                float a = rotation + i * MathHelper.TwoPi / 6;
                float spiral = Mode == StarEffect.GravityWell ? .2f + .8f * ((Age + i * 6) % 36) / 36f : 1f;
                Vector2 at = p + a.ToRotationVector2() * radius * spiral;
                Main.EntitySpriteDraw(star, at, null, ink * (.64f * fade), -a, star.Size() * .5f, .14f, SpriteEffects.None);
            }
            Main.EntitySpriteDraw(glow, p, null, ink * (.29f * fade * strength), 0, glow.Size() * .5f, radius * 2 / glow.Width, SpriteEffects.None);
        }
        else if (Mode is not (StarEffect.ManaDrop or StarEffect.Medic))
        {
            Vector2 length = Mode == StarEffect.Thread ? -Projectile.velocity : Projectile.velocity * (Age <= Windup ? .62f : 2.4f);
            Main.EntitySpriteDraw(glow, p - length * .5f, null, ink * (.76f * fade * strength), length.ToRotation(),
                glow.Size() * .5f, new Vector2(length.Length() * 2, 12) / glow.Size(), SpriteEffects.None);
        }
        Main.EntitySpriteDraw(glow, p, null, ink * (.69f * fade * strength), 0, glow.Size() * .5f, 37f / glow.Width, SpriteEffects.None);
        Main.EntitySpriteDraw(star, p, null, Color.Lerp(ink, Color.White, .68f) * (fade * strength), rotation,
            star.Size() * .5f, Mode is StarEffect.Medic or StarEffect.ManaDrop ? .31f : .22f, SpriteEffects.None);
        return false;
    }
}
