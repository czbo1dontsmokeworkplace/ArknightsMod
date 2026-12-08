using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Converts retired roster items without registering a replacement dossier type.</summary>
internal static class OperatorArchiveMigration
{
    internal static bool TryRestore(TagCompound serialized, out Item replacement)
    {
        replacement = null;
        TagCompound tag = serialized;
        // tML can wrap unloaded items when an old save has already been opened without the mod.
        for (int depth = 0; depth < 8
            && tag.GetString("mod") == "ModLoader" && tag.ContainsKey("data"); depth++)
            tag = tag.GetCompound("data");
        if (tag.GetString("mod") != "ArknightsMod") return false;
        int id = tag.GetString("name") switch
        {
            "OperatorDossier" => tag.GetCompound("data").GetInt("OperatorId"),
            "BagpipeRidePermit" => OperatorRideCatalog.Bagpipe,
            _ => 0
        };
        if (!OperatorCatalog.TryGet(id, out var profile))
            return false;

        replacement = new Item();
        replacement.SetDefaults(profile.WeaponType);
        replacement.favorited = tag.GetBool("fav") || serialized.GetBool("fav");
        return true;
    }

    internal static bool TryRestore(Item retired, out Item replacement)
    {
        replacement = null;
        if (retired?.ModItem is not UnloadedItem
            { ModName: "ArknightsMod", ItemName: "OperatorDossier" or "BagpipeRidePermit" } item)
            return false;
        var payload = new TagCompound();
        item.SaveData(payload);
        if (!TryRestore(payload, out replacement))
            return false;
        replacement.favorited |= retired.favorited;
        return true;
    }
}

public sealed class OperatorArchiveMigrationPlayer : ModPlayer
{
    private const int MountSlot = 3;

    public override void OnEnterWorld()
    {
        MigrateInventory();
        MigrateBank(Player.bank.item);
        MigrateBank(Player.bank2.item);
        MigrateBank(Player.bank3.item);
        MigrateBank(Player.bank4.item);
    }

    public override void PostUpdate()
    {
        // Also convert a dossier after it is moved out of an old world chest or traded.
        if (!Main.dedServ && Player.whoAmI == Main.myPlayer && Main.GameUpdateCount % 30u == 0u)
            MigrateInventory();
    }

    private void MigrateInventory()
    {
        for (int i = 0; i < 50; i++)
        {
            if (OperatorArchiveMigration.TryRestore(Player.inventory[i], out Item weapon))
            {
                Player.inventory[i] = weapon;
                Sync(PlayerItemSlotID.Inventory0 + i);
            }
        }

        if (!OperatorArchiveMigration.TryRestore(Player.miscEquips[MountSlot], out Item mount))
            return;
        if (mount.mountType < 0)
        {
            int free = System.Array.FindIndex(Player.inventory, 0, 50, item => item.IsAir);
            if (free < 0) return;
            Player.inventory[free] = mount;
            mount = new Item();
            Sync(PlayerItemSlotID.Inventory0 + free);
        }
        Player.miscEquips[MountSlot] = mount;
        Sync(PlayerItemSlotID.Misc0 + MountSlot);
    }

    private static void MigrateBank(Item[] bank)
    {
        for (int i = 0; i < bank.Length; i++)
            if (OperatorArchiveMigration.TryRestore(bank[i], out Item weapon))
                bank[i] = weapon;
    }

    private void Sync(int slot)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.SyncEquipment, number: Player.whoAmI, number2: slot);
    }
}
