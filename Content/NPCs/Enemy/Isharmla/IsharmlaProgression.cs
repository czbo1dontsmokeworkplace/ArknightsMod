using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

internal static class IsharmlaDurability
{
    internal const int DragonBaseLife = 192000;

    // Clear the vanilla four-part health totals even before counting the humanoid or armor.
    internal static int ScaleDragonLife(int alreadyScaled, float balance, float bossAdjustment)
    {
        int minimum = Main.masterMode ? 316000 : 242000;
        return Math.Max((int)(alreadyScaled * .78f * balance * bossAdjustment),
            (int)(minimum * Math.Max(1f, balance) * Math.Max(1f, bossAdjustment)));
    }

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

    public override void PostAddRecipes()
    {
        int blade = ModContent.ItemType<AbyssalSpine>();
        for (int i = 0; i < Recipe.numRecipes; i++)
        {
            Recipe recipe = Main.recipe[i];
            if (recipe.Mod == null && recipe.createItem.type == ItemID.Zenith && !recipe.HasIngredient(blade))
                recipe.AddIngredient(blade);
        }
    }

    // The final Pillar starts Moon Lord's existing timer. Keep that timer alive while
    // the ocean encounter is active so the intended order is playable on a fresh world.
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

