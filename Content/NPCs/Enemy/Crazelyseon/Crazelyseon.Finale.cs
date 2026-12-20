using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    internal const int FinaleLength = 420;
    internal const int FinaleTravel = 62;
    internal const int FinaleTail = 20;
    internal const float FinaleOuterRadius = 620f;
    internal const float FinaleInnerRadius = 148f;
    private const int FinaleLead = 36;

    private void RunFinaleCollapse()
    {
        NPC.damage = 0;
        NPC.life = 1;
        NPC.Center = anchor;
        NPC.velocity = Vector2.Zero;
        ChargeGlow = Smooth(Tick / 34f) * Smooth((FinaleLength - Tick) / 34f);

        int waveTick = Tick - 48;
        if (waveTick >= 0 && waveTick % 79 == 0 && waveTick / 79 < 4)
        {
            int wave = waveTick / 79;
            Play(SoundID.Item122 with { Volume = .62f, Pitch = -.54f + wave * .08f }, anchor);
            if (Authority)
            {
                const int spokes = 18;
                int skip = (Cycle % 9 + 2 + (Hand > 0 ? wave * 2 : 18 - wave * 2)) % spokes;
                for (int i = 0; i < spokes; i++)
                {
                    int rel = (i - skip + spokes) % spokes;
                    // Two opposite, three-spoke gaps. The rays never reach the central refuge.
                    if (rel < 3 || rel is >= 9 and < 12) continue;
                    Vector2 radial = (MathHelper.TwoPi * i / spokes + Hand * wave * .16f).ToRotationVector2();
                    Spawn(HazardKind.FinaleInfall, anchor + radial * FinaleOuterRadius, -radial,
                        FinaleLead + (i % 2) * 5);
                }
            }
        }

        if (!Main.dedServ)
        {
            // Terraria players own their movement. Apply on the local player only instead
            // of two applications from both the server NPC and the client NPC.
            Player player = Main.LocalPlayer;
            Vector2 toward = anchor - player.Center;
            float distance = toward.Length();
            if (player.active && !player.dead && !player.ghost && distance is > 160f and < 850f)
            {
                Vector2 axis = toward / distance;
                float strength = .22f * Smooth((distance - 160f) / 94f) * Smooth((850f - distance) / 220f) * ChargeGlow;
                float inward = Vector2.Dot(player.velocity, axis);
                if (inward < 1.8f) player.velocity += axis * MathF.Min(strength, 1.8f - inward);
            }
            CrazelyseonVisuals.EmitFinaleInfall(anchor, Tick, ChargeGlow);
        }

        if (Tick == FinaleLength - 24)
            Play(SoundID.NPCDeath14 with { Pitch = -.65f, Volume = .85f }, anchor);
        if (Tick < FinaleLength || !Authority) return;
        NPC.dontTakeDamage = false;
        NPC.life = 0;
        NPC.checkDead();
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }
}
