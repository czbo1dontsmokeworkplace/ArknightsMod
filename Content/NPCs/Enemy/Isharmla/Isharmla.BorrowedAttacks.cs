
using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    private void BorrowedAssault(Isharmla boss, Player player, bool final)
    {
        int t = LocalTimer;
        bool blades = Pattern == (int)TideMotion.NetherCurrent;
        bool rising = Pattern == (int)TideMotion.AbyssalRise;
        Vector2 arena = IsharmlaAbyss.ScoreCenter(Aim);
        float phase = AttackSide * (.009f * t + (blades ? -.7f : .54f));
        Navigate(arena + new Vector2(MathF.Cos(phase) * 1010f, MathF.Sin(phase) * 580f - 110f), 26f, .040f);
        if (!Authority || !player.active || player.dead) return;
        Vector2 target = IsharmlaAbyss.ScoreCenter(IsharmlaRules.BoundedAim(player.Center +
            Vector2.Clamp(player.velocity * 8f, new(-155f), new(155f))));
        if (blades)
        {
            if (t == 45)
            {
                int side = target.X < 1250f ? 1 : target.X > Main.maxTilesX * 16f - 1250f ? -1 : AttackSide;
                IsharmlaNetherBlade.SpawnBank(boss, target, new Vector2(-side, 0f), final ? TideDamage.Blast : TideDamage.Volley, final);
            }
            if (t == 222)
                IsharmlaNetherBlade.SpawnBank(boss, target, Vector2.UnitY, final ? TideDamage.Surge : TideDamage.Shot, final);
            if (t is 45 or 222) IsharmlaPresentation.Cue(5, Muzzle);
            return;
        }
        if (rising)
        {
            if (t is 32 or 180 or 312)
            {
                int damage = final ? TideDamage.Volley : TideDamage.Spray;
                IsharmlaRisingAbyss.Spawn(boss, target, damage, final);
                IsharmlaPresentation.Cue(5, target);
            }
            return;
        }
        if (t is 69 or 208 or 353)
            IsharmlaWaterSlug.Spawn(this, Muzzle, target, final ? TideDamage.Blast : TideDamage.Shot);
        if (t is 34 or 189 or 306)
        {
            IsharmlaDepthCells.Spawn(boss, target, final ? TideDamage.Surge : TideDamage.Shot);
            IsharmlaPresentation.Cue(5, Muzzle);
        }
        if (t is 105 or 245)
        {
            int side = target.X < 1250f ? 1 : target.X > Main.maxTilesX * 16f - 1250f ? -1 :
                (t == 105 ? AttackSide : -AttackSide);
            for (int lane = -1; lane <= 1; lane++)
            {
                Vector2 mark = IsharmlaRules.BoundedAim(target + new Vector2(lane * 82f, lane * 165f));
                Vector2 origin = IsharmlaRules.BoundedAim(mark + new Vector2(side * (890f + MathF.Abs(lane) * 55f), lane * 48f));
                IsharmlaTorpedoFish.Spawn(boss, origin, mark, final ? TideDamage.Surge : TideDamage.Shot);
            }
            IsharmlaPresentation.Cue(2, Muzzle);
        }
    }
}

public sealed partial class Isharmla
{
    internal static bool IsUnholyCharge(int clock, int start) =>
        clock >= start - 10 && clock <= start + IsharmlaUnholyWave.ChargeTicks;

    private void UnholyScore(Player p, bool fierce)
    {
        const int First = 42, Second = 163;
        int lockAt = Cast < 140 ? First : Second;
        if (!IsUnholyCharge(Cast, lockAt))
        {
            int side = Cast < 140 ? PhraseSide : -PhraseSide;
            Hover(Intercept(p, 7) + new Vector2(side * 525f, -295f), .13f, 26f);
            return;
        }
        NPC.velocity = Cast >= lockAt ? Vector2.Zero : NPC.velocity * .69f;
        Gesture = IsharmlaRules.Smooth((Cast - lockAt) / (float)IsharmlaUnholyWave.ChargeTicks);
        if (Cast != lockAt) return;
        IsharmlaUnholyWave.Spawn(this, NPC.Center, Intercept(p, 9f), fierce ? TideDamage.Blast : TideDamage.Spray);
        IsharmlaPresentation.Cue(1, NPC.Center);
        if (Authority) NPC.netUpdate = true;
    }

    private void BottleScore(Player p, bool fierce)
    {
        int side = Cast < 137 ? PhraseSide : -PhraseSide;
        Hover(Intercept(p, 7) + new Vector2(side * 430f, -180f + MathF.Sin(Cast * .02f) * 150f), .12f, 24f);
        if (Cast is not (41 or 159)) return;
        Vector2 target = Intercept(p, 8f);
        IsharmlaRiptideBottle.SpawnVolley(this, NPC.Center, target, fierce ? TideDamage.Shot : TideDamage.Volley, fierce ? 6 : 5);
        IsharmlaPresentation.Cue(1, NPC.Center);
    }
}

