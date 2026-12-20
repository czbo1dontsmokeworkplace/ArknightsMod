using ArknightsMod.Content.Items.Material;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.OperatorSupport;

public abstract class SingleFunctionTerminal : OperatorDispatcher
{
    internal abstract override TerminalPage? DedicatedPage { get; }
    protected abstract int Component { get; }
    protected abstract int Quantity { get; }

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: 50);
    }

    public override void AddRecipes()
    {
        var recipe = CreateRecipe().AddIngredient<CarbonBrick>()
            .AddRecipeGroup(RecipeGroupID.IronBar, 2)
            .AddIngredient(Component, Quantity).AddTile(TileID.Anvils);
        // Shimmer would destroy a loaded squad's weapons.
        if (Supports(TerminalPage.Squad)) recipe.DisableDecraft();
        recipe.Register();
    }
}

public sealed class SquadTerminal : SingleFunctionTerminal
{
    internal override TerminalPage? DedicatedPage => TerminalPage.Squad;
    public override string Texture => $"Terraria/Images/Item_{ItemID.Radar}";
    protected override int Component => ItemID.FallenStar;
    protected override int Quantity => 1;
}

public sealed class MaterialTerminal : SingleFunctionTerminal
{
    internal override TerminalPage? DedicatedPage => TerminalPage.Materials;
    public override string Texture => $"Terraria/Images/Item_{ItemID.TallyCounter}";
    protected override int Component => ItemID.Chest;
    protected override int Quantity => 1;
}

public sealed class LandshipTerminal : SingleFunctionTerminal
{
    internal override TerminalPage? DedicatedPage => TerminalPage.Ship;
    public override string Texture => $"Terraria/Images/Item_{ItemID.GPS}";
    protected override int Component => ItemID.RecallPotion;
    protected override int Quantity => 2;
}

public sealed class ContractTerminal : SingleFunctionTerminal
{
    internal override TerminalPage? DedicatedPage => TerminalPage.Contract;
    public override string Texture => $"Terraria/Images/Item_{ItemID.LifeformAnalyzer}";
    protected override int Component => ItemID.Lens;
    protected override int Quantity => 2;
}
