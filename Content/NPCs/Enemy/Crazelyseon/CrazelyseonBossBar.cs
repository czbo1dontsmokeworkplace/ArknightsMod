using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.BigProgressBar;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

// Supply the missing icon and health data, leaving the actual bar to Terraria.
public sealed class CrazelyseonBossBar : ModBossBar
{
    public override Asset<Texture2D> GetIconTexture(ref Rectangle? iconFrame) =>
        TextureAssets.Npc[ModContent.NPCType<Crazelyseon>()];

    public override bool? ModifyInfo(ref BigProgressBarInfo info, ref float life, ref float lifeMax,
        ref float shield, ref float shieldMax)
    {
        if (!Main.npc.IndexInRange(info.npcIndexToAimAt)) return false;
        NPC npc = Main.npc[info.npcIndexToAimAt];
        if (!npc.active || npc.ModNPC is not Crazelyseon) return false;
        life = npc.life;
        lifeMax = npc.lifeMax;
        return true;
    }

    public override bool PreDraw(SpriteBatch spriteBatch, NPC npc, ref BossBarDrawParams drawParams)
    {
        drawParams.IconScale = 42f / drawParams.IconTexture.Height;
        return true;
    }
}
