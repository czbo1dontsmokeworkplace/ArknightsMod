using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.Items.Developer.BossProgress;

// Only encounters created by this tool are marked; carrying it never changes other Bosses.
internal sealed class CTRLBossAntiDespawnNPC : GlobalNPC
{
    public override bool InstancePerEntity => true;
    internal int Summoner = -1;
    public override void SetDefaults(NPC npc) => Summoner = -1;
    public override void OnSpawn(NPC npc, IEntitySource source)
    {
        if (source is EntitySource_Parent parent && parent.Entity is NPC owner &&
            owner.TryGetGlobalNPC(out CTRLBossAntiDespawnNPC state)) Summoner = state.Summoner;
    }
    internal bool ProtectionApplies(NPC npc) => npc.active && Summoner >= 0 && Summoner < Main.maxPlayers &&
        Main.player[Summoner].active && !Main.player[Summoner].dead &&
        Microsoft.Xna.Framework.Vector2.DistanceSquared(npc.Center, Main.player[Summoner].Center) < 10000f * 10000f;
    public override bool CheckActive(NPC npc) => !ProtectionApplies(npc);
    public override void PostAI(NPC npc)
    {
        // Native AI still owns phases, movement, retreat and death. Never reposition,
        // retarget, zero velocity, spoof daytime or rewrite damage reduction here.
        if (ProtectionApplies(npc) && npc.timeLeft < 1800) npc.timeLeft = 1800;
    }
    public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter writer)
    {
        bitWriter.WriteBit(Summoner >= 0);
        if (Summoner >= 0) writer.Write((byte)Summoner);
    }
    public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader reader)
    {
        Summoner = bitReader.ReadBit() ? reader.ReadByte() : -1;
        if (Summoner >= Main.maxPlayers) Summoner = -1;
    }
}
