using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

internal enum Stroke { Quill, Hunter, Ray, Column, Echo, Relay, Seal, Raven }

public sealed partial class FurnaceAmiya
{
    private static readonly Act[] First = { Act.Quills, Act.Redaction, Act.Relay, Act.Verdict, Act.Ravens };
    private static readonly Act[] Second = { Act.Seven, Act.Relay, Act.Redaction, Act.Quills, Act.Bind, Act.Ravens, Act.Verdict };
    private int Duration => Action switch {
        Act.Open => 66, Act.Turn => 160, Act.Quills => 270, Act.Redaction => 233,
        Act.Relay => 262, Act.Verdict => Unbound ? 270 : 180,
        Act.Seven => 239, Act.Ravens => 222, Act.Bind => 320, _ => 1
    };

    private void Shoot(Stroke kind, Vector2 origin, Vector2 velocity, float param = 0)
    {
        int damage = kind switch {
            Stroke.Ray => 76, Stroke.Column or Stroke.Echo => 64,
            Stroke.Hunter => 52, Stroke.Relay => 0, _ => 48
        };
        float scale = Main.masterMode ? .62f : Main.expertMode ? .75f : 1;
        int id = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, velocity,
            ModContent.ProjectileType<FinaleCast>(), (int)(damage * scale), 2, Main.myPlayer,
            (int)kind, NPC.whoAmI);
        if (Main.projectile.IndexInRange(id) && Main.projectile[id].ModProjectile is FinaleCast shot)
            shot.Init(Serial, param);
    }

    private void Fan(Vector2 from, Vector2 focus, int count, float spacing, float drift)
    {
        Vector2 axis = (focus - from).SafeNormalize(Vector2.UnitY);
        for (int i = 0; i < count; i++)
        {
            float offset = i - (count - 1) / 2f;
            Shoot(Stroke.Quill, from, axis.RotatedBy(offset * spacing) * (3.7f + Math.Abs(offset) * .26f), drift);
        }
    }

    // Range pressure comes from remote writing points, never a teleport or a charge.
    private Vector2 Source(Player target)
    {
        Vector2 muzzle = Muzzle;
        Vector2 offset = muzzle - target.Center;
        return offset.LengthSquared() <= 760 * 760 ? muzzle :
            target.Center + offset.SafeNormalize(Vector2.UnitX) * 540;
    }

    private void Cast(Player target)
    {
        int t = Tick;
        Vector2 point = target.Center;
        Vector2 source = Source(target);
        int sweep = (Step / (Unbound ? Second.Length : First.Length)) % 2 == 0 ? side : -side;
        switch (Action)
        {
            case Act.Quills:
                // Open the fan on alternate beats. Hunters leave through the outer edges,
                // turn back once, then weave without retargeting.
                if (t % 90 == 45)
                {
                    int sign = t == 135 ? -1 : 1;
                    Fan(source, point + target.velocity * 9, Unbound ? 11 : 8, .165f, sign * .012f);
                    for (int i = -1; i <= 1; i += 2)
                        Shoot(Stroke.Hunter, source, (point - source).SafeNormalize(Vector2.UnitY)
                            .RotatedBy(i * 1.35f) * 6.5f);
                }
                if (Unbound && t is 79 or 166)
                    Shoot(Stroke.Ray, source, (point - source).SafeNormalize(Vector2.UnitX), 48);
                break;
            case Act.Redaction:
                // Commit the entire sweep to the same lattice. Every fourth lane is unwritten.
                if (t == 8) anchor = point + target.velocity * 12;
                int lane = (t - 8) / 7;
                if (t >= 8 && (t - 8) % 7 == 0 && lane <= 14 && lane % 4 != 1)
                {
                    Vector2 at = anchor + new Vector2((7 - lane) * sweep * 108, 0);
                    Shoot(Stroke.Column, at, Vector2.UnitY, 44);
                }
                if (t is 34 or 116)
                    Fan(source, point, Unbound ? 7 : 5, .245f, -.009f * sweep);
                if (Unbound && t is 80 or 158)
                    Shoot(Stroke.Hunter, point + new Vector2(410 * sweep, -270), new Vector2(-sweep * 4, 3));
                break;
            case Act.Relay:
                Relay(target, t);
                break;
            case Act.Verdict:
                if (t % 90 == 0)
                {
                    Vector2 dir = (point - source).SafeNormalize(Vector2.UnitX);
                    Shoot(Stroke.Ray, source, dir, 45);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        if (t == 90)
                            Shoot(Stroke.Ray, source + dir.RotatedBy(MathHelper.PiOver2) * (172 * i), dir, 58);
                        else Shoot(Stroke.Ray, source, dir.RotatedBy(.43f * i), 57);
                    }
                }
                if (t % 90 == 68) Fan(source, point, 6, .23f, t == 68 ? .016f : -.016f);
                break;
            case Act.Seven:
                // Seven snapshots, never a continuously homing beam. The glyph on the
                // player's old position marks where the two halves of a stroke will meet.
                if (t >= 24 && (t - 24) % 22 == 0 && (t - 24) / 22 < 7)
                {
                    int i = (t - 24) / 22;
                    Vector2 dir = Vector2.UnitY.RotatedBy((i % 3 - 1) * .69f * sweep);
                    Shoot(Stroke.Echo, point, dir, 46);
                    if (i % 2 == 0)
                        Shoot(Stroke.Hunter, source, (point - source).SafeNormalize(Vector2.UnitY)
                            .RotatedBy(i % 4 == 0 ? 1.05f : -1.05f) * 6);
                }
                break;
            case Act.Ravens:
                // A moving flock bars one side of the screen. The missing pair of
                // birds marks a corridor even before the fold in their path.
                if (t is 10 or 80 or 150)
                {
                    int direction = t == 80 ? sweep : -sweep;
                    int gap = (t / 70 + Step) % 4 - 2;
                    for (int i = -4; i <= 4; i++)
                    {
                        if (i == gap || i == gap + 1) continue;
                        Shoot(Stroke.Raven, point + new Vector2(-direction * 510, i * 87),
                            new Vector2(direction, -.023f * i).SafeNormalize(Vector2.UnitX),
                            direction * (t == 80 ? -.012f : .012f));
                    }
                }
                if (t is 52 or 119 || Unbound && t == 166)
                    Shoot(Stroke.Hunter, source, (point - source).SafeNormalize(Vector2.UnitY).RotatedBy(1.1) * 6);
                break;
            case Act.Bind:
                // The long C_Start clip has its attack event on source frame 150 (tick 200).
                if (t == 12) anchor = point;
                if (t >= 12 && t <= 112 && (t - 12) % 20 == 0)
                {
                    int i = (t - 12) / 20;
                    for (int sign = -1; sign <= 1; sign += 2)
                        Shoot(Stroke.Column, anchor + new Vector2(sign * (635 - 100 * i), 0), Vector2.UnitY, 54);
                }
                if (t == 84) Fan(source, point, 9, .21f, .009f * sweep);
                if (t == 141)
                {
                    Shoot(Stroke.Echo, anchor, Vector2.UnitY, 59);
                    Shoot(Stroke.Echo, anchor, Vector2.UnitX, 59);
                    Shoot(Stroke.Seal, anchor, Vector2.Zero, 59);
                }
                if (t == 200)
                    for (int i = 0; i < 16; i++)
                        Shoot(Stroke.Quill, anchor, ((i + .5f) * MathHelper.TwoPi / 16).ToRotationVector2() * 3, sweep * .018f);
                if (t == 236)
                    for (int i = 0; i < 15; i++)
                        Shoot(Stroke.Quill, anchor, (i * MathHelper.TwoPi / 15).ToRotationVector2() * 3.6f, -sweep * .015f);
                break;
        }
    }

    private Vector2 near, high, far;
    private Vector2 BeaconPosition(int i) => i == 0 ? near : i == 1 ? high : far;

    private void PlaceBeacons()
    {
        // Lock all three points once. Keep the closest one outside Amiya's
        // silhouette even when the player crossed under it during the previous cast.
        float distance = Math.Abs(NPC.Center.X - anchor.X);
        float reach = distance > 240 ? Math.Min(314, distance - 195) : distance + 195;
        near = anchor + new Vector2(side * reach, -48);
        high = anchor + new Vector2(0, -213);
        far = anchor + new Vector2(-side * 288, -48);
        if (Math.Abs(high.X - NPC.Center.X) < 165)
            high.Y = Math.Min(high.Y, NPC.Center.Y - 178);
    }

    internal const int RelayTicks = 28;

    private void Relay(Player target, int t)
    {
        const int launch = 46, leg = RelayTicks;
        if (t == 1)
        {
            PlaceBeacons();
            for (int i = 0; i < 3; i++)
            {
                Vector2 at = BeaconPosition(i);
                int slot = NPC.NewNPC(NPC.GetSource_FromAI(), (int)at.X, (int)at.Y,
                    ModContent.NPCType<PastGuidepost>(), ai0: NPC.whoAmI, ai1: Serial, ai2: i);
                if (Main.npc.IndexInRange(slot))
                {
                    Main.npc[slot].Center = at;
                    Main.npc[slot].netUpdate = true;
                }
            }
        }
        if (t == 0 || exposed) return;
        int live = 0;
        foreach (NPC n in Main.ActiveNPCs)
            if (n.ModNPC is PastGuidepost beacon && beacon.Serial == Serial) live |= 1 << (int)n.ai[2];
        if (live == 0)
        {
            exposed = true;
            NPC.ai[1] = Math.Min(Tick, Duration - 90);
            NPC.netUpdate = true;
            return;
        }

        if (t < launch || (t - launch) % leg != 0) return;
        // The spark goes out and back. A broken node lets it pass without a burst.
        int hop = (t - launch) / leg;
        int index = Math.Abs(hop - 3);
        Vector2 start = hop == 0 ? Source(target) : BeaconPosition(index);
        if (hop > 0 && (live & (1 << index)) != 0)
        {
            Fan(start, target.Center, Unbound ? 9 : 7, .29f, hop % 2 == 0 ? -.013f : .013f);
            if (Unbound || hop == 3)
                Shoot(Stroke.Hunter, start, new Vector2(hop % 2 == 0 ? 5 : -5, -5));
        }
        if (hop < 5)
        {
            int next = Math.Abs(hop - 2);
            Shoot(Stroke.Relay, start, (BeaconPosition(next) - start) / leg, leg);
            if ((live & (1 << next)) != 0)
                foreach (NPC n in Main.ActiveNPCs)
                    if (n.ModNPC is PastGuidepost post && post.Serial == Serial && (int)n.ai[2] == next)
                    {
                        n.ai[3] = leg;
                        n.netUpdate = true;
                    }
        }
    }
}
