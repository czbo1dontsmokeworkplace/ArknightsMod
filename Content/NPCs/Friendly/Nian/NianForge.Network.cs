using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Ark = ArknightsMod.ArknightsMod;

namespace ArknightsMod.Content.NPCs.Friendly;

public sealed partial class NianForge
{
    internal enum Outcome : byte { Invalid, Poor, Done }
    private readonly record struct Order(int Id, int Smith, int Slot, int Type, int Prefix, ForgeKind Before, ForgeKind After);
    private static Order pending;
    private static Item target;
    private static int serial;
    internal static bool Waiting => target != null;
    internal static void CancelPending() => target = null;

    private static ModPacket Packet()
    {
        ModPacket packet = ModContent.GetInstance<Ark>().GetPacket();
        packet.Write((short)Ark.ArkMessageID.NianForge);
        return packet;
    }

    internal static void Submit(Player player, NPC smith, ForgeKind choice)
    {
        Item item = player.HeldItem;
        if (Waiting || !item.TryGetGlobalItem(out ForgeImprint imprint)) return;
        Order order = new(++serial, smith.whoAmI, player.selectedItem, item.type, item.prefix, imprint.Mode, choice);
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            Notify(item, order, Commit(player, order));
            return;
        }
        if (Main.netMode != NetmodeID.MultiplayerClient) return;
        target = item;
        pending = order;
        ModPacket packet = Packet();
        packet.Write(order.Id);
        packet.Write((byte)order.Smith);
        packet.Write((byte)order.Slot);
        packet.Write(order.Type);
        packet.Write(order.Prefix);
        packet.Write((byte)order.Before);
        packet.Write((byte)order.After);
        packet.Send();
    }

    internal static void Receive(BinaryReader reader, int sender)
    {
        long remaining = reader.BaseStream.Length - reader.BaseStream.Position;
        if (Main.netMode == NetmodeID.Server)
        {
            if ((uint)sender >= Main.maxPlayers || remaining < 16) return;
            var order = new Order(reader.ReadInt32(), reader.ReadByte(), reader.ReadByte(),
                reader.ReadInt32(), reader.ReadInt32(), (ForgeKind)reader.ReadByte(), (ForgeKind)reader.ReadByte());
            Player owner = Main.player[sender];
            if (!owner.active) return;
            var rhythm = owner.GetModPlayer<ForgeRhythm>();
            if (rhythm.LastOrder == order.Id) return;
            rhythm.LastOrder = order.Id;
            Outcome result = Commit(owner, order);
            ModPacket response = Packet();
            response.Write(order.Id);
            response.Write((byte)result);
            response.Send(sender);
            if (result == Outcome.Done)
                NetMessage.SendData(MessageID.SyncEquipment, -1, sender, null, sender, order.Slot);
            return;
        }

        if (Main.netMode != NetmodeID.MultiplayerClient || remaining < 5 || !Waiting ||
            reader.ReadInt32() != pending.Id) return;
        Outcome outcome = (Outcome)reader.ReadByte();
        Item item = target;
        target = null;
        // The owner keeps the local inventory and private banks. Only mirror a confirmed
        // purchase once, on the exact item that was selected when the order was sent.
        if (outcome == Outcome.Done)
        {
            Player player = Main.LocalPlayer;
            if (!Matches(item, pending) || !player.BuyItem(Price))
                outcome = Outcome.Invalid;
            else
            {
                item.GetGlobalItem<ForgeImprint>().Mode = pending.After;
                int slot = Array.IndexOf(player.inventory, item);
                if (slot >= 0) NetMessage.SendData(MessageID.SyncEquipment, number: player.whoAmI, number2: slot);
            }
        }
        Notify(item, pending, outcome);
    }

    private static bool Matches(Item item, Order order) =>
        item.type == order.Type && item.prefix == order.Prefix && Eligible(item) &&
        item.TryGetGlobalItem(out ForgeImprint imprint) && imprint.Mode == order.Before;

    private static Outcome Commit(Player player, Order order)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !NPC.downedPlantBoss ||
            !player.active || player.dead || player.ghost || (uint)order.Smith >= Main.maxNPCs ||
            (uint)order.Slot >= 58 || player.selectedItem != order.Slot ||
            order.Before == order.After || order.After > ForgeKind.SmallWonders)
            return Outcome.Invalid;
        NPC smith = Main.npc[order.Smith];
        Item held = player.inventory[order.Slot];
        if (!smith.active || smith.ModNPC is not NianForge ||
            Vector2.DistanceSquared(player.Center, smith.Center) > 192f * 192f ||
            !ReferenceEquals(player.HeldItem, held) || !Matches(held, order) ||
            (order.After != ForgeKind.None && !Supports(held, order.After))) return Outcome.Invalid;
        if (!player.BuyItem(Price)) return Outcome.Poor;
        held.GetGlobalItem<ForgeImprint>().Mode = order.After;
        if (order.After != ForgeKind.None)
            RedForgeFlare.Spawn(smith.GetSource_FromAI(), smith.Center, -Vector2.UnitY, player.whoAmI,
                (int)order.After + 1, smith: true);
        return Outcome.Done;
    }

    private static void Notify(Item item, Order order, Outcome outcome)
    {
        if (outcome != Outcome.Done)
        {
            Main.NewText(Say(outcome == Outcome.Poor ? "Poor" : "InvalidOrder"), Color.Salmon);
            return;
        }
        bool remove = order.After == ForgeKind.None;
        if (remove) SoundEngine.PlaySound(SoundID.Item37, Main.LocalPlayer.Center);
        NianForgePanel.Applied(item, order.After);
        Main.NewText(Say(remove ? "Removed" : "Applied", item.Name,
            Say((remove ? order.Before : order.After) + "Name")), new Color(255, 165, 119));
    }
}
