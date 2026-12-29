using System.IO;
using ArknightsMod.Content.NPCs.Enemy.Crazelyseon;
using ArknightsMod.Content.NPCs.Enemy.Isharmla;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Systems;

// Only the server chooses a sky. WorldData carries both the vanilla clock and
// this mode, including to a client joining in the middle of a transformation.
public sealed class EncounterClock : ModSystem
{
    private enum Sky : byte { Natural, Midnight, Noon }
    private Sky current;
    private bool skipForcedDawn;

    // Keep daily commissions and natural growth from counting a jump to
    // noon as dawn, including on the first unlocked tick after the fight.
    internal static bool CalendarDay => Main.dayTime && ModContent.GetInstance<EncounterClock>() is not { skipForcedDawn: true };
    internal static bool CalendarBloodMoon => Main.bloodMoon;

    public override void ClearWorld()
    {
        current = Sky.Natural;
        skipForcedDawn = false;
    }

    public override void OnWorldUnload() => ClearWorld();

    private static Sky ActiveSky()
    {
        // Ignore rejected spawns. Keep the clock through the final attack and
        // the short retargeting grace period. Midnight wins if both are alive.
        Sky sky = Sky.Natural;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.ModNPC is Crazelyseon { Ready: true }) return Sky.Midnight;
            if (npc.ModNPC is Isharmla { Initialized: true }) sky = Sky.Noon;
        }
        return sky;
    }

    public override void PreUpdateTime()
    {
        Sky next = Main.netMode == NetmodeID.MultiplayerClient ? current : ActiveSky();
        bool changed = current != next;
        if (changed)
        {
            // Release from the last pinned instant. The world save also keeps
            // that clock if the boss disappears because the world is closed.
            if (next == Sky.Natural) Pin();
            if (next == Sky.Noon)
            {
                skipForcedDawn = !Main.dayTime;
                Main.bloodMoon = false;
                if (Main.pumpkinMoon || Main.snowMoon) Main.stopMoonEvent();
            }
            if (next == Sky.Midnight) Main.eclipse = false;
            current = next;
        }
        Pin();
        if (!Main.dayTime) skipForcedDawn = false;
        if (changed && Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }

    private void Pin()
    {
        if (current == Sky.Natural) return;
        Main.dayTime = current == Sky.Noon;
        Main.time = (Main.dayTime ? Main.dayLength : Main.nightLength) * .5;
    }

    public override void ModifyTimeRate(ref double timeRate, ref double tileUpdateRate, ref double eventUpdateRate)
    {
        // Leave tiles, events, NPCs, skill timers and player controls running.
        if (current != Sky.Natural) timeRate = 0;
    }

    public override void PostUpdateTime() => Pin();

    public override void NetSend(BinaryWriter writer) => writer.Write((byte)current);
    public override void NetReceive(BinaryReader reader)
    {
        current = (Sky)reader.ReadByte();
        Pin();
    }
}
