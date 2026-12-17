using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

internal static class TideArsenalTargets
{
    internal static NPC Nearest(Projectile projectile, Vector2 origin, float range, bool requireSight)
    {
        NPC selected = null;
        float best = range * range;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy(projectile))
                continue;

            float distance = Vector2.DistanceSquared(npc.Center, origin);
            if (distance >= best || (requireSight && !Collision.CanHitLine(origin, 1, 1, npc.Center, 1, 1)))
                continue;

            best = distance;
            selected = npc;
        }
        return selected;
    }
}

public sealed class TideSeekingMissile : ModProjectile
{
    public override string Texture => "ArknightsMod/Assets/null";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 12;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = 14; Projectile.height = 14;
        Projectile.friendly = true;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 100;
    }

    public override void AI()
    {
        ++Projectile.ai[0];
        float speed = Math.Min(28f, Projectile.velocity.Length() + .31f);
        if (Projectile.ai[0] >= 8 && TideArsenalTargets.Nearest(Projectile, Projectile.Center, 620f, true) is NPC target)
        {
            float current = Projectile.velocity.ToRotation();
            float desired = (target.Center - Projectile.Center).ToRotation();
            float angle = current + MathHelper.Clamp(MathHelper.WrapAngle(desired - current), -.18f, .18f);
            Projectile.velocity = angle.ToRotationVector2() * speed;
        }
        else
            Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * speed;

        Projectile.rotation = Projectile.velocity.ToRotation();
        if (!Main.dedServ) Lighting.AddLight(Projectile.Center, .12f, .31f, .46f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        TideSeaSearingArt.Torpedo(Projectile);
        return false;
    }

    public override void OnKill(int timeLeft)
    {
        if (!Main.dedServ) TideSeaSearingArt.Splash(Projectile.Center, Projectile.velocity, torpedo: true);
    }
}

public sealed class TideOrbitWyrm : ModProjectile
{
    private const int Lifetime = 132;
    private const int SegmentCount = 6;
    private const int TrailSamples = 14;
    public override string Texture => "ArknightsMod/Assets/null";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.NeedsUUID[Type] = true;
        ProjectileID.Sets.CultistIsResistantTo[Type] = true;
        ProjectileID.Sets.TrailingMode[Type] = 0;
        ProjectileID.Sets.TrailCacheLength[Type] = TrailSamples;
    }

    public override void SetDefaults()
    {
        Projectile.width = 18; Projectile.height = 18;
        Projectile.friendly = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = 2;
        Projectile.MaxUpdates = 2;
        Projectile.timeLeft = Lifetime;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    private int Age => Lifetime - Projectile.timeLeft;
    // Follow the traveled path at sprite-sized distances, not a fixed number of updates.
    // A faster cast no longer pulls the head, body and tail apart.
    private int SampleSpine(Span<Vector2> spine)
    {
        spine[0] = Projectile.Center;
        int segment = 1;
        float remaining = 10f;
        Vector2 cursor = spine[0];
        for (int i = 0; i < Math.Min(Age, TrailSamples) && segment <= SegmentCount; i++)
        {
            Vector2 next = Projectile.oldPos[i] + Projectile.Size * .5f;
            Vector2 delta = next - cursor;
            float length = delta.Length();
            if (length <= .001f)
                continue;

            Vector2 direction = delta / length;
            while (length >= remaining && segment <= SegmentCount)
            {
                cursor += direction * remaining;
                length -= remaining;
                spine[segment++] = cursor;
                remaining = MathHelper.Lerp(9f, 5f, (segment - 2f) / (SegmentCount - 1));
            }
            remaining -= length;
            cursor = next;
        }
        return segment - 1;
    }

    public override void AI()
    {
        Vector2 heading = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 steering = heading;
        int partnerSlot = Projectile.GetByUUID(Projectile.owner, (int)Projectile.ai[1] - 1);
        if (partnerSlot >= 0 && partnerSlot != Projectile.whoAmI)
        {
            Projectile partner = Main.projectile[partnerSlot];
            if (partner.type == Type && partner.owner == Projectile.owner && partner.projUUID + 1f == Projectile.ai[1] &&
                partner.ai[1] == Projectile.projUUID + 1f)
                steering = Vector2.Lerp(steering, (partner.Center - Projectile.Center).SafeNormalize(heading), .043f);
        }
        if (TideArsenalTargets.Nearest(Projectile, Projectile.Center, 205f, false) is NPC target)
            steering = Vector2.Lerp(steering, (target.Center - Projectile.Center).SafeNormalize(heading), .024f);

        Projectile.velocity = steering.SafeNormalize(heading) * Projectile.ai[0];
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (!Main.dedServ && (Age == 0 || (Age + Projectile.identity) % 14 == 0))
            TidalParticles.Emit(TideParticle.Prism, Projectile.Center, Vector2.Zero, new Vector2(3), IsharmlaVisuals.Cyan, 14);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (projHitbox.Intersects(targetHitbox))
            return true;

        Span<Vector2> spine = stackalloc Vector2[SegmentCount + 1];
        int count = SampleSpine(spine);
        for (int i = 1; i <= count; ++i)
        {
            float lineHit = 0f;
            if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), spine[i - 1], spine[i],
                MathHelper.Lerp(16f, 5f, i / (float)SegmentCount), ref lineHit))
                return true;
        }
        return false;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D head = IsharmlaVisuals.Art("Head"), body = IsharmlaVisuals.Art("Body");
        float alpha = MathHelper.Clamp(Projectile.timeLeft / 16f, 0.18f, 1f);
        Span<Vector2> spine = stackalloc Vector2[SegmentCount + 1];
        int segments = SampleSpine(spine);
        for (int i = segments; i > 0; --i)
        {
            Vector2 position = spine[i];
            Vector2 forward = (spine[i - 1] - position).SafeNormalize(Projectile.velocity);
            float size = MathHelper.Lerp(.050f, .024f, (i - 1f) / (SegmentCount - 1));
            Main.EntitySpriteDraw(body, position - Main.screenPosition, null,
                Color.Lerp(IsharmlaVisuals.Cyan, Color.White, .50f) * (alpha * (1f - i * .075f)),
                forward.ToRotation() - IsharmlaRules.BodyArtAngle, body.Size() * .5f, size, SpriteEffects.None);
        }
        Main.EntitySpriteDraw(head, Projectile.Center - Main.screenPosition, null, Color.White * alpha,
            Projectile.rotation - IsharmlaRules.HeadArtAngle, head.Size() * .5f, .039f, SpriteEffects.None);
        return false;
    }
}

public sealed class TidebornMinion : ModProjectile
{
    private enum NotePhase { Hover, Windup, Ram, Recover }
    private NotePhase Phase { get => (NotePhase)(int)Projectile.ai[0]; set => Projectile.ai[0] = (float)value; }
    private int PhaseTicks { get => (int)Projectile.ai[1]; set => Projectile.ai[1] = value; }

    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.QuarterNote;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
        ProjectileID.Sets.TrailingMode[Type] = 0;
        Main.projPet[Type] = true;
        ProjectileID.Sets.MinionTargettingFeature[Type] = true;
        ProjectileID.Sets.MinionSacrificable[Type] = true;
        ProjectileID.Sets.CultistIsResistantTo[Type] = true;
    }

    public override void SetDefaults()
    {
        Projectile.width = 23; Projectile.height = 30;
        Projectile.friendly = true;
        Projectile.minion = true;
        Projectile.minionSlots = 1;
        Projectile.DamageType = DamageClass.Summon;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 2;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 15;
    }

    public override bool? CanDamage() => Phase == NotePhase.Ram ? null : false;

    public override bool MinionContactDamage() => Phase == NotePhase.Ram;

    private void Start(NotePhase phase)
    {
        Phase = phase;
        PhaseTicks = 0;
        if (Main.myPlayer == Projectile.owner)
            Projectile.netUpdate = true;
    }

    private NPC Target(Player player)
    {
        if (player.HasMinionAttackTargetNPC)
        {
            NPC marked = Main.npc[player.MinionAttackTargetNPC];
            if (marked.CanBeChasedBy(Projectile) && Vector2.DistanceSquared(marked.Center, player.Center) < 1150f * 1150f)
                return marked;
        }
        NPC target = TideArsenalTargets.Nearest(Projectile, Projectile.Center, 650f, false);
        return target != null && Vector2.DistanceSquared(target.Center, player.Center) < 1000f * 1000f ? target : null;
    }

    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        int buff = ModContent.BuffType<TidebornBuff>();
        if (!owner.active || owner.dead)
        {
            owner.ClearBuff(buff);
            Projectile.Kill();
            return;
        }
        if (owner.HasBuff(buff))
            Projectile.timeLeft = 2;

        Vector2 orbit = owner.MountedCenter + new Vector2(-owner.direction * (52f + Projectile.minionPos % 4 * 26f),
            -42f - Projectile.minionPos / 4 * 17f + MathF.Sin((Main.GameUpdateCount + Projectile.identity * 11) * .066f) * 9f);
        if (Vector2.DistanceSquared(Projectile.Center, owner.Center) > 1700f * 1700f)
        {
            Projectile.Center = orbit;
            Projectile.velocity *= .10f;
            Start(NotePhase.Hover);
        }

        PhaseTicks++;
        switch (Phase)
        {
            case NotePhase.Hover:
                NPC target = Target(owner);
                Vector2 idlePoint = target == null ? orbit :
                    target.Center + new Vector2(Projectile.Center.X < target.Center.X ? -126f : 126f, -38f);
                Fly(idlePoint, target == null ? 14f : 18f, .16f);
                if (target != null && PhaseTicks >= 5 + Projectile.minionPos % 5 * 3 &&
                    Vector2.DistanceSquared(Projectile.Center, target.Center) < 270f * 270f)
                {
                    Projectile.ai[2] = target.whoAmI + 1;
                    Start(NotePhase.Windup);
                }
                break;
            case NotePhase.Windup:
                int index = (int)Projectile.ai[2] - 1;
                NPC marked = index >= 0 && index < Main.maxNPCs ? Main.npc[index] : null;
                if (marked == null || !marked.CanBeChasedBy(Projectile) ||
                    Vector2.DistanceSquared(marked.Center, owner.Center) > 1250f * 1250f)
                {
                    Start(NotePhase.Recover);
                    break;
                }
                Vector2 bearing = (marked.Center - Projectile.Center).SafeNormalize(Vector2.UnitX * owner.direction);
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, -bearing * 4.25f, .35f);
                if (PhaseTicks >= 9)
                {
                    Vector2 intercept = marked.Center + marked.velocity * 5f;
                    Projectile.velocity = (intercept - Projectile.Center).SafeNormalize(bearing) * 23f;
                    Start(NotePhase.Ram);
                }
                break;
            case NotePhase.Ram:
                if (!Main.dedServ && PhaseTicks % 3 == 0)
                    TidalParticles.Emit(TideParticle.Prism, Projectile.Center, -Projectile.velocity * .09f,
                        new Vector2(3), IsharmlaVisuals.Cyan, 15);
                if (PhaseTicks >= 16)
                    Start(NotePhase.Recover);
                break;
            default:
                Projectile.velocity *= .83f;
                if (PhaseTicks >= 11)
                    Start(NotePhase.Hover);
                break;
        }
        Projectile.rotation = MathHelper.Lerp(Projectile.rotation, MathHelper.Clamp(Projectile.velocity.X * .033f, -.64f, .64f), .23f);
    }

    private void Fly(Vector2 destination, float speedLimit, float response)
    {
        Vector2 desired = (destination - Projectile.Center) * .11f;
        if (desired.LengthSquared() > speedLimit * speedLimit)
            desired = desired.SafeNormalize(Vector2.Zero) * speedLimit;
        Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, response);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Phase != NotePhase.Ram)
            return false;
        float point = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            Projectile.Center - Projectile.velocity, Projectile.Center, Projectile.width, ref point);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!Main.dedServ)
            TidalParticles.Burst(Projectile.Center, 7);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D art = TextureAssets.Projectile[Type].Value;
        Vector2 mid = art.Size() * .5f;
        if (Phase == NotePhase.Ram)
        {
            for (int i = 7; i >= 1; --i)
            {
                Vector2 pos = Projectile.oldPos[i];
                if (pos != Vector2.Zero && Vector2.DistanceSquared(pos, Projectile.position) < 260f * 260f)
                    Main.EntitySpriteDraw(art, pos + Projectile.Size * .5f - Main.screenPosition, null,
                        IsharmlaVisuals.Cyan * ((8 - i) * .075f), Projectile.rotation, mid, .9f, SpriteEffects.None);
            }
        }
        Color tint = Phase == NotePhase.Windup ? Color.Lerp(IsharmlaVisuals.Cyan, Color.White, PhaseTicks / 9f) : IsharmlaVisuals.Cyan;
        Main.EntitySpriteDraw(art, Projectile.Center - Main.screenPosition, null, tint, Projectile.rotation, mid, 1.18f, SpriteEffects.None);
        return false;
    }
}
