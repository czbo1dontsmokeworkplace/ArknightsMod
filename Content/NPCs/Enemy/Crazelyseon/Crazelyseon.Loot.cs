using ArknightsMod.Content.Items.BossArsenal.Crazelyseon;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    public override void ModifyNPCLoot(NPCLoot loot)
    {
        var classic = new LeadingConditionRule(new Conditions.NotExpert());
        classic.OnSuccess(ItemDropRule.OneFromOptions(1, CrazelyseonLoot.WeaponTypes()));
        classic.OnSuccess(CrazelyseonLoot.Gnawing());
        loot.Add(classic);
        loot.Add(ItemDropRule.BossBag(ModContent.ItemType<CrazelyseonRewardBag>()));
    }
}