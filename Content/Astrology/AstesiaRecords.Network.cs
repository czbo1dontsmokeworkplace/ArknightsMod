using System.IO;
using ArknightsMod.Content.NPCs.Friendly;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Astrology;

public sealed partial class AstesiaRecords
{
    internal static bool NearAstesia(Player player, int index) =>
        Main.hardMode && player.active && !player.dead && !player.ghost && (uint)index < Main.maxNPCs
        && Main.npc[index] is { active: true, ModNPC: Astesia } npc && player.DistanceSQ(npc.Center) <= 200f * 200f;

    internal const byte Open = 0, Buy = 1, Refund = 2;
    internal static void Request(int index, byte op, byte value = 0)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            var packet = ModContent.GetInstance<global::ArknightsMod.ArknightsMod>().GetPacket();
            packet.Write((short)global::ArknightsMod.ArknightsMod.ArkMessageID.AstesiaChart);
            packet.Write((short)index); packet.Write(op); packet.Write(value); packet.Send();
        }
        else if (Main.netMode == NetmodeID.SinglePlayer) Apply(Main.LocalPlayer, index, op, value);
    }

    private static void Apply(Player player, int index, byte op, byte value)
    {
        if (Main.dayTime || !NearAstesia(player, index) || op > Refund) return;
        var observer = player.GetModPlayer<AstesiaObserver>();
        observer.Observe();
        bool changed = op switch
        {
            Buy => observer.Progress.Buy(value),
            Refund => observer.Progress.Refund(value),
            _ => false
        };
        if (Main.netMode == NetmodeID.Server)
        {
            ModContent.GetInstance<AstesiaRecords>().Set(player, observer.Progress);
            Send(player, index, changed ? op : Open, changed ? -1 : player.whoAmI);
        }
        else
        {
            observer.CommitLocal();
            if (changed) AstesiaChart.Accepted();
        }
    }

    internal static void Send(Player owner, int index, byte fx, int toWho = -1)
    {
        if (Main.netMode != NetmodeID.Server) return;
        var p = owner.GetModPlayer<AstesiaObserver>().Progress;
        var packet = ModContent.GetInstance<global::ArknightsMod.ArknightsMod>().GetPacket();
        packet.Write((short)global::ArknightsMod.ArknightsMod.ArkMessageID.AstesiaChart);
        packet.Write((short)index); packet.Write(fx); packet.Write((byte)owner.whoAmI);
        packet.Write(p.Vanilla); packet.Write(p.LegacyFloor); packet.Write(p.Nodes); packet.Send(toWho);
    }

    internal static void Receive(BinaryReader reader, int who)
    {
        if (Main.netMode == NetmodeID.Server)
        {
            if ((uint)who >= Main.maxPlayers || reader.BaseStream.Length - reader.BaseStream.Position < 4) return;
            short index = reader.ReadInt16(); byte op = reader.ReadByte(); byte value = reader.ReadByte();
            Apply(Main.player[who], index, op, value);
        }
        else if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            if (reader.BaseStream.Length - reader.BaseStream.Position < 17) return;
            short index = reader.ReadInt16(); byte fx = reader.ReadByte(); int owner = reader.ReadByte();
            if (owner >= Main.maxPlayers) return;
            var observer = Main.player[owner].GetModPlayer<AstesiaObserver>();
            observer.Progress = StarProgress.Read(reader.ReadUInt32(), reader.ReadByte(), reader.ReadUInt64());
            observer.Synced = true;
            if (owner == Main.myPlayer && fx is Buy or Refund && AstesiaChart.OpenIndex == index) AstesiaChart.Accepted();
        }
    }
}
