using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Hostile projectile spawn values. Terraria applies x2 / x4 / x6 on hit.
// Child shots inherit their parent's damage. Zero is reserved for visual telegraphs.
internal static class TideDamage
{
    internal const int Spray = 48, Volley = 54, Shot = 60, Blast = 65, Surge = 70;
    internal const int FinalBreath = 100;
}

internal static class IsharmlaDurability
{
    // Only the first 20% of the singer is fought separately. From LastTide
    // she follows the dragon's HP. Normal direct HP budget: 20,000 + 220,000. The longer survival act is timed separately.
    internal const int HumanBaseLife = 100_000;
    internal const int DragonBaseLife = 220_000;

    internal static int ScaleLife(int alreadyScaled, float balance, float bossAdjustment) =>
        (int)(alreadyScaled * .8f * balance * bossAdjustment);

    internal static float DamageTaken(float speed, int segmentOrder)
    {
        float swimming = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((speed - 9f) / 26f, 0f, 1f));
        // Head: 3–13% reduction. The easiest-to-hit flank: 25–45%. Narrow tail: 17–33%.
        if (segmentOrder < 0) return .97f - .10f * swimming;
        float tail = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((segmentOrder - 9f) / 9f, 0f, 1f));
        return MathHelper.Lerp(.75f, .83f, tail) - MathHelper.Lerp(.20f, .16f, tail) * swimming;
    }
}

public sealed class IsharmlaProgression : ModSystem
{
    private int heldMoonLordCountdown;

    // On repeat Lunar Events, avoid spawning another Moon Lord during this fight.
    // Never create a timer, cancel an invasion, or pause another boss already alive.
    public override void PreUpdateNPCs()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (NPC.MoonLordCountdown <= 0 || IsharmlaWorld.ActiveBoss() == null)
        {
            heldMoonLordCountdown = 0;
            return;
        }
        if (heldMoonLordCountdown == 0)
            heldMoonLordCountdown = Math.Max(NPC.MoonLordCountdown, 900);
        NPC.MoonLordCountdown = Math.Max(NPC.MoonLordCountdown, heldMoonLordCountdown);
    }

    public override void OnWorldUnload() => heldMoonLordCountdown = 0;
}

