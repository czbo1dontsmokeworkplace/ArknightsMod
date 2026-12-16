using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.BigProgressBar;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

/// <summary>One shared bar; its health and icon refer to the same active fighter.</summary>
public sealed class IsharmlaBossBar : ModBossBar
{
    private int head = -1;

    public override Asset<Texture2D> GetIconTexture(ref Rectangle? iconFrame) =>
        head >= 0 && head < TextureAssets.NpcHeadBoss.Length ? TextureAssets.NpcHeadBoss[head] : null;

    public override bool? ModifyInfo(ref BigProgressBarInfo info, ref float life, ref float lifeMax,
        ref float shield, ref float shieldMax)
    {
        int index = info.npcIndexToAimAt;
        if ((uint)index >= Main.maxNPCs || !Main.npc[index].active)
            return false;

        NPC tracked = Main.npc[index];
        Isharmla boss = tracked.ModNPC switch
        {
            Isharmla conductor => conductor,
            IsharmlaDragon dragon => dragon.Boss,
            _ => null
        };
        if (boss is null)
            return false;

        // When both fight, hold the conductor as the stable default unless the
        // conductor is shielded and the dragon is currently the valid target.
        NPC dragonNpc = boss.Dragon?.NPC;
        bool focusDragon = boss.Stage is TideStage.Leviathan or TideStage.LastTide or TideStage.LastNet ||
            boss.Stage == TideStage.Covenant && boss.NPC.dontTakeDamage &&
            dragonNpc is { dontTakeDamage: false };
        NPC focus = focusDragon && dragonNpc is { active: true } ? dragonNpc : boss.NPC;
        info.npcIndexToAimAt = focus.whoAmI;
        head = focus.GetBossHeadTextureIndex();
        lifeMax = focus.lifeMax;
        life = MathHelper.Clamp(focus.life, 0f, lifeMax);
        shield = shieldMax = 0;
        return true;
    }
}
