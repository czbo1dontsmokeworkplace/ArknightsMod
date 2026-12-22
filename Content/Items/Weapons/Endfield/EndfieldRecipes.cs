using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield;

// Progress is gated by the ingredients. A finished weapon keeps its stats in any world.
internal static class EndfieldRecipes
{
    internal static void Register(ModItem weapon)
    {
        var recipe = Recipe.Create(weapon.Type);
        switch (weapon)
        {
            case Operators.RapidAscent:
                recipe.AddIngredient(ItemID.MeteoriteBar, 12).AddIngredient(ItemID.Sapphire, 4)
                    .AddIngredient(ItemID.Cloud, 20).AddTile(TileID.Anvils);
                break;
            case Operators.DeliveryGuaranteed:
                recipe.AddIngredient(ItemID.Book, 3).AddIngredient(ItemID.Bone, 32)
                    .AddIngredient(ItemID.Feather, 8).AddIngredient(ItemID.Amethyst, 5).AddTile(TileID.Bookcases);
                break;
            case Operators.SweetDeal:
                recipe.AddIngredient(ItemID.HallowedBar, 12).AddIngredient(ItemID.SoulofMight, 8)
                    .AddIngredient(ItemID.BottledHoney, 5).AddTile(TileID.MythrilAnvil);
                break;
            case Operators.GrandVision:
                recipe.AddIngredient(ItemID.ChlorophyteBar, 14).AddIngredient(ItemID.Ectoplasm, 8)
                    .AddIngredient(ItemID.Obsidian, 25).AddTile(TileID.MythrilAnvil);
                break;
            case Operators.SufferingsEnd:
                recipe.AddIngredient(ItemID.FragmentVortex, 16).AddIngredient(ItemID.BeetleHusk, 5)
                    .AddIngredient(ItemID.SoulofFlight, 15).AddTile(TileID.LunarCraftingStation);
                break;
            case Perlica.WildWanderer:
                recipe.AddRecipeGroup(RecipeGroupID.IronBar, 8)
                    .AddIngredient(ItemID.Topaz, 4).AddIngredient(ItemID.FallenStar, 3)
                    .AddIngredient(ItemID.Glass, 6).AddTile(TileID.Anvils);
                break;
            case Tangtang.BrigandsCalling:
                recipe.AddIngredient(ItemID.BeeWax, 12).AddIngredient(ItemID.Coral, 4)
                    .AddRecipeGroup(RecipeGroupID.IronBar, 10).AddTile(TileID.Anvils);
                break;
            case Arsenal.ForgeScathe:
                recipe.AddIngredient(ItemID.HellstoneBar, 16).AddIngredient(ItemID.Bone, 30)
                    .AddIngredient(ItemID.Ruby, 3).AddTile(TileID.Anvils);
                break;
            case Ardelia.StarryBeach:
                recipe.AddIngredient(ItemID.SoulofLight, 12).AddIngredient(ItemID.PixieDust, 20)
                    .AddIngredient(ItemID.Seashell, 3).AddIngredient(ItemID.Amethyst, 5)
                    .AddTile(TileID.MythrilAnvil);
                break;
            case Arsenal.Khravengger:
                recipe.AddIngredient(ItemID.ChlorophyteBar, 12).AddIngredient(ItemID.FrostCore)
                    .AddIngredient(ItemID.IceBlock, 40).AddTile(TileID.MythrilAnvil);
                break;
            case Yvonne.ArtsTyrant:
                recipe.AddIngredient(ItemID.ShroomiteBar, 12).AddIngredient(ItemID.Ectoplasm, 6)
                    .AddIngredient(ItemID.IceBlock, 30).AddTile(TileID.MythrilAnvil);
                break;
            case AzureThunder.AzureThunder:
                recipe.AddIngredient(ItemID.BeetleHusk, 6).AddIngredient(ItemID.SpectreBar, 12)
                    .AddIngredient(ItemID.SoulofLight, 15).AddTile(TileID.MythrilAnvil);
                break;
            default:
                throw new System.ArgumentException("Unknown Endfield weapon", nameof(weapon));
        }
        recipe.Register();
    }
}
