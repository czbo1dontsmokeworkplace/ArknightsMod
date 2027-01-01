using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    private void TrySpawnSchool(Player player)
    {
        bool mounted = Stage == TideStage.LastTide;
        // The first mounted school clears before the opening beam. Leave the
        // beam itself empty, then resume when the dragon starts its next move.
        int elapsed = Timer - (mounted ? 20 : 90);
        int interval = mounted ? 420 : 480;
        if (mounted && elapsed > 0)
        {
            elapsed -= IsharmlaDragon.FinalBreathPatternLength;
            if (elapsed < 0) return;
            elapsed += interval;
        }
        if (elapsed < 0 || elapsed % interval != 0 || Dragon is not { Dying: 0 } dragon ||
            dragon.Pattern == (int)TideMotion.AtomicBreath && dragon.LocalTimer >= IsharmlaDragon.FinalBreathGatherStart ||
            SeabornCount() + IsharmlaSchool.Count > 12) return;

        int wave = elapsed / interval + (mounted ? 2 : 0);
        int type = (wave % 3) switch
        {
            1 => ModContent.NPCType<IsharmlaSchoolDiver>(),
            2 => ModContent.NPCType<IsharmlaSchoolDrifter>(),
            _ => ModContent.NPCType<IsharmlaSchool>()
        };
        int direction = wave % 2 == 0 ? 1 : -1;
        if (player.Center.X < 1000) direction = -1;
        if (player.Center.X > Main.maxTilesX * 16 - 1000) direction = 1;
        Vector2 origin = IsharmlaSchool.RouteOrigin(player.Center, player.Center.X, direction, 0);
        for (int i = 0; i < IsharmlaSchool.Count; i++)
        {
            Vector2 at = IsharmlaSchool.Position(origin, direction, i, 0);
            int slot = NPC.NewNPC(NPC.GetSource_FromAI(), (int)at.X, (int)at.Y, type,
                ai0: Timer, ai1: player.whoAmI, ai2: player.Center.X);
            if (slot >= Main.maxNPCs) break;
            var fish = (IsharmlaSchool)Main.npc[slot].ModNPC;
            fish.Bind(this, IsharmlaSchool.SchoolKind, origin, new Vector2(direction, i));
            fish.NPC.Center = at;
            fish.NPC.netUpdate = true;
        }
    }
}

// One time base for the whole school, even if the front member is killed.
// Origin and Launch (direction, ordinal) are synced by IsharmlaSeaborn.
public class IsharmlaSchool : IsharmlaSeaborn
{
    internal const int Count = 4, SchoolKind = 5;
    private const int FollowTicks = 180, Lifetime = 330;
    private const float FollowX = .4f, Amplitude = 80f, Frequency = MathHelper.Pi / 340f;
    protected virtual int Facing => 1;

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = 56;
        NPC.height = 34;
        NPC.damage = 48;
        NPC.knockBackResist = 0;
    }

    internal static Vector2 RouteOrigin(Vector2 player, float startX, int direction, int age)
    {
        float x = startX + (player.X - startX) * FollowX;
        float radius = MathHelper.Lerp(160f, 320f, age / (FollowTicks - 1f));
        // Fit the entire sine under the upper boundary of the player's circle
        // in screen coordinates. Both signs of dx matter on a sloping section.
        float lift = 0;
        int steps = (int)MathF.Ceiling(radius / 2f);
        for (int j = -steps; j <= steps; j++)
        {
            float dx = radius * j / steps;
            float wave = Amplitude * MathF.Sin(direction * (player.X - x + dx) * Frequency);
            float top = MathF.Sqrt(Math.Max(0, radius * radius - dx * dx));
            lift = Math.Max(lift, wave + top);
        }
        return new Vector2(x, player.Y - lift - .1f);
    }

    private static float Travel(int index, int age) => -500f - 114f * index + 245f * age / 60f;

    internal static Vector2 Position(Vector2 origin, int direction, int index, int age)
    {
        float distance = Travel(index, age);
        return origin + new Vector2(direction * distance, Amplitude * MathF.Sin(distance * Frequency));
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return Boss is { Transition: 0, Stage: TideStage.Leviathan or TideStage.LastTide } && Age < Lifetime;
    }

    public override void AI()
    {
        var boss = Boss;
        int target = (int)NPC.ai[1];
        if (boss is not { Transition: 0, Stage: TideStage.Leviathan or TideStage.LastTide } ||
            !Main.player.IndexInRange(target) || !Isharmla.IsCombatTarget(Main.player[target]) ||
            boss.Timer - (int)NPC.ai[0] >= Lifetime)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) IsharmlaWorld.Deactivate(NPC);
            return;
        }
        int direction = (int)Launch.X, index = (int)Launch.Y;
        int previousAge = Age;
        Age = Math.Max(Age, boss.Timer - (int)NPC.ai[0]);
        if (Age < FollowTicks)
            Origin = RouteOrigin(Main.player[target].Center, NPC.ai[2], direction, Age);
        // Freeze the last constrained position, never snap back to the spawn line.
        if (previousAge < FollowTicks && Age >= FollowTicks && boss.Authority) NPC.netUpdate = true;
        NPC.Center = Position(Origin, direction, index, Age);
        NPC.velocity = Vector2.Zero;
        NPC.timeLeft = 1800;
        NPC.spriteDirection = direction * Facing;
        NPC.rotation = MathF.Atan(direction * Amplitude * Frequency * MathF.Cos(Travel(index, Age) * Frequency));
    }
}

public sealed class IsharmlaSchoolDiver : IsharmlaSchool
{
    public override string Texture => Isharmla.Root + "ReefDiverCharged";
    protected override int FrameCount => 1;
    protected override int FrameWidth => 74;
}

public sealed class IsharmlaSchoolDrifter : IsharmlaSchool
{
    public override string Texture => Isharmla.Root + "BoneSeaDrifter";
    protected override int FrameCount => 1;
    protected override int FrameWidth => 46;
    protected override int Facing => -1;
    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = 32;
        NPC.height = 24;
    }
}
