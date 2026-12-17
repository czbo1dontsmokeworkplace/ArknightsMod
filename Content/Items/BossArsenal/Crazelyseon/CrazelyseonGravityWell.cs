using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Audio;
using FX = ArknightsMod.Content.Items.BossArsenal.Crazelyseon.CrazelyseonGnawingRRVisualSystem;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

public sealed class CrazelyseonGravityWell : CrazelyseonLootOrb
{
    private const int Life = 86;
    internal const float AimRange = 620f;
    private const float TravelLimit = 17f;
    private const int AimSyncInterval = 6;
    private const int FineSyncInterval = 12;
    private const float PullRadius = 252f;
    private int aimCooldown;
    // ai[2] is 0 while guided, 1 during free flight, 2 + field age after contact.
    private bool Field => Projectile.ai[2] >= 2;
    private bool Local => Projectile.owner == Main.myPlayer;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 13;
        ProjectileID.Sets.TrailingMode[Type] = 2;
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 140;
    }

    public override void SetDefaults()
    {
        Defaults(62, Life, DamageClass.Magic);
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 22;
        Projectile.netImportant = true;
    }

    private static Vector2 ClampLength(Vector2 v, float max)
        => v.LengthSquared() > max * max ? v.SafeNormalize(Vector2.Zero) * max : v;

    private static bool Finite(Vector2 p) => float.IsFinite(p.X) && float.IsFinite(p.Y);

    // The travel circle needs more than a ray's clearance; the damaging disc may reach
    // a surface, but its center cannot squeeze between or pop through solid tiles.
    private static bool Free(Vector2 center)
    {
        Point tile = center.ToTileCoordinates();
        return WorldGen.InWorld(tile.X, tile.Y, 10)
            && !Collision.SolidCollision(center - new Vector2(7f), 14, 14);
    }
    private static bool Clear(Vector2 a, Vector2 b)
        => Collision.CanHitLine(a - new Vector2(6f), 12, 12, b - new Vector2(6f), 12, 12);

    private static Vector2 ConstrainPath(Vector2 start, Vector2 goal)
    {
        if (Free(goal) && Clear(start, goal)) return goal;
        Vector2 delta = goal - start;
        int steps = Math.Clamp((int)MathF.Ceiling(delta.Length() / 7f), 1, 90);
        Vector2 legal = start;
        for (int i = 1; i <= steps; i++)
        {
            Vector2 candidate = start + delta * (i / (float)steps);
            if (!Free(candidate) || !Clear(legal, candidate)) break;
            legal = candidate;
        }
        return legal;
    }
    internal static Vector2 LegalAim(Vector2 source, Vector2 requested)
    {
        if (!Finite(requested)) return source;
        return ConstrainPath(source, source + ClampLength(requested - source, AimRange));
    }

    private void Open()
    {
        if (Field || !Local) return;
        Projectile.ai[2] = 2f;
        Projectile.timeLeft = Life;
        Projectile.velocity = Vector2.Zero;
        Projectile.netUpdate = true;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => Open();

    private void Fly(Player owner)
    {
        Vector2 center = Projectile.Center;
        Vector2 origin = owner.MountedCenter;
        if (Projectile.ai[2] == 0f)
        {
            Projectile.timeLeft = Life;
            Vector2 intent = new(Projectile.ai[0], Projectile.ai[1]);
            Vector2 goal = Local ? Main.MouseWorld : intent;
            if (!Finite(goal)) goal = origin;
            goal = origin + ClampLength(goal - origin, AimRange);
            bool holding = owner.HeldItem.ModItem is CrazelyseonSingularity && !owner.CCed && !owner.noItems;
            if (Local && (!owner.controlUseItem || !holding))
            {
                // Preserve the outgoing tangent when released directly under the cursor.
                Vector2 heading = (goal - center).LengthSquared() > 9f ? goal - center : Projectile.velocity;
                Projectile.velocity = heading.SafeNormalize((goal - origin).SafeNormalize(Vector2.UnitX * owner.direction)) * 19f;
                Projectile.ai[2] = 1f;
                Projectile.netUpdate = true;
            }
            else
            {
                if (Local)
                {
                    aimCooldown++;
                    float delta = Vector2.DistanceSquared(goal, intent);
                    if ((aimCooldown >= AimSyncInterval && delta > 144f) || (aimCooldown >= FineSyncInterval && delta > 4f))
                    {
                        Projectile.ai[0] = goal.X;
                        Projectile.ai[1] = goal.Y;
                        Projectile.netUpdate = true;
                        aimCooldown = 0;
                    }
                }
                Vector2 error = goal - center;
                Vector2 desired = ClampLength(error * .32f, TravelLimit);
                Projectile.velocity = ClampLength(Vector2.Lerp(Projectile.velocity, desired, .36f), error.Length());
            }
        }
        if (Projectile.ai[2] == 1f)
        {
            // Short free flight, then a stationary field. Steering is disabled on release.
            if (Projectile.timeLeft <= Life - 34 || Vector2.DistanceSquared(center, origin) >= 815f * 815f)
            {
                Open();
                return;
            }
            if (Projectile.timeLeft <= Life - 4)
            {
                NPC target = CrazelyseonLootFx.Target(center, 255f);
                if (target != null)
                {
                    Vector2 desired = (target.Center - center).SafeNormalize(Vector2.UnitX) * 19f;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, .135f);
                }
            }
        }
        Vector2 candidate = center + Projectile.velocity;
        Projectile.Center = ConstrainPath(center, candidate);
        if (Vector2.DistanceSquared(candidate, Projectile.Center) > .04f)
        {
            Open();
            return;
        }
        if (!Main.dedServ)
        {
            Lighting.AddLight(Projectile.Center, .36f, .14f, .56f);
            if (Projectile.velocity.LengthSquared() > 1f && Main.rand.NextBool(2))
                FX.Shadow(Projectile.Center, -Projectile.velocity * .09f);
        }
    }

    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead || Vector2.DistanceSquared(owner.Center, Projectile.Center) > 950f * 950f)
        {
            Projectile.Kill();
            return;
        }

        if (!Field)
        {
            Fly(owner);
            return;
        }
        Projectile.velocity = Vector2.Zero;
        int age = (int)Projectile.ai[2]++ - 2;
        Projectile.timeLeft = Math.Max(1, Life - age);
        if (age == 0 && !Main.dedServ)
        {
            SoundEngine.PlaySound(SoundID.Item74 with { Pitch = -.12f, Volume = .63f }, Projectile.Center);
            FX.Jet(Projectile.Center, Vector2.UnitX, 17, 9f, MathHelper.Pi, true);
        }
        if (!Main.dedServ && age % 3 == 0 && Main.rand.NextBool(2))
        {
            Vector2 ray = Main.rand.NextVector2Unit();
            Dust mote = Dust.NewDustPerfect(Projectile.Center + ray * new Vector2(71f, 34f),
                DustID.Shadowflame, ray.RotatedBy(1.55f) * 2.2f - ray * .85f, 90,
                new Color(167, 126, 229), Main.rand.NextFloat(.65f, 1.02f));
            mote.noGravity = true;
        }

        if (age > 7 && Main.netMode != NetmodeID.MultiplayerClient)
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (!npc.active || !npc.CanBeChasedBy() || npc.boss || npc.realLife >= 0 || npc.knockBackResist <= .12f
                    || NPCID.Sets.ShouldBeCountedAsBoss[npc.type] || npc.lifeMax > 7000) continue;
                Vector2 direction = Projectile.Center - npc.Center;
                float distanceSq = direction.LengthSquared();
                if (distanceSq > PullRadius * PullRadius || distanceSq < 22f * 22f
                    || !Collision.CanHitLine(Projectile.Center, 1, 1, npc.Center, 1, 1)) continue;
                float strength = MathHelper.Clamp(npc.knockBackResist, .12f, 1f);
                Vector2 toward = direction / MathF.Sqrt(distanceSq);
                float radial = Vector2.Dot(npc.velocity, toward);
                if (radial < 4.5f)
                    npc.velocity += toward * MathHelper.Clamp(4.5f - radial, 0f, .26f * strength);
                if (age % 13 == 0 && Main.netMode == NetmodeID.Server) npc.netUpdate = true;
            }
        }

        if (age > 6 && age % 13 == 0 && Main.myPlayer == Projectile.owner &&
            CrazelyseonLootFx.Target(Projectile.Center, 480f) != null)
        {
            float tilt = age * .7f + Projectile.identity;
            FireShard(tilt.ToRotationVector2() * 5f, .65f, false);
        }
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Vector2 closest = targetHitbox.ClosestPointInRect(Projectile.Center);
        float radius = Field ? 31f : 12f;
        return Vector2.DistanceSquared(Projectile.Center, closest) < radius * radius
            && Collision.CanHitLine(Projectile.Center, 1, 1, closest, 1, 1);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        int tick = (int)(Main.GameUpdateCount % 32000) + Projectile.identity;
        if (!Field)
        {
            CrazelyseonLootFx.OldTrail(Projectile, 12f);
            Vector2 axis = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            FX.Glow(Projectile.Center - axis * 15f, axis.ToRotation(), 76f, 21f, new Color(130, 68, 251));
            FX.Disk(Projectile.Center, 57f, -.37f + .18f * MathF.Sin(tick * .12f), tick, 1f, false);
            return false;
        }
        int age = (int)Projectile.ai[2] - 2;
        float fade = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(Projectile.timeLeft / 14f, 0f, 1f));
        float width = MathHelper.SmoothStep(57f, 166f, Math.Min(1f, age / 10f)) + 5f * MathF.Sin(age * .24f);
        float angle = -.20f + .09f * MathF.Sin(age * .07f + Projectile.identity);
        FX.Glow(Projectile.Center, angle, width * 1.32f, width * .41f, new Color(132, 71, 230) * (.65f * fade));
        FX.Disk(Projectile.Center, width, angle, tick, fade, false);
        return false;
    }
}
