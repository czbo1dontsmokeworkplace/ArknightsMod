using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;

internal static class DuoNet
{
    internal enum Action : byte { Hit, Dust, Execute }
    internal static void Apply(int player, Faust boss, Action action, int amount = 0, int direction = 0)
    {
        if (!DuoEncounter.Authority || !DuoEncounter.Alive(Main.player[player])) return;
        if (Main.netMode == NetmodeID.Server)
        {
            ModPacket packet = boss.Mod.GetPacket();
            packet.Write((short)global::ArknightsMod.ArknightsMod.ArkMessageID.FaustAndMephisto);
            packet.Write((byte)action); packet.Write((short)boss.NPC.whoAmI); packet.Write((int)boss.NPC.ai[3]);
            packet.Write((short)amount); packet.Write((sbyte)direction); packet.Send(player);
        }
        else Local(Main.player[player], boss.NPC.whoAmI, action, amount, direction);
    }
    internal static void Receive(BinaryReader reader)
    {
        // This message is server -> one owning client only. Client requests never mutate combat.
        if (Main.netMode != NetmodeID.MultiplayerClient) return;
        Action action = (Action)reader.ReadByte(); int slot = reader.ReadInt16(), token = reader.ReadInt32();
        int amount = reader.ReadInt16(), direction = reader.ReadSByte();
        if (DuoEncounter.Owner(slot + 1, token) == null || !DuoEncounter.Alive(Main.LocalPlayer)) return;
        Local(Main.LocalPlayer, slot, action, amount, direction);
    }
    private static void Local(Player player, int boss, Action action, int amount, int direction)
    {
        if (action == Action.Dust)
        {
            player.AddBuff(ModContent.BuffType<OriginiumDust>(), DuoRules.DustDuration);
            player.GetModPlayer<DuoPlayer>().DustTicks = DuoRules.DustDuration;
            DuoVisuals.Puff(player.Center, Color.LightGray);
        }
        else if (action == Action.Hit && amount > 0)
            player.Hurt(PlayerDeathReason.ByNPC(boss), amount, direction, cooldownCounter: ImmunityCooldownID.Bosses);
    }
}
public sealed class OriginiumDust : ModBuff
{
    public override string LocalizationCategory => "FaustAndMephisto.Buffs";
    public override string Texture => "Terraria/Images/Buff_20";
    public override void SetStaticDefaults() { Main.debuff[Type] = true; Main.pvpBuff[Type] = false; BuffID.Sets.LongerExpertDebuff[Type] = false; }
}
public sealed class DuoPlayer : ModPlayer
{
    internal int DustTicks, OutsideTicks;
    internal bool Watching;
    private int encounterToken, lifeStealCooldown;
    public override void OnEnterWorld() => ResetEncounter();
    private void ResetEncounter() { DustTicks = OutsideTicks = encounterToken = 0; Watching = false; }
    public override void UpdateDead() => ResetEncounter();
    public override void PostUpdate()
    {
        if (lifeStealCooldown > 0) lifeStealCooldown--;
        if (Player.whoAmI == Main.myPlayer && DustTicks > 0)
        {
            // Separate duration keeps gameplay and tooltip ticks in sync
            // even when the UI buff expires earlier in the last frame.
            if (--DustTicks % DuoRules.DustInterval == 0)
            {
                Player.statLife -= DuoRules.DustDamage;
                CombatText.NewText(Player.Hitbox, Color.LightGray, DuoRules.DustDamage, dot: true);
                if (Player.statLife <= 0)
                    Player.KillMe(PlayerDeathReason.ByCustomReason(NetworkText.FromKey("Mods.ArknightsMod.FaustAndMephisto.DustDeath", Player.name)), DuoRules.DustDamage, 0);
                else if (Main.netMode == NetmodeID.MultiplayerClient) NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, Player.whoAmI);
            }
        }
        if (!DuoEncounter.Alive(Player)) { ResetEncounter(); return; }
        Faust boss = null;
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.ModNPC is Faust f && (npc.ai[3] == encounterToken || Player.Distance(f.Arena) < DuoRules.EscapeRadius))
            { boss = f; break; }
        if (boss == null) { OutsideTicks = encounterToken = 0; Watching = false; return; }
        if (encounterToken != (int)boss.NPC.ai[3]) { encounterToken = (int)boss.NPC.ai[3]; OutsideTicks = 0; }
        float distance = Player.Distance(boss.Arena);
        OutsideTicks = distance > DuoRules.EscapeRadius ? Math.Min(DuoRules.EscapeGrace, OutsideTicks + 1) : 0;
        Watching = distance > DuoRules.WarningRadius;
        if (Watching && OutsideTicks == 1 && Player.whoAmI == Main.myPlayer)
            Main.NewText(Language.GetTextValue("Mods.ArknightsMod.FaustAndMephisto.Leaving"), new Color(225, 168, 119));
       
        
    }
    internal void StealLife(NPC target, int damage)
    {
        if (Player.whoAmI != Main.myPlayer || Player.dead || lifeStealCooldown > 0 || Player.moonLeech || Player.lifeSteal < 1 ||
            target.friendly || target.type == NPCID.TargetDummy || target.lifeMax <= 5 || target.SpawnedFromStatue || damage <= 0) return;
        int heal = Math.Min(2, Math.Min((int)Player.lifeSteal, Player.statLifeMax2 - Player.statLife));
        if (heal <= 0) return;
        lifeStealCooldown = 30; Player.lifeSteal -= heal; Player.Heal(heal);
        if (Main.netMode == NetmodeID.MultiplayerClient) NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, Player.whoAmI);
    }
}
public sealed class DuoScreenSystem : ModSystem
{
    public override void PostDrawInterface(SpriteBatch spriteBatch)
    {
        if (Main.gameMenu || Main.LocalPlayer.dead) return;
        DuoPlayer state = Main.LocalPlayer.GetModPlayer<DuoPlayer>();
        if (!state.Watching) return;
        Vector2 position = Vector2.Transform(Main.LocalPlayer.Top - Main.screenPosition - new Vector2(0, 34),
            Main.GameViewMatrix.TransformationMatrix) / Main.UIScale;
        Color amber = new(228, 175, 108);
        DuoVisuals.GlowAt(spriteBatch, position, amber, .55f + state.OutsideTicks / 600f, 29f);
    }
}
