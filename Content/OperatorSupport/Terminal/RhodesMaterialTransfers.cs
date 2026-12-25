using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class RhodesMaterialWarehouse
{
    // Reserve capacity for the entire batch, including multiple stacks of the
    // same material. Checking ItemSpace per item would count the same slot twice
    // and would also include the warehouse's own auto-pickup hook.
    internal int OverflowStacks()
    {
        var pack = new Item[50];
        for (int i = 0; i < pack.Length; i++)
            if (!Player.inventory[i].IsAir) pack[i] = Player.inventory[i].Clone();
        int overflow = 0;
        foreach (var source in Items)
        {
            int left = source.stack;
            foreach (Item target in pack)
            {
                if (target == null || target.type != source.type || target.stack >= target.maxStack ||
                    !ItemLoader.CanStack(target, source)) continue;
                int amount = Math.Min(left, target.maxStack - target.stack);
                target.stack += amount;
                left -= amount;
                if (left == 0) break;
            }
            if (left == 0) continue;
            int slot = Array.IndexOf(pack, null);
            if (slot < 0) { overflow++; continue; }
            pack[slot] = source.Clone();
            pack[slot].stack = left;
        }
        return overflow;
    }

    internal bool ExportAll(bool allowDrop, out int dropped)
    {
        dropped = 0;
        if (!allowDrop && OverflowStacks() > 0) return false;
        foreach (var stored in Items.ToArray())
        {
            Withdraw(stored, false);
            // Even if a third party inventory hook rejected the transfer,
            // only a second, explicit click can ever spawn a world item.
            if (!allowDrop || stored.IsAir || !DropRemainder(stored)) continue;
            stored.TurnToAir();
            dropped++;
        }
        FinishTransfer();
        return true;
    }

    private bool DropRemainder(Item stored)
    {
        // Avoid the vanilla overflow path which replaces an existing world drop.
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            int i = 0;
            while (i < Main.maxItems && (Main.item[i].active || Main.timeItemSlotCannotBeReusedFor[i] != 0)) i++;
            if (i == Main.maxItems) return false;
        }
        Item drop = stored.Clone();
        drop.noGrabDelay = 100;
        drop.GetGlobalItem<RhodesMaterialPickup>().Exported = true;
        int index = Item.NewItem(Player.GetSource_Misc("RhodesMaterialExport"), Player.Hitbox, drop);
        // Clients stage new items at Main.maxItems until the server assigns a world slot.
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            if (Main.item[index] == null || !Main.item[index].active || Main.item[index].type != stored.type)
                return false;
            NetMessage.SendData(MessageID.SyncItem, number: index);
            return true;
        }
        return (uint)index < Main.maxItems && Main.item[index].active;
    }

    internal int TransferNearby()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return RequestQuickStack();
        var nearby = new List<(Chest chest, float distance)>();
        for (int i = 0; i < Main.maxChests; i++)
        {
            Chest chest = Main.chest[i];
            if (chest == null) continue;
            float distance = Vector2.DistanceSquared(Player.Center, new Vector2(chest.x * 16 + 16, chest.y * 16 + 16));
            if (distance >= 600 * 600 || Chest.UsingChest(i) != -1 || Chest.IsLocked(chest.x, chest.y)) continue;
            nearby.Add((chest, distance));
        }
        if (nearby.Count == 0) return 0;
        nearby.Sort((a, b) => a.distance.CompareTo(b.distance));
        int moved = 0;
        foreach (var source in Items.ToArray())
        {
            int before = source.stack;
            Chest matching = null, available = null;
            foreach (var (chest, _) in nearby)
            {
                bool same = false, space = false;
                foreach (var target in chest.item)
                {
                    if (target.IsAir) { space = true; continue; }
                    if (target.type != source.type) continue;
                    same = true;
                    if (target.stack < target.maxStack) ItemLoader.TryStackItems(target, source, out _);
                    if (source.IsAir) break;
                }
                if (source.IsAir) break;
                if (space) available ??= chest;
                if (space && same) matching ??= chest;
            }
            // Prefer the player's existing sorting even when an empty chest is closer.
            if (!source.IsAir && (matching ?? available) is Chest destination)
            {
                int slot = Array.FindIndex(destination.item, item => item.IsAir);
                if (slot >= 0)
                {
                    destination.item[slot] = source.Clone();
                    source.TurnToAir();
                }
            }
            if (source.IsAir || source.stack < before) moved++;
        }
        if (moved > 0) FinishTransfer();
        return moved;
    }

    // Remote chest contents aren't authoritative on a client. Use only free
    // backpack slots and vanilla's per-slot server request. Unmatched stacks
    // return to those slots. Never quick-stack the player's other items.
    private int RequestQuickStack()
    {
        if (Player.IsStackingItems()) return 0;
        int slot = 10, requested = 0;
        foreach (Item stored in Items.ToArray())
        {
            while (slot < 50 && !Player.inventory[slot].IsAir) slot++;
            if (slot == 50) break;
            Player.inventory[slot] = stored.Clone();
            stored.TurnToAir();
            NetMessage.SendData(MessageID.SyncEquipment, number: Player.whoAmI,
                number2: PlayerItemSlotID.Inventory0 + slot, number3: Player.inventory[slot].prefix);
            NetMessage.SendData(MessageID.QuickStackChests, number: PlayerItemSlotID.Inventory0 + slot);
            Player.inventoryChestStack[slot++] = true;
            requested++;
        }
        if (requested > 0) FinishTransfer();
        return requested;
    }

    private void FinishTransfer()
    {
        items.RemoveAll(item => item.IsAir);
        recipeDirty = true;
        RhodesMagicStorageBridge.StockChanged();
    }
}
