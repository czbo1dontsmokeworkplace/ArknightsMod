using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

public sealed class OperatorMapHeads : ModSystem
{
    public override void Load()
    {
        if (!Main.dedServ) On_Main.DrawNPCHeadFriendly += DrawHead;
    }

    public override void Unload()
    {
        if (!Main.dedServ) On_Main.DrawNPCHeadFriendly -= DrawHead;
    }

    private static void DrawHead(On_Main.orig_DrawNPCHeadFriendly orig, Entity entity, byte alpha,
        float scale, SpriteEffects effects, int townHeadId, float x, float y)
    {
        // These portraits face right in the source PNG. Their town sheets face left.
        // Follow the rendered sprite even when walking direction differs from pathfinding.
        if (entity is NPC npc && npc.ModNPC is ExusiaiAmmoVendor or Astesia or HibiscusPharmacist or NianForge or Rope)
        {
            int facing = npc.spriteDirection == 0 ? npc.direction : npc.spriteDirection;
            effects &= ~SpriteEffects.FlipHorizontally;
            if (facing < 0) effects |= SpriteEffects.FlipHorizontally;
        }
        orig(entity, alpha, scale, effects, townHeadId, x, y);
    }
}
