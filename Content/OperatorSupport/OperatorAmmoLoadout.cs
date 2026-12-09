using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons.Sniper.Wisadel;
using ArknightsMod.Content.Items.Weapons.Sniper.Typhon;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Real, finite ammunition held in one character-owned slot per operator.</summary>
public sealed class OperatorAmmoLoadout : ModPlayer
{
    private const string SaveKey = "operatorAmmoLoadout";
    private readonly Dictionary<int, Item> slots = new();

    private static int Family(int id) =>
        OperatorCatalog.TryGet(id, out var profile) &&
        ContentSamples.ItemsByType.TryGetValue(profile.WeaponType, out Item weapon) &&
        // W and Typhon use fixed projectile patterns independently of the selected ammo.
        weapon.ModItem is not (WisadelCannon or TyphonBow) ? weapon.useAmmo : 0;

    private static bool Matches(Item item, int family) =>
        family > 0 && item is { IsAir: false, consumable: true } && item.ammo == family;

    public static bool CanConfigure(int id) => Family(id) > 0;

    public static Item Stored(Player owner, int id) =>
        owner != null && owner.TryGetModPlayer(out OperatorAmmoLoadout loadout) &&
        loadout.slots.TryGetValue(id, out Item stack) && !stack.IsAir ? stack.Clone() : new Item();

    public static bool TryExchange(Player owner, int id, ref Item cursor)
    {
        if (owner == null || !owner.TryGetModPlayer(out OperatorAmmoLoadout loadout)) return false;
        cursor ??= new Item();
        loadout.slots.TryGetValue(id, out Item stored);
        if (cursor.IsAir)
        {
            if (stored == null || stored.IsAir) return false;
            cursor = stored;
            loadout.slots.Remove(id);
            return true;
        }
        if (!Matches(cursor, Family(id))) return false;
        if (stored is { IsAir: false } && stored.type == cursor.type && stored.prefix == cursor.prefix)
        {
            if (!ItemLoader.TryStackItems(stored, cursor, out int transferred) || transferred == 0) return false;
            if (cursor.stack <= 0) cursor = new Item();
            return true;
        }
        loadout.slots[id] = cursor;
        cursor = stored ?? new Item();
        return true;
    }

    // Expose this actual stack only while the isolated weapon performs native item/projectile
    // updates. Vanilla and custom holdouts then run the same PickAmmo/consume hooks as the owner.
    internal static Item ForNativeUse(Player owner, int id, Item weapon)
    {
        if (weapon.useAmmo <= 0 || weapon.ModItem is WisadelCannon or TyphonBow || owner == null ||
            !owner.TryGetModPlayer(out OperatorAmmoLoadout loadout) ||
            !loadout.slots.TryGetValue(id, out Item stored)) return null;
        return Matches(stored, weapon.useAmmo) ? stored : null;
    }

    internal static bool UseSelectedArrow(Player fighter, int ammo) =>
        ammo > 0 && ammo != ItemID.WoodenArrow && OperatorWeaponRuntime.IsSurrogate(fighter);

    // Some named skills must spawn their own shot to keep their piercing/target rules. In a
    // surrogate's native firing scope they spend free basic arrows, not the owner's loadout.
    internal static Item PreferSignatureArrow(Player fighter)
    {
        if (!OperatorWeaponRuntime.IsSurrogate(fighter) ||
            fighter.inventory[55].type != ItemID.WoodenArrow ||
            !UseSelectedArrow(fighter, fighter.inventory[54].type)) return null;
        Item previous = fighter.inventory[54];
        fighter.inventory[54] = fighter.inventory[55];
        return previous;
    }
    public override void SaveData(TagCompound tag)
    {
        var saved = new List<TagCompound>();
        foreach (var (id, stack) in slots)
            if (!stack.IsAir) saved.Add(new TagCompound { ["id"] = id, ["ammo"] = ItemIO.Save(stack) });
        if (saved.Count != 0) tag[SaveKey] = saved;
    }

    public override void LoadData(TagCompound tag)
    {
        slots.Clear();
        foreach (TagCompound entry in tag.GetList<TagCompound>(SaveKey))
        {
            int id = entry.GetInt("id");
            Item stack = ItemIO.Load(entry.GetCompound("ammo"));
            // Preserve unloaded mod items so an owner can retrieve them or reload their mod.
            if (id > 0 && !stack.IsAir) slots[id] = stack;
        }
    }
}

