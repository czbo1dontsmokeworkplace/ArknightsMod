using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    // The path curves only before the lock. Contact always follows the straight tell.
    private void RunOrbit(Player player)
    {
        int t = Tick;
        float side = Hand;
        float tilt = (Variation % 3 - 1) * .36f;
        if (Attack == Move.CrescentDive)
        {
            if (t < 120)
            {
                float a = MathHelper.Pi * (.07f + .86f * Smooth(t / 120f));
                Glide(anchor + new Vector2(side * 412 * MathF.Cos(a), -68 - 268 * MathF.Sin(a)).RotatedBy(tilt), 21, .16f);
                if (t is 42 or 84)
                    Fan((anchor - NPC.Center).ToRotation(), 3, .34f, 5.3f, 38);
            }
            else RunDash(player, t - 120, player.Center + new Vector2(-side * 324, -235), 31, 44, 29, 26, 0);
        }
        else if (Attack == Move.Shuttle)
        {
            int step = t % 143;
            if (t < 286)
            {
                Vector2 offset = new Vector2(side * 358, -162).RotatedBy(tilt) * (t < 143 ? 1 : -1);
                RunDash(player, step, player.Center + offset, 37, 45, 26, 28, 0);
                if (step == 82)
                {
                    // The afterimage retraces the actual dash from the far end.
                    Vector2 end = NPC.Center + aim * ((26 - .84f) * 28);
                    Spawn(HazardKind.Echo, end, -aim * (704f / CrazelyseonHazard.EchoTravel), 52);
                }
            }
            else Glide(player.Center - new Vector2(0, 220), 12, .10f);
        }
        else
        {
            float a = tilt + side * (t * .026f - MathHelper.PiOver2);
            Vector2 orbit = new Vector2(352 * MathF.Cos(a), 222 * MathF.Sin(a));
            Glide(anchor + orbit, 17, .13f);
            if (t is 36 or 114 or 192)
            {
                Vector2 axis = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                for (int i = -1; i <= 1; i++)
                    Spawn(HazardKind.Echo, NPC.Center, axis.RotatedBy(i * .45f) * 23, 44 + 8 * Math.Abs(i));
            }
            ChargeGlow = .65f * Smooth((t % 78) / 38f) * Smooth((270 - t) / 35f);
        }
        FinishAt(CurrentScore.Length, player);
    }
}
