using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    // One authoritative encounter: the shade has no separate life bar, target or loot.
    private const int DuetBeat = 112, DuetDuration = DuetBeat * 3;
    private int duetPhase, shadeAge, shadeLaunch = -1, shadeRun, shadeLead;
    private Vector2 shadeStart, shadeEnd, duetStart, duetEnd;
    private float sawSpeed;
    internal Vector2 ShadeCenter { get; private set; }
    internal Vector2 ShadeLast { get; private set; }
    internal Vector2 ShadeTarget => shadeEnd;
    internal float ShadeSpin { get; private set; }
    internal float ShadeWarning { get; private set; }
    internal bool ShadeStrike { get; private set; }
    internal bool ShadePresent => shadeAge > 0 && PermitsHazards;
    internal float ShadeOpacity => ShadePresent
        ? Smooth(shadeAge / 28f) * (Attack == Move.Death ? Smooth((FinaleLength - Tick) / 52f) : 1f) : 0f;
    private bool shadeDirected;

    private void WriteShade(BinaryWriter writer)
    {
        writer.Write(shadeAge);
        if (shadeAge == 0) return;
        writer.WriteVector2(ShadeCenter);
        writer.Write(ShadeSpin);
        writer.Write(sawSpeed);
        writer.Write(shadeLaunch);
        if (shadeLaunch >= 0)
        {
            writer.Write(shadeRun);
            writer.Write(shadeLead);
            writer.WriteVector2(shadeStart);
            writer.WriteVector2(shadeEnd);
        }
        if (Attack == Move.Duet)
        {
            writer.WriteVector2(duetStart);
            writer.WriteVector2(duetEnd);
        }
    }

    private void ReadShade(BinaryReader reader)
    {
        shadeAge = reader.ReadInt32();
        if (shadeAge == 0) return;
        ShadeLast = ShadeCenter = reader.ReadVector2();
        ShadeSpin = reader.ReadSingle();
        sawSpeed = reader.ReadSingle();
        shadeLaunch = reader.ReadInt32();
        if (shadeLaunch >= 0)
        {
            shadeRun = reader.ReadInt32();
            shadeLead = reader.ReadInt32();
            shadeStart = reader.ReadVector2();
            shadeEnd = reader.ReadVector2();
        }
        if (Attack == Move.Duet)
        {
            duetStart = reader.ReadVector2();
            duetEnd = reader.ReadVector2();
        }
    }

    private void BeginShade()
    {
        shadeDirected = ShadeStrike = false;
        ShadeWarning = 0f;
        if (shadeAge == 0 && Authority && NPC.life * 2 <= NPC.lifeMax && Attack != Move.Death)
        {
            shadeAge = 1;
            ShadeCenter = NPC.Center;
            NPC.netUpdate = true;
        }
        ShadeLast = ShadeCenter;
    }

    private static float RushEase(float x) => .42f * x + .58f * Smooth(x);

    private void LockShade(Vector2 destination, int warning, int travel)
    {
        if (!Authority || !ShadePresent || shadeAge < 24 || shadeLaunch >= 0) return;
        if (Vector2.DistanceSquared(destination, ShadeCenter) < 180 * 180) return;
        shadeStart = ShadeCenter;
        shadeEnd = destination;
        // The shade uses swept contact up to 64 pixels per frame. Keep even
        // a distant assist within that bound without shortening its warning.
        shadeRun = Math.Max(travel, (int)MathF.Ceiling(Vector2.Distance(shadeStart, shadeEnd) * 1.29f / 62f));
        shadeLead = warning;
        shadeLaunch = Tick + warning;
        Spawn(HazardKind.ShadeContact, shadeStart, Vector2.Zero, warning + shadeRun + 3);
        NPC.netUpdate = true;
    }

    private void ShadeFire(Vector2 origin, Vector2 target, int beat)
    {
        if (!Authority) return;
        float direction = (target - origin).ToRotation();
        for (int j = -4; j <= 4; j++)
        {
            // Keep an opening between the moving banks. Never aim again once fired.
            if (Math.Abs(j) <= 1) continue;
            float angle = direction + j * .159f + (beat % 2 == 0 ? .09f : -.09f);
            Vector2 axis = angle.ToRotationVector2();
            Spawn(HazardKind.Crescent, origin + axis * 38f, axis * (11.2f + .45f * Math.Abs(j)),
                25 + Math.Abs(j), Math.Sign(j) * .21f);
        }
    }

    private void UpdateShade(Player p)
    {
        if (!ShadePresent) return;
        shadeAge++;
        if (Attack == Move.Death && !shadeDirected)
        {
            ShadeCenter = Vector2.Lerp(ShadeCenter, NPC.Center, .11f);
        }
        else if (shadeLaunch >= 0)
        {
            int age = Tick - shadeLaunch;
            if (age < 0)
            {
                ShadeCenter = shadeStart;
                ShadeWarning = Smooth((age + shadeLead + 1f) / 9f);
            }
            else if (age < shadeRun)
            {
                ShadeStrike = true;
                ShadeCenter = Vector2.Lerp(shadeStart, shadeEnd, RushEase((age + 1f) / shadeRun));
                if (age == 0) Cue(EchoCue.Shade, shadeStart);
            }
            else shadeLaunch = -1;
        }
        else if (!shadeDirected)
        {
            Vector2 opposite = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
            Vector2 orbit = opposite.RotatedBy(.41f * MathF.Sin(shadeAge * .032f));
            Vector2 goal = p.Center + orbit * (480 + 78 * MathF.Cos(shadeAge * .041f));
            Vector2 delta = goal - ShadeCenter;
            ShadeCenter += delta.SafeNormalize(Vector2.Zero) * Math.Min(31, delta.Length() * .095f);
            bool support = IsGarden || Attack is Move.Skyfall or Move.Convergence or Move.Orrery or Move.Retreat;
            if (support && (Tick is 44 or 192) && shadeAge > 38 && Vector2.DistanceSquared(ShadeCenter, p.Center) > 185f * 185f)
                ShadeFire(ShadeCenter, p.Center, Tick / 100);
        }
        float throttle = ShadeStrike ? 1f : Math.Max(ShadeWarning, ChargeGlow * .76f);
        sawSpeed = MathHelper.Lerp(sawSpeed, .082f + .144f * throttle, .16f);
    }

    // The fourth phase alternates a sliding lane and a perpendicular
    // crossing. The fifth snapshots two foci and trades their positions.
    private void RunCounterpoint(Player player, int beat, int t)
    {
        shadeDirected = true;
        NPC.velocity = Vector2.Zero;
        if (t == 0 && Authority)
        {
            anchor = ArenaPoint(player.Center);
            NPC.netUpdate = true;
        }
        float direction = beat == 1 ? -Hand : Hand;
        Vector2 axis = (beat * 1.04f * Hand + (Phase == 4 ? .18f : .64f)).ToRotationVector2();
        Vector2 normal = new(-axis.Y, axis.X);
        float slide = Smooth((t - 23) / 66f);
        Vector2 offset = Phase == 4
            ? axis * 685 + normal * (direction * (slide - .5f) * 764)
            : axis.RotatedBy(direction * MathHelper.Pi * slide) * 568;
        NPC.Center = Vector2.Lerp(NPC.Center, anchor + offset, .19f);
        ShadeCenter = Vector2.Lerp(ShadeCenter, anchor - offset, .19f);
        if (Phase == 4)
        {
            if (t == 12)
                for (int side = -1; side <= 1; side += 2)
                {
                    Seam(axis, side * 273, 41);
                    for (int lane = -3; lane <= 3; lane++)
                    {
                        if (Math.Abs(lane - side) <= 1) continue;
                        Vector2 point = anchor + normal * (side * 786) + axis * (lane * 193);
                        Spawn(HazardKind.Echo, point, -normal * side * 56, 49 + 6 * side);
                    }
                }
            CuePulse(t - 12, 41);
        }
        else
        {
            if (t is 9 or 42)
            {
                Vector2 source = t == 9 ? NPC.Center : ShadeCenter;
                ShadeFire(source, anchor, beat);
                Cue(EchoCue.Echo, source);
            }
            if (t == 34)
            {
                if (beat == 2) Seam(normal, 0, 52);
                else for (int j = 0; j < 4; j++)
                    Spawn(HazardKind.Mine, anchor + axis.RotatedBy(j * MathHelper.PiOver2) * 313, Vector2.Zero, 47);
            }
            CuePulse(t - 34, beat == 2 ? 52 : 47);
        }
    }

    // Screen and fire, opposing charge, then a crossed dive. Both sight lines
    // lock together and stay fixed for the whole warning window.
    private void RunDuet(Player p)
    {
        if (Tick >= DuetDuration) { FinishAt(DuetDuration, p); return; }
        int beat = Tick / DuetBeat, t = Tick % DuetBeat;
        if (Phase >= 4)
        {
            RunCounterpoint(p, beat, t);
            return;
        }
        const int lockAt = 32, launch = 64, duration = 37;
        float side = Hand;
        Vector2 axis = new Vector2(side, 0).RotatedBy(beat == 1 ? -.36f * side : .11f * side);
        Vector2 a = beat switch
        {
            0 => new Vector2(792 * side, -330),
            1 => axis * 705,
            _ => new Vector2(-551 * side, -420)
        };
        Vector2 b = beat switch
        {
            0 => new Vector2(414 * side, -74),
            1 => -axis * 705,
            _ => new Vector2(551 * side, -420)
        };
        NPC.velocity = Vector2.Zero;
        shadeDirected = true;
        if (t < lockAt)
        {
            float blend = .09f + .11f * Smooth(t / (float)lockAt);
            NPC.Center = Vector2.Lerp(NPC.Center, p.Center + a, blend);
            ShadeCenter = Vector2.Lerp(ShadeCenter, p.Center + b, blend);
        }
        if (t == lockAt && Authority)
        {
            Vector2 lead = p.velocity * 6f;
            if (lead.LengthSquared() > 72 * 72) lead = lead.SafeNormalize(Vector2.Zero) * 72;
            Vector2 target = p.Center + lead;
            duetStart = NPC.Center;
            duetEnd = target - a * .97f;
            LockShade(target - b, launch - lockAt, duration);
            NPC.netUpdate = true;
        }
        if (beat == 0)
        {
            ChargeGlow = Smooth(t / 28f) * Smooth((96 - t) / 27f);
            if (t is 23 or 45 or 67) ShadeFire(NPC.Center, p.Center, t / 22);
        }
        else if (t >= lockAt && t < launch)
        {
            Sight = (duetEnd - duetStart).SafeNormalize(Vector2.UnitX);
            SightReach = Vector2.Distance(duetEnd, duetStart);
            SightOpacity = ChargeGlow = Smooth((t - lockAt + 1) / 10f);
        }
        else if (t >= launch && t < launch + duration)
        {
            NPC.Center = Vector2.Lerp(duetStart, duetEnd, RushEase((t - launch + 1f) / duration));
            NPC.damage = NPC.defDamage;
            DashGlow = Smooth((launch + duration - t) / 7f);
            if (t == launch) Cue(EchoCue.Dash, NPC.Center);
        }
    }
}

