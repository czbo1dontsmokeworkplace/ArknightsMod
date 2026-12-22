// To resume, restore MoreAIPlayer@2.2.2 in build.txt, uncomment the csproj
// references and enable the file-local define below. tML builds also use this file.
// #define ARK_PHANTOM_LINK
using Terraria;
#if ARK_PHANTOM_LINK
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MoreAIPlayer.API;
using Terraria.ModLoader;
#endif

namespace ArknightsMod.Content.OperatorSupport;

// All external types stay behind this compilation boundary, even with an older
// standalone companion mod installed. Saved medic policies remain untouched.
internal static class PhantomLink
{
#if ARK_PHANTOM_LINK
    internal static bool Enabled => true;
    internal static bool IsFriendlyCompanion(Player owner, Player patient) => CompanionApi.IsFriendlyCompanion(owner, patient);
    internal static bool IsReservedSlot(int slot) => CompanionApi.IsReservedSlot(slot);
    internal static void MarkExternalActor(Player actor) => CompanionApi.MarkExternalActor(actor);
    internal static void CommitExternalHeal(Player patient) => CompanionApi.CommitExternalHeal(patient);
    internal static bool OpenRoster(Player owner) => CompanionApi.OpenRoster(owner);
#else
    internal static bool Enabled => false;
    internal static bool IsFriendlyCompanion(Player owner, Player patient) => false;
    internal static bool IsReservedSlot(int slot) => false;
    internal static void MarkExternalActor(Player actor) { }
    internal static void CommitExternalHeal(Player patient) { }
    internal static bool OpenRoster(Player owner) => false;
#endif
}

#if ARK_PHANTOM_LINK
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
#endif
