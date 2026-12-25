using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    internal const int ConvergenceDuration = 312;
    internal const int ConvergenceWarning = 46;
    internal const int ConvergenceTravel = 69;
    internal const int ConvergenceKnotLifetime = 146;
    internal const float ConvergenceStartDistance = 1230f;
    internal const float ConvergenceStopDistance = 276f;

    private void RunConvergence(Player player)
    {
        int t = Tick;
        if (t == 0 && Authority)
        {
            // Freeze the two sweeps to the same arena snapshot. Keep warning and danger
            // out of world boundaries; do not chase the player after the tell starts.
            anchor = Vector2.Clamp(player.Center, new Vector2(ConvergenceStartDistance + 65f),
                new Vector2(Main.maxTilesX * 16f, Main.maxTilesY * 16f) - new Vector2(ConvergenceStartDistance + 65f));
            NPC.netUpdate = true;
        }
        if (t is 0 or 151)
        {
            bool vertical = t != 0;
            float angle = (vertical ? MathHelper.PiOver2 : 0) + (Variation - 1) * .66f;
            Vector2 axis = angle.ToRotationVector2();
            for (int side = -1; side <= 1; side += 2)
                Spawn(HazardKind.ConvergenceKnot, anchor + axis * (side * ConvergenceStartDistance),
                    Vector2.Zero, angle, side);
        }
        int local = t < 151 ? t : t - 151;
        if (local == 18)
            Play(SoundID.Item122 with { Volume = .60f, Pitch = -.18f }, anchor);
        if (local == ConvergenceWarning)
            Play(SoundID.Item109 with { Volume = .54f, Pitch = -.53f }, anchor);
        ChargeGlow = Smooth(local / (float)ConvergenceWarning) * Smooth((125 - local) / 45f);
        Glide(anchor + new Vector2(t < 151 ? 0f : -472f, -428f), 27f, .09f);
        FinishAt(ConvergenceDuration, player);
    }
}
