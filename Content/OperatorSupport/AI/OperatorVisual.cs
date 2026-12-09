using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

internal static class OperatorVisual
{
    internal static Player Create(Mod mod, OperatorProfile profile)
    {
        // Equip the same native pieces a player wears. This invokes the existing head/body/leg
        // renderer and accessory layers (e.g. Exusiai's halo) at exactly the normal player scale.
        Player doll = new()
        {
            whoAmI = Main.maxPlayers,
            Male = profile.Male,
            hair = 0,
            skinColor = new Color(246, 207, 179),
            hairColor = new Color(40, 34, 40),
            eyeColor = new Color(123, 83, 77),
            shirtColor = new Color(76, 81, 93),
            pantsColor = new Color(69, 76, 86),
            shoeColor = new Color(51, 45, 48)
        };
        if (profile.HeadItemName is { } headName && mod.TryFind<ModItem>(headName, out var h)) doll.armor[10] = new Item(h.Type);
        if (profile.BodyItemName is { } bodyName && mod.TryFind<ModItem>(bodyName, out var b)) doll.armor[11] = new Item(b.Type);
        if (profile.LegsItemName is { } legsName && mod.TryFind<ModItem>(legsName, out var l)) doll.armor[12] = new Item(l.Type);
        if (profile.WeaponType > 0) doll.inventory[0] = new Item(profile.WeaponType);
        doll.ResetEffects();
        doll.ResetVisibleAccessories();
        doll.DisplayDollUpdate();
        doll.UpdateDyes();
        return doll;
    }
}
