using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    public override bool ModifyCollisionData(Rectangle victimHitbox, ref int immunityCooldownSlot,
        ref MultipliableFloat damageMultiplier, ref Rectangle npcHitbox)
    {
        npcHitbox = IsharmlaHumanShield.ContactHitbox(NPC.Center);
        // Only the original body can inflict contact damage. Damage and
        // cooldown slots are untouched; the NPC defaults remain the hurtbox.
        return false;
    }
}

internal static class IsharmlaHumanShield
{
    internal const int BodyWidth = 82, BodyHeight = 92;
    internal const int HurtWidth = 112, HurtHeight = 124;
    internal const float BubbleScale = 1.3f;

    internal static Rectangle ContactHitbox(Vector2 center) => Utils.CenteredRectangle(center, new Vector2(BodyWidth, BodyHeight));

    internal static void Draw(SpriteBatch batch, Isharmla human, Vector2 screen)
    {
        if (Main.dedServ || Main.gameMenu || !human.Initialized) return;
        float opacity = human.Stage == TideStage.Finale ? IsharmlaRules.FinaleOpacity(human.Timer, human.Transition) : 1f;
        if ((human.Stage is TideStage.Covenant or TideStage.LastTide) && human.Dragon is { } mount)
            opacity *= mount.Visibility;
        if (opacity < .006f) return;
        float time = (Main.GameUpdateCount % 1440) / 60f;
        // The player and boss share one texture and one wobble; only scale differs.
        TidalMembraneLayer.BuildMembrane(human.NPC.Center - screen, time, .88f * opacity, 0f, BubbleScale).Draw(batch);
    }
}
