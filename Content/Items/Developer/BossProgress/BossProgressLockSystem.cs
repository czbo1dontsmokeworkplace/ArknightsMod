using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Ark = ArknightsMod.ArknightsMod;

namespace ArknightsMod.Content.Items.Developer.BossProgress;

internal enum BossAction : byte { Toggle, Lock, Bulk, Summon }
internal static class Bulk { internal const int All = -1, Invert = -2; }

internal sealed class BossProgressLockSystem : ModSystem
{
    private const string SaveKey = "LockedBossProgress";
    private static readonly HashSet<string> Locked = new();

    internal static bool IsLocked(BossEntry entry) => Locked.Contains(entry.Key);
    public override void ClearWorld() => Locked.Clear();
    public override void SaveWorldData(TagCompound tag)
    {
        if (Locked.Count > 0) tag[SaveKey] = Locked.ToList();
    }

    public override void LoadWorldData(TagCompound tag)
    {
        Locked.Clear();
        foreach (string key in tag.GetList<string>(SaveKey))
            if (BossRegistry.Progress.Exists(e => e.Key == key)) Locked.Add(key);
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write((ushort)Locked.Count);
        foreach (string key in Locked) writer.Write(key);
    }

    public override void NetReceive(BinaryReader reader)
    {
        Locked.Clear();
        int count = reader.ReadUInt16();
        for (int i = 0; i < count; i++) Locked.Add(reader.ReadString());
    }

    private static void Set(BossEntry entry, bool value)
    {
        entry.Write(value);
        if (entry.Key is "downedMechBoss1" or "downedMechBoss2" or "downedMechBoss3")
            NPC.downedMechBossAny = NPC.downedMechBoss1 || NPC.downedMechBoss2 || NPC.downedMechBoss3;
    }

    public override void PreUpdateWorld() => EnforceLocks();
    public override void PostUpdateNPCs() => EnforceLocks();
    public override void PostUpdateEverything() => EnforceLocks();

    private static void EnforceLocks()
    {
        if (Locked.Count == 0 || Main.netMode == NetmodeID.MultiplayerClient) return;
        bool changed = false;
        foreach (var entry in BossRegistry.Progress)
        {
            if (!IsLocked(entry) || !entry.Read()) continue;
            Set(entry, false);
            changed = true;
        }
        if (changed) Sync();
    }

    private static void Sync()
    {
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }

    internal static void Request(BossAction action, int index)
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            Apply(Main.LocalPlayer, action, index);
            return;
        }
        if (Main.netMode != NetmodeID.MultiplayerClient) return;
        ModPacket packet = ModContent.GetInstance<Ark>().GetPacket();
        packet.Write((short)Ark.ArkMessageID.BossProgress);
        packet.Write((byte)action);
        packet.Write((short)index);
        packet.Send();
    }

    internal static void HandleRequest(BinaryReader reader, int sender)
    {
        if (Main.netMode != NetmodeID.Server || (uint)sender >= Main.maxPlayers ||
            reader.BaseStream.Length - reader.BaseStream.Position < 3) return;
        Apply(Main.player[sender], (BossAction)reader.ReadByte(), reader.ReadInt16());
    }

    private static bool Included(BossEntry e, int group) =>
        !IsLocked(e) && (group is Bulk.All or Bulk.Invert || e.Group == group);

    internal static bool Complete(int group)
    {
        bool any = false;
        foreach (var entry in BossRegistry.Progress)
        {
            if (!Included(entry, group)) continue;
            if (!entry.Read()) return false;
            any = true;
        }
        return any;
    }

    private static void Apply(Player player, BossAction action, int index)
    {
        if (!BossSummonRequestSystem.CanRequest(player)) return;
        if (action == BossAction.Summon)
        {
            BossSummonRequestSystem.ReceiveRequest(player, index);
            return;
        }
        if (action == BossAction.Bulk)
        {
            if (index < Bulk.Invert || index >= BossRegistry.Entries.Count) return;
            int group = index;
            bool target = !Complete(group);
            bool changed = false;
            foreach (var e in BossRegistry.Progress)
            {
                if (!Included(e, group)) continue;
                bool value = group == Bulk.Invert ? !e.Read() : target;
                if (value == e.Read()) continue;
                Set(e, value);
                changed = true;
            }
            if (changed) Sync();
            return;
        }
        if ((uint)index >= BossRegistry.Entries.Count) return;
        var entry = BossRegistry.Entries[index];
        if (!entry.Editable) return;
        if (action == BossAction.Lock)
        {
            if (Locked.Add(entry.Key)) Set(entry, false);
            else Locked.Remove(entry.Key);
        }
        else if (action == BossAction.Toggle && !IsLocked(entry))
            Set(entry, !entry.Read());
        else return;
        Sync();
    }
}
