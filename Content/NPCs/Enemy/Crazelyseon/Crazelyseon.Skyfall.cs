using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    internal const int SkyfallWarning = 48;
    internal const int SkyfallTravel = 53;
    private const int SkyfallFade = 22;
    private const int SkyfallWavePeriod = 132;
    private const int SkyfallWaves = 3;
    internal const int SkyfallKnotLifetime = SkyfallWarning + SkyfallTravel + SkyfallFade;
    internal const int SkyfallDuration = SkyfallWavePeriod * SkyfallWaves;
    internal const float SkyfallHeight = 912f;
    internal const float SkyfallDistance = 1740f;
    private const float SkyfallLaneSpacing = 222f;

    private void RunSkyfall(Player player)
    {
        int wave = Tick / SkyfallWavePeriod;
        int local = Tick % SkyfallWavePeriod;
        if (wave < SkyfallWaves)
        {
            if (local == 0 && Authority)
            {
                // Keep the route fixed from tell to impact, including near world edges.
                if (wave == 0)
                {
                    Vector2 edge = new(5f * SkyfallLaneSpacing + 80f, SkyfallHeight + 80f);
                    anchor = Vector2.Clamp(player.Center, edge,
                        new Vector2(Main.maxTilesX * 16f, Main.maxTilesY * 16f) - edge);
                    NPC.netUpdate = true;
                }
                // Eleven lanes with a two-lane opening that steps across the middle.
                int gap = 3 + ((Variation, wave) switch
                {
                    (0, 0) or (1, 1) or (2, 2) => 1,
                    (0, 1) or (1, 2) or (2, 0) => 2,
                    (1, 0) => 3, _ => 0
                });
                for (int lane = 0; lane < 11; lane++)
                {
                    if (lane == gap || lane == gap + 1)
                        continue;
                    float offset = (lane - 5) * (SkyfallLaneSpacing - 14 * Variation);
                    Spawn(HazardKind.SkyfallKnot, anchor + new Vector2(offset, -SkyfallHeight), Vector2.Zero, offset);
                }
            }
            if (local == 8)
                Play(SoundID.Item122 with { Volume = .54f, Pitch = -.43f }, anchor);
            if (local == SkyfallWarning)
                Play(SoundID.Item109 with { Volume = .68f, Pitch = -.45f }, anchor);
            ChargeGlow = Smooth(local / (float)SkyfallWarning)
                * Smooth((SkyfallWarning + SkyfallTravel - local) / 38f);
        }
        Glide(anchor + new Vector2(wave % 2 == 0 ? -365f : 365f, -445f), 24f, .085f);
        FinishAt(SkyfallDuration, player);
    }
}
