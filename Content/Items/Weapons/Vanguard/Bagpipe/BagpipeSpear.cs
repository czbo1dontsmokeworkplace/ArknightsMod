using System.Collections.Generic;
using ArknightsMod.Content.OperatorSupport;
using Terraria.Localization;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Vanguard.WildMane;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Items.Weapons.Vanguard.Bagpipe;

// Same registered identity and original art; old stab projectiles are no longer fired.
public class BagpipeSpear : VanguardSpearWeapon
{
    public override VanguardSpearKind Kind => VanguardSpearKind.Bagpipe;
    protected override int Rarity => ItemRarityID.Yellow;
    protected override int[] EliteDamage => [118, 139, 160];
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.mountType = OperatorRideCatalog.MountType(OperatorRideCatalog.Bagpipe);
    }

    // Quick Mount tests the actual mounted-slot item; weapon use keeps its ordinary spear checks.
    public override bool CanUseItem(Player player) =>
        ReferenceEquals(Item, player.miscEquips[3]) ? !player.dead && !player.noItems : base.CanUseItem(player);

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        base.ModifyTooltips(tooltips);
        tooltips.Add(new TooltipLine(Mod, "BagpipeAsMount",
            Language.GetTextValue("Mods.ArknightsMod.Items.BagpipeSpear.MountTooltip")));
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<global::ArknightsMod.Content.Items.Material.PolymerizationPreparation>()
        .AddIngredient<global::ArknightsMod.Content.Items.Material.OrirockConcentration>(2)
        .AddIngredient(ItemID.JoustingLance)
        .AddTile(TileID.MythrilAnvil).Register();
}
