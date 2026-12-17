using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons;

internal static class RocketPropellant
{
    internal static bool Accepts(Item ammo) => ammo.type > ItemID.None && ammo.type < ItemID.Count && ammo.ammo == AmmoID.Rocket;
}

public sealed class RocketPropellantRecipes : ModSystem
{
    public override void AddRecipes()
    {
        Recipe.Create(ItemID.RocketI, 100)
            .AddIngredient(ItemID.ExplosivePowder)
            .AddRecipeGroup(RecipeGroupID.IronBar)
            .AddIngredient(ItemID.Grenade, 5)
            .AddTile(TileID.Anvils)
            .AddCondition(Condition.Hardmode)
            .Register();
    }
}
