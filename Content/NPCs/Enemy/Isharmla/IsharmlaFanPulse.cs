using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class IsharmlaFanPulse : ModProjectile
{
    public const int LaneCount = 5;
    public const int LiveTicks = 180;
    public const int GlowTicks = LiveTicks + 13;
    public const float ArcStep = .228f;
    public const float LaneStart = 195f * IsharmlaRules.DragonSizeFactor;
    public const float LaneEnd = 2700f;
    public const float HitWidth = 34f;
    private int headIndex = -1, encounter, serial;
    private Vector2 retirementSource, retirementFacing;
    private int retirementClock = -1;
    internal bool OwnedBy(Isharmla owner) => headIndex == owner.DragonIndex && encounter == owner.Encounter;
    internal bool TryRetirementPose(out Vector2 source, out Vector2 facing, out int clock)
    {
        source = retirementSource;
        facing = retirementFacing;
        clock = retirementClock;
        return clock >= 0;
    }

    internal static float BeamEnergy(int time)
    {
        int elapsed = time - IsharmlaDragon.FanBurstFire;
        return elapsed < LiveTicks ? MathHelper.Lerp(1f, .83f, IsharmlaRules.Smooth(elapsed / 18f))
            : .83f * (1f - IsharmlaRules.Smooth((elapsed - LiveTicks) / (float)(GlowTicks - LiveTicks)));
    }
    public override string Texture => "ArknightsMod/Assets/null";

    public override void SetStaticDefaults()
        => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2840;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 18;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = IsharmlaDragon.FanBurstFire - IsharmlaDragon.FanBurstLock + GlowTicks + 24;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    internal static void Spawn(IsharmlaDragon dragon, Vector2 source, Vector2 direction, int damage)
    {
        if (!dragon.Authority) return;
        int i = Projectile.NewProjectile(dragon.NPC.GetSource_FromAI(), source, direction.SafeNormalize(Vector2.UnitX),
            ModContent.ProjectileType<IsharmlaFanPulse>(), damage, 0f, Main.myPlayer);
        if (i >= Main.maxProjectiles || Main.projectile[i].ModProjectile is not IsharmlaFanPulse pulse) return;
        pulse.headIndex = dragon.NPC.whoAmI;
        pulse.encounter = dragon.Encounter;
        pulse.serial = dragon.Serial;
        Main.projectile[i].netUpdate = true;
    }
    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(headIndex);
        writer.Write(encounter);
        writer.Write(serial);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        headIndex = reader.ReadInt32();
        encounter = reader.ReadInt32();
        serial = reader.ReadInt32();
    }
    private IsharmlaDragon Head => headIndex >= 0 && headIndex < Main.maxNPCs &&
        Main.npc[headIndex] is { active: true, ModNPC: IsharmlaDragon dragon } &&
        dragon.Encounter == encounter && dragon.Serial == serial && dragon.Dying == 0 &&
        dragon.Boss is { Transition: 0 } boss && (boss.Stage == TideStage.Finale
            ? dragon.Pattern == (int)TideMotion.AtomicBreath
            : dragon.Pattern == IsharmlaDragon.FanBurstPattern) ? dragon : null;

    private static int FanClock(IsharmlaDragon head) => head.LocalTimer -
        (head.Pattern == (int)TideMotion.AtomicBreath ? IsharmlaDragon.FinalBreathStart - IsharmlaDragon.FanBurstFire : 0);
    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        IsharmlaDragon head = Head;
        if (head == null || FanClock(head) >= IsharmlaDragon.FanBurstFire + GlowTicks)
        {
            if (head != null) retirementClock = FanClock(head);
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        GetLanePose(head, out Vector2 source, out Vector2 forward);
        retirementSource = source;
        retirementFacing = forward;
        retirementClock = FanClock(head);
        int age = FanClock(head) - IsharmlaDragon.FanBurstFire;
        if (!Main.dedServ && IsLive(FanClock(head)) && age % 3 == 0)
        {
            for (int lane = 0; lane < LaneCount; lane++)
            {
                Vector2 axis = LaneDirection(forward, lane);
                float travel = LaneStart + 18 + (age * 37 + lane * 61) % 215;
                IsharmlaWaterDebris.NativeTrail(source + axis * travel, axis * 12f, age % 2 == lane % 2,
                    false, .85f, .92f);
            }
        }
    }
    public override void OnHitPlayer(Player target, Player.HurtInfo info)
        => IsharmlaFinale.OnBreathHit(Head?.Boss, target, info);

    public override bool? CanDamage() => Head is { } head && IsLive(FanClock(head)) ? null : false;
    internal static bool IsLive(int clock) => clock >= IsharmlaDragon.FanBurstFire && clock < IsharmlaDragon.FanBurstFire + LiveTicks;
    public static Vector2 LaneDirection(Vector2 forward, int lane)
        => forward.SafeNormalize(Vector2.UnitX).RotatedBy((lane - (LaneCount - 1) * .5f) * ArcStep);
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Head is not { } head || !IsLive(FanClock(head))) return false;
        GetLanePose(head, out Vector2 source, out Vector2 forward);
        return Hits(source, forward, targetHitbox);
    }

    private void GetLanePose(IsharmlaDragon head, out Vector2 source, out Vector2 forward)
    {
        // Use the same moving mouth and heading for live graphics, particles, and collision.
        bool fired = FanClock(head) >= IsharmlaDragon.FanBurstFire;
        source = fired ? head.Muzzle : Projectile.Center;
        forward = fired ? head.Direction : Projectile.velocity;
    }

    internal static bool Hits(Vector2 source, Vector2 forward, Rectangle hitbox)
    {
        // Mouth bloom is just presentation. The damaging lanes begin at the separation point,
        // so a player beside the head never hits an untelegraphed solid collision wedge.
        for (int lane = 0; lane < LaneCount; lane++)
        {
            Vector2 axis = LaneDirection(forward, lane);
            float along = 0f;
            if (Collision.CheckAABBvLineCollision(hitbox.TopLeft(), hitbox.Size(),
                source + axis * LaneStart, source + axis * LaneEnd, HitWidth, ref along))
                return true;
        }
        return false;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Head is { } head)
        {
            GetLanePose(head, out Vector2 source, out Vector2 forward);
            DrawPulseAtMouth(FanClock(head), source, forward, head.Muzzle);
        }
        return false;
    }

    internal static void DrawPulse(int time, Vector2 source, Vector2 forward)
        => DrawPulseAtMouth(time, source, forward, source);

    internal static float WarningBuild(int time, int lane)
    {
        int offset = Math.Abs(lane - LaneCount / 2);
        int reveal = 100 + offset * 48;
        return IsharmlaRules.Smooth((time - reveal) / 61f);
    }

    private static void DrawPulseAtMouth(int time, Vector2 source, Vector2 forward, Vector2 liveMouth)
    {
        SpriteBatch batch = Main.spriteBatch;
        Color blue = IsharmlaVisuals.ShotBlue;
        bool warning = time < IsharmlaDragon.FanBurstFire;
        float build = IsharmlaRules.Smooth((time - IsharmlaDragon.FanBurstAim) /
            (float)(IsharmlaDragon.FanBurstFire - IsharmlaDragon.FanBurstAim));
        int elapsed = time - IsharmlaDragon.FanBurstFire;
        float flash = BeamEnergy(time);
        for (int lane = 0; lane < LaneCount; lane++)
        {
            Vector2 axis = LaneDirection(forward, lane);
            Vector2 start = source + axis * LaneStart, end = source + axis * LaneEnd;
            if (warning)
            {
                // Five split rails with dark casing; the unlit gaps are actual escape paths.
                float laneBuild = WarningBuild(time, lane);
                if (laneBuild <= .001f) continue;
                Vector2 tip = Vector2.Lerp(start, end, MathHelper.Lerp(.24f, 1f, laneBuild));
                IsharmlaPresentation.DrawChargeLane(start, tip, blue * laneBuild, laneBuild, HitWidth * .56f, visibility: laneBuild);
                // At this narrow width, the baked rim alone is subpixel at ordinary zoom.
                // Put two explicit contrast keylines on the actual lane edges.
                Vector2 edge = new Vector2(-axis.Y, axis.X) * (HitWidth * .5f);
                float edgeStrength = (.52f + .36f * build) * laneBuild;
                IsharmlaVisuals.DrawReadableRail(start + edge, tip + edge, blue, edgeStrength, 1.6f);
                IsharmlaVisuals.DrawReadableRail(start - edge, tip - edge, blue, edgeStrength, 1.6f);
                float phase = (time * .023f + lane * .058f) % 1f;
                Vector2 at = Vector2.Lerp(start, tip, MathHelper.Clamp(phase, 0f, 1f));
                var glow = IsharmlaVisuals.Glow;
                batch.Draw(glow, at - Main.screenPosition, null, IsharmlaVisuals.ShotIce * (laneBuild * (.33f + build * .40f)),
                    axis.ToRotation(), glow.Size() * .5f, new Vector2(1.35f, .18f), SpriteEffects.None, 0f);
            }
            else
            {
                IsharmlaVisuals.LuminousBeam(start, axis, LaneEnd - LaneStart, 69f, flash * .67f);
                Stream(batch, start, end, elapsed, lane, flash);
                Stream(batch, liveMouth, start, elapsed, lane + LaneCount, flash * .40f, 10);
            }
        }
        float power = warning ? build : flash;
        IsharmlaVisuals.Orb(liveMouth, new Vector2(100f, 66f) * power, blue * (.66f * power));
        IsharmlaVisuals.Orb(liveMouth, new Vector2(35f, 26f) * power, Color.White * (.88f * power));
    }

    private static void Stream(SpriteBatch batch, Vector2 start, Vector2 end, int age, int lane, float power, int count = 62)
    {
        Vector2 travel = end - start, axis = travel.SafeNormalize(Vector2.UnitX);
        Vector2 normal = new(-axis.Y, axis.X);
        Texture2D glow = IsharmlaVisuals.Glow;
        float angle = axis.ToRotation();
        for (int i = 0; i < count; i++)
        {
            uint seed = unchecked((uint)(lane * 7589 + i * 24317));
            float shift = Unit(seed), drift = MathHelper.Lerp(.009f, .029f, Unit(seed + 1u));
            float phase = (i / (float)count + shift / count + age * drift) % 1f;
            float life = 4f + 7f * Unit(seed + 2u);
            float cycle = (age / life + shift) % 1f;
            float bright = IsharmlaRules.Smooth(cycle * 7f) * (1f - cycle) * power;
            float lateral = ((Unit(seed + 3u) * 2f - 1f) * 18f) * (.65f + cycle * .45f);
            Vector2 at = start + travel * phase + normal * lateral - Main.screenPosition;
            if (at.X < -110f || at.X > Main.screenWidth + 110f || at.Y < -110f || at.Y > Main.screenHeight + 110f) continue;
            float length = 27f + 66f * Unit(seed + 4u);
            Color rim = i % 6 == 0 ? new Color(129, 157, 249) : IsharmlaVisuals.ShotBlue;
            batch.Draw(glow, at, null, rim * (bright * .92f), angle,
                glow.Size() * .5f, new Vector2(length * 1.6f, 17f) / glow.Width, SpriteEffects.None, 0f);
            batch.Draw(glow, at, null, IsharmlaVisuals.ShotIce * (bright * 1.18f), angle,
                glow.Size() * .5f, new Vector2(length, 5f + 4f * Unit(seed + 5u)) / glow.Width, SpriteEffects.None, 0f);
        }
    }

    private static float Unit(uint x)
    {
        x ^= x >> 16; x = unchecked(x * 0x7feb352du); x ^= x >> 15;
        x = unchecked(x * 0x846ca68bu); x ^= x >> 16;
        return (x & 0x00ffffffu) / 16777216f;
    }
}
