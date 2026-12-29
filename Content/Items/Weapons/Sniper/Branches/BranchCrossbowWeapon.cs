using ArknightsMod.Content.Projectiles.Sniper.Crossbows;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Localization;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Branches;

public abstract class BranchCrossbowWeapon : CrossbowWeaponBase
{
    protected abstract int PlaceholderItem { get; }
    protected abstract int Rarity { get; }
    public override string Texture => "Terraria/Images/Item_" + PlaceholderItem;
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;
    public override string GetSkillActivateKeyHint() => string.IsNullOrEmpty(ArknightsKeybinds.SkillActivateKeyDisplay)
        ? Language.GetTextValue("Mods.ArknightsMod.ChargedArsenal.Unbound")
        : Language.GetTextValue("Mods.ArknightsMod.ChargedArsenal.SkillKey", ArknightsKeybinds.SkillActivateKeyDisplay);
    public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips)
    {
        base.ModifyTooltips(tooltips);
        if (Kind != CrossbowKind.Provence)
            tooltips.Add(new TooltipLine(Mod, "BranchPlaceholder", Language.GetTextValue("Mods.ArknightsMod.ChargedArsenal.Placeholder")));
    }
    public override void SetDefaults()
    {
        Item.width = 58; Item.height = 30; Item.DamageType = Terraria.ModLoader.DamageClass.Ranged;
        Item.knockBack = CrossbowBallistics.IsPiercing(Kind) ? 6 : 3;
        Item.shootSpeed = 20; Item.rare = Rarity; Item.value = Item.sellPrice(gold: 4);
        SetCrossbowDefaults();
    }
}
