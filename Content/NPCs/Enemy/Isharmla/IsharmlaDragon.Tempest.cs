using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    private void TempestAssault(Isharmla boss, Player player, bool final)
    {
        int t = LocalTimer;
        // Broad orbit only: the arena is the threat here, not another simultaneous body dash.
        float angle = -.6f + AttackSide * t * .009f;
        Navigate(Aim + new Vector2(MathF.Cos(angle) * 1240, MathF.Sin(angle) * 760), 22, .032f);
        if (t is 20 or 222) IsharmlaPresentation.Cue(5, Muzzle);
        if (!Authority) return;

        // Lock each phrase independently; no movement of an announced column. Clamp the
        // *formation* rather than individual lanes, so shoreline columns never stack.
        Vector2 at = player.Center;
        at.X = MathHelper.Clamp(at.X, 970, Main.maxTilesX * 16 - 970);
        at.Y = MathHelper.Clamp(at.Y, 930, Main.maxTilesY * 16 - 930);
        int damage = final ? TideDamage.Surge : TideDamage.Shot;
        if (t == 14)
            boss.SpawnShot(TideShot.StormVeil, at, Vector2.UnitY, 0, 1, 680, 1120, 407, AttackSide);
        if (t is 44 or 90)
        {
            float shift = t == 44 ? 0 : AttackSide * 180;
            for (int i = -1; i <= 1; i++)
                boss.SpawnShot(TideShot.StormBolt, at + new Vector2(i * 385 + shift, -880),
                    Vector2.UnitY, damage, final ? 38 : 43, 1630, 26, 28, 11 + i * 37 + t);
        }
        if (t is 117 or 238)
        {
            Vector2 mark = IsharmlaRules.BoundedAim(player.Center + Vector2.Clamp(player.velocity * 9f, new(-118f), new(118f)));
            IsharmlaDepthCells.Spawn(boss, mark, final ? TideDamage.Surge : TideDamage.Shot);
        }
        if (t == 140)
        {
            for (int i = -1; i <= 1; i += 2)
                boss.SpawnShot(TideShot.SeaFunnel, at + new Vector2(i * 440, 540),
                    -Vector2.UnitY, damage, 49, final ? 1030 : 920, 116, 98, i);
        }
        if (t is 254 or 312 or 370)
        {
            int gap = t == 312 ? AttackSide : 0;
            for (int i = -2; i <= 2; i++)
            {
                if (i == gap) continue;
                boss.SpawnShot(TideShot.SurgeColumn, at + new Vector2(i * 280, 690), -Vector2.UnitY,
                    damage, final ? 44 : 49, final ? 1510 : 1380, 116, 62, i + 2);
            }
        }
    }
}
