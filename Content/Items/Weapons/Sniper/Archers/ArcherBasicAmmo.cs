using Terraria.ID;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Archers;

internal static class ArcherBasicAmmo
{
    // Compare the selected item rather than its projectile: a modded specialty arrow can share the wooden arrow art.
    internal static bool Converts(int ammoItemId) => ammoItemId == ItemID.WoodenArrow || ammoItemId == ItemID.EndlessQuiver;
}
