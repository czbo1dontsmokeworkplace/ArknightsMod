using ArknightsMod.Content.Items.Weapons.Sniper.Adnachiel;
using ArknightsMod.Content.Items.Weapons.Sniper.Branches;
using ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;
using ArknightsMod.Content.Items.Weapons.Sniper.Kroos;
using ArknightsMod.Content.Items.Weapons.Sniper.KroosAlter;
using ArknightsMod.Content.Items.Weapons.Sniper.Meteor;
using ArknightsMod.Content.Items.Weapons.Sniper.Pozemka;
using ArknightsMod.Content.Items.Weapons.Sniper.Rangers;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Sniper;

/// <summary>
/// Only changes precursor weapons. Station, materials, ammo, conditions and other mods' recipes are left intact.
/// </summary>
public sealed class SniperProgressionRecipes : ModSystem
{
    public override void PostAddRecipes()
    {
        int ranger = ModContent.ItemType<RangersBow>();
        int adnachiel = ModContent.ItemType<AdnachielCrossbow>();
        int kroos = ModContent.ItemType<KroosCrossbow>();
        int alter = ModContent.ItemType<KroosAlterCrossbow>();
        int blue = ModContent.ItemType<BluePoisonCrossbow>();
        int grey = ModContent.ItemType<GreyThroatCrossbow>();
        int provence = ModContent.ItemType<ProvenceCrossbow>();
        int exusiai = ModContent.ItemType<ExusiaiVector>();
        int pozemka = ModContent.ItemType<PozemkaCrossbow>();
        int meteor = ModContent.ItemType<MeteorBow>();
        var grouped = RecipeGroup.recipeGroupIDs.TryGetValue(OperatorWeaponRecipeGroups.AnyVanillaWoodenBow, out int woodGroup);
        Recipe meteorBranch = null;

        var end = Recipe.numRecipes;
        for (int i = 0; i < end; i++)
        {
            Recipe recipe = Main.recipe[i];
            if (recipe is null || recipe.Disabled || recipe.Mod != Mod)
                continue;

            int result = recipe.createItem.type;
            if (result == adnachiel && grouped && recipe.HasRecipeGroup(woodGroup))
            {
                // Ranger is the Work Bench starting bow; the Factory+gold tier and original catalysts remain.
                // Remove the specific wooden bow group and its iconic ingredient together.
                RecipeGroup group = RecipeGroup.recipeGroups[woodGroup];
                int icon = group.IconicItemId;
                if (ReplaceWeapon(recipe, icon, ranger))
                    recipe.RemoveRecipeGroup(woodGroup);
            }
            else if (result == exusiai && recipe.HasIngredient(ItemID.Uzi) && !recipe.HasIngredient(grey))
            {
                // Chlorophyte remains the binding stage. Keep Uzi, stock ammunition and all Factory parts.
                recipe.AddIngredient(grey);
            }
            else if (result == pozemka)
                ReplaceWeapon(recipe, blue, provence);
            else if (result == alter && recipe.HasIngredient(meteor))
                meteorBranch = recipe; // Already present; do not add a duplicate.
            else if (result == alter && recipe.HasIngredient(kroos) && meteorBranch == null)
            {
                // Optional pre-Hardmode bridge from the straight bow line into the shared fork.
                // Clone the existing recipe to preserve its exact Hardmode gate and material quantities.
                Recipe copy = recipe.Clone();
                if (ReplaceWeapon(copy, kroos, meteor))
                    meteorBranch = copy;
            }
        }
        if (meteorBranch != null && meteorBranch.RecipeIndex < 0)
            meteorBranch.Register();
    }

    private static bool ReplaceWeapon(Recipe recipe, int from, int to)
    {
        if (!recipe.TryGetIngredient(from, out Item ingredient) || recipe.HasIngredient(to))
            return false;
        int amount = ingredient.stack;
        recipe.RemoveIngredient(ingredient);
        recipe.AddIngredient(to, amount);
        return true;
    }
}
