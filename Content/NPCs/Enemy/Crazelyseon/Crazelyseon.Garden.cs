using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    private static int GardenLength(Move move) => (move == Move.Sundew ? 214 : 168) * 2 + 23;
    private int GardenBeat => (GardenLength(Attack) - 23) / 2;
    internal bool IsGarden => Attack is Move.Blossom or Move.Trellis or Move.Pollinate
        or Move.Sundew or Move.Corolla or Move.Graft;

    private void RunGarden(Player player)
    {
        int t = Tick % GardenBeat, round = Tick / GardenBeat;
        if (round > 1)
        {
            Glide(player.Center - new Vector2(0, 230), 13, .1f);
            FinishAt(GardenLength(Attack), player);
            return;
        }
        if (t == 0 && round == 1 && Authority)
        {
            anchor = ArenaPoint(player.Center);
            NPC.netUpdate = true;
        }
        float side = Hand * (round == 0 ? 1 : -1);
        float angle = Variation switch
        {
            0 => round == 0 ? 0 : MathHelper.PiOver2,
            1 => side * .71f,
            _ => round == 0 ? MathHelper.PiOver2 : -.34f * side
        };
        Vector2 axis = angle.ToRotationVector2(), normal = new(-axis.Y, axis.X);
        Vector2 entry = anchor + new Vector2(638 * side, -358);
        if (t == 16)
        {
            if (!Main.dedServ) CrazelyseonVisuals.EmitFold(NPC.Center, entry, axis);
            NPC.Center = entry;
            NPC.velocity = Vector2.Zero;
            Cue(EchoCue.Seed, entry);
            if (Authority) NPC.netUpdate = true;
        }
        if (t < 16) NPC.velocity *= .81f;
        else
        {
            float u = Smooth((t - 16) / 145f);
            Glide(entry + new Vector2(-side * 1120 * u, -180 * MathF.Sin(u * MathHelper.Pi)), 24, .14f);
        }
        CuePulse(t - 16, 48);
        if (!Authority) return;

        // Two dormant sites per blink. All secondary shots are committed at the
        // same world positions, even if the player changes direction or target.
        float half = Attack == Move.Sundew ? 268 : Attack == Move.Trellis ? 546 : 426;
        Vector2 mid = anchor + normal * (Variation == 2 ? 152 * side : 0);
        for (int bank = -1; bank <= 1; bank += 2)
        {
            Vector2 root = mid + axis * (bank * half);
            Vector2 inward = -bank * axis;
            if (t == 16) Spawn(HazardKind.Nursery, root, Vector2.Zero, 48, bank * side);
            switch (Attack)
            {
                case Move.Blossom when t == 46:
                    // The opposing flowers leave a clear channel along their common axis.
                    for (int i = 0; i < 18; i++)
                        if (i % 9 != 0)
                            Spawn(HazardKind.Crescent, root, inward.RotatedBy(i * MathHelper.Pi / 9) * 10.4f,
                                36 + (bank > 0 ? 19 : 0), bank * .16f);
                    break;
                case Move.Trellis when t is 35 or 91:
                    // First a thorn between the buds, then two parallel fences with a safe middle.
                    if (t == 35 && bank < 0)
                        Spawn(HazardKind.Thorn, root, axis, 47, 2 * half);
                    if (t == 91)
                        Spawn(HazardKind.Thorn, root - normal * 842, normal, 43, 1684);
                    break;
                case Move.Pollinate when t == 40:
                    for (int i = -2; i <= 2; i++)
                        Spawn(HazardKind.Boomerang, root, inward.RotatedBy(i * .33f) * 12,
                            33 + (i + 2) * 7, bank * side * 2.45f);
                    break;
                case Move.Sundew when t is 24 or 87:
                    if ((t == 24) == (bank < 0))
                        Spawn(HazardKind.Resonance, root, Vector2.Zero, ArcWarning(42), angle + bank * .41f);
                    break;
                case Move.Corolla when t == 47:
                    for (int i = -2; i <= 2; i++)
                    {
                        Vector2 radial = inward.RotatedBy(i * .57f);
                        Spawn(HazardKind.Satellite, root + radial * 154,
                            radial.RotatedBy(bank * side * MathHelper.PiOver2) * 10.8f, 39 + 6 * Math.Abs(i), bank * side);
                    }
                    break;
                case Move.Graft when t is 23 or 93:
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 start = root + normal * ((i - 1) * 188);
                        Vector2 dir = inward.RotatedBy((t == 23 ? 1 : -1) * .5f);
                        Spawn(HazardKind.Echo, start, dir * 49, 41 + i * 5);
                    }
                    break;
            }
        }
    }
}

// Exposure ends on leaving a living flower. Overlaps never multiply the penalty.
public sealed class NurseryExposure : ModPlayer
{
    internal bool Exposed { get; private set; }
    public override void ResetEffects() => Exposed = false;
    public override void PostUpdateEquips()
    {
        int id = NPC.FindFirstNPC(ModContent.NPCType<Crazelyseon>());
        if (id < 0 || Main.npc[id].ModNPC is not Crazelyseon boss || Player.dead || Player.ghost) return;
        if (Player.DistanceSQ(boss.NPC.Center) <= Crazelyseon.DisengageRange * Crazelyseon.DisengageRange)
        {
            Player.wingTime = Player.wingTimeMax;
            Player.rocketTime = Player.rocketTimeMax;
        }
        if (!boss.CanStabilize) return;
        Exposed = boss.InSoil(Player.Hitbox) || InTemporaryBloom();
        if (Exposed) Player.GetAttackSpeed(DamageClass.Generic) *= .5f;
    }

    public override void UpdateBadLifeRegen()
    {
        if (!Exposed) return;
        Player.lifeRegenTime = 0;
        Player.lifeRegen = Math.Min(0, Player.lifeRegen) - 100;
    }

    private bool InTemporaryBloom()
    {
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.ModProjectile is not CrazelyseonHazard { Kind: HazardKind.Nursery, Live: true, Parent: not null } h ||
                !h.InBloom(Player.Hitbox)) continue;
            return true;
        }
        return false;
    }
}
