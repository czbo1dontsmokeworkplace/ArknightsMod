using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

// Keep the standalone companion mod's welcome key unchanged.
public sealed class PhantomNoticeTooltip : GlobalItem
{
    public override bool AppliesToEntity(Item entity, bool lateInstantiation) =>
        entity.ModItem is MoreAIPlayer.DevelopmentNotice;

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        void Line(string key) => tooltips.Add(new TooltipLine(Mod, key, OperatorTerminalPanel.Text(key))
        {
            OverrideColor = new Color(185, 224, 255)
        });
        if (!Main.keyState.IsKeyDown(Keys.LeftShift) && !Main.keyState.IsKeyDown(Keys.RightShift))
        {
            Line("PhantomHint");
            return;
        }
        Line("PhantomTeams");
        Line("PhantomRosterHint");
        Line("PhantomHealing");
    }
}
