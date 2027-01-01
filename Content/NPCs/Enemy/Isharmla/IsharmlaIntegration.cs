using System;
using System.Collections.Generic;
using System.IO;
using ArknightsMod.Content.Items.BossSummon;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class IsharmlaWorld : ModSystem
{
    internal const float Progression = 20.05f;
    private const string VictoryKey = "IsharmlaDowned", RetryKey = "IsharmlaFinaleRetry";
    // Keep the public field for add-ons compiled against previous builds.
    public static bool Downed;
    private static bool retryFinale;
    internal static bool RetryFinale => !Downed && retryFinale;
    private static Isharmla watchedFinale;

    public override void ClearWorld()
    {
        Downed = retryFinale = false;
        watchedFinale = null;
        ShoreFrenzy.Source = null;
    }
    public override void OnWorldUnload() => ClearWorld();
    public override void SaveWorldData(TagCompound tag)
    {
        if (Downed) tag[VictoryKey] = true;
        else if (RetryFinale) tag[RetryKey] = true;
    }
    public override void LoadWorldData(TagCompound tag)
    {
        Downed = tag.GetBool(VictoryKey);
        retryFinale = !Downed && tag.GetBool(RetryKey);
    }
    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(Downed);
        writer.Write(RetryFinale);
    }
    public override void NetReceive(BinaryReader reader)
    {
        Downed = reader.ReadBoolean();
        retryFinale = reader.ReadBoolean() && !Downed;
    }

    // Only a player's actual death can arm the checkpoint. A summon, an
    // interrupted attempt and a world reload all leave an existing retry intact.
    internal static void RecordFinaleDeath(Player player)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Downed || RetryFinale || !player.dead ||
            (uint)player.whoAmI >= Main.maxPlayers || Main.player[player.whoAmI] != player ||
            IsharmlaFinale.For(player, includeDead: true) is not { FinaleActorsPresent: true }) return;
        retryFinale = true;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }
    internal static void MarkDowned()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Downed) return;
        retryFinale = false;
        Downed = true;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }

    // A server tool can set active=false without any kill/despawn callback.
    // Replicate the slot's current occupant without changing world progress.
    internal static void WatchFinale(Isharmla boss)
    {
        if (Main.netMode == NetmodeID.Server) watchedFinale = boss;
    }
    public override void PostUpdateNPCs()
    {
        if (watchedFinale == null || Main.netMode != NetmodeID.Server) return;
        int slot = watchedFinale.NPC.whoAmI;
        if (Main.npc[slot].active && Main.npc[slot].ModNPC == watchedFinale) return;
        watchedFinale = null;
        NetMessage.SendData(MessageID.SyncNPC, number: slot);
    }
    internal static void Deactivate(NPC npc)
    {
        if (npc.ModNPC == watchedFinale) watchedFinale = null;
        npc.active = false; npc.netUpdate = true;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: npc.whoAmI);
    }
    public override void PostSetupContent()
    {
        if (!ModLoader.TryGetMod("BossChecklist", out Mod checklist)) return;
        checklist.Call("LogBoss", Mod, "Isharmla", Progression, (Func<bool>)(() => Downed),
            new List<int> { ModContent.NPCType<Isharmla>(), ModContent.NPCType<IsharmlaDragon>() },
            new Dictionary<string, object> {
                ["displayName"] = Language.GetText("Mods.ArknightsMod.NPCs.Isharmla.BossChecklistIntegration.EntryName"),
                ["spawnItems"] = new List<int> { ModContent.ItemType<DeepBlueMemory>() },
                ["spawnInfo"] = Language.GetText("Mods.ArknightsMod.IsharmlaText.SpawnInfo") });
    }
    internal static Isharmla ActiveBoss()
    {
        int i = NPC.FindFirstNPC(ModContent.NPCType<Isharmla>());
        return i >= 0 ? Main.npc[i].ModNPC as Isharmla : null;
    }
}

public sealed partial class IsharmlaPlayer : ModPlayer
{
    public bool HeartEquipped, HeartVisual;
    internal bool SlipstreamEquipped, SlipstreamVisual;
    public float Shake;
    private int flightNoticeEncounter = -1;
    public override void ResetEffects() => HeartEquipped = HeartVisual = SlipstreamEquipped = SlipstreamVisual = false;
    public override void UpdateDead() { ClearMembrane(); Shake = 0; }
    public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
        => IsharmlaWorld.RecordFinaleDeath(Player);
    public override void PostUpdateEquips()
    {
        if (HeartEquipped)
        {
            Player.statLifeMax2 += 60;
            Player.GetDamage(DamageClass.Generic) += .06f;
        }
    }
    internal static bool CanSlipstream(Player player) => !player.dead && !player.mount.Active &&
        !player.CCed && !player.tongued && player.grapCount == 0 && !player.merman;

    public override void PostUpdateMiscEffects()
    {
        if (SlipstreamEquipped && CanSlipstream(Player))
            Player.jumpSpeedBoost += 1.9f;
    }

    public override void PostUpdateRunSpeeds()
    {
        if (!Player.dead && !Player.ghost && IsharmlaWorld.ActiveBoss() is { Initialized: true } boss)
        {
            // Refill flight only. Leave extra jumps, wing stats and movement bonuses alone.
            Player.RefreshMovementAbilities(false);
            if (Player.mount.Active && Player.mount.CanFly())
                Player.mount.ResetFlightTime(Player.velocity.X);
            if (!Main.dedServ && Player.whoAmI == Main.myPlayer && flightNoticeEncounter != boss.Encounter)
            {
                flightNoticeEncounter = boss.Encounter;
                CombatText.NewText(Player.Hitbox, new Color(100, 255, 220),
                    Language.GetTextValue("Mods.ArknightsMod.IsharmlaText.UnlimitedFlight"));
            }
        }
        if (!SlipstreamEquipped || !CanSlipstream(Player)) return;
        // Refill only the actual wings, immediately before the vanilla wing-movement check.
        // Do not use the Brooch flag: it also refills rockets and adds its own acceleration.
        if (Player.wingsLogic > 0 && Player.wingTimeMax > 0)
            Player.wingTime = Player.wingTimeMax;
        if (Player.wet) return;
        Player.maxRunSpeed *= 1.30f;
        Player.accRunSpeed *= 1.30f;
        Player.runAcceleration *= 1.45f;
        Player.runSlowdown *= 1.28f;
        if (!Player.slowFall && !Player.controlJump)
        {
            Player.maxFallSpeed *= 1.45f;
            if (Player.velocity.Y * Player.gravDir > 0)
                Player.gravity *= 1.26f;
        }
    }

    public override void PostUpdate() => UpdateMembrane();

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (Membrane) modifiers.ModifyHurtInfo += ApplyMembraneReduction;
    }
    public override void PostHurt(Player.HurtInfo info)
    {
        if (HeartEquipped && !info.PvP && info.Damage > 0) membraneQuiet = 0;
    }
    public static void SuppressFlight(Player player)
    {
        // Do not touch jump state, jump boosts, gravity, grappling or player position.
        player.wingTime = 0; player.wingTimeMax = 0; player.wingsLogic = 0;
        player.rocketTime = 0; player.rocketTimeMax = 0; player.rocketBoots = 0;
        player.empressBrooch = false; player.carpet = false;
        if (player.mount.Active && (player.mount.CanFly() || player.mount.CanHover())) player.mount.Dismount(player);
    }
    public override void ModifyScreenPosition()
    {
        // Sample once so the splash impact cannot stack with the arrival peak.
        float strength = Math.Max(Shake, Main.gamePaused || Player.dead ? 0f : IsharmlaScreen.ArrivalShake);
        if (strength <= .01f) return;
        Main.screenPosition += Main.rand.NextVector2Circular(strength, strength);
        Shake *= .85f;
    }
}

public sealed class TidalMembraneLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.BackAcc);
    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
    {
        var tide = drawInfo.drawPlayer.GetModPlayer<IsharmlaPlayer>();
        return !Main.dedServ && (tide.HeartVisual && (tide.Membrane || tide.MembraneFlash > 0) || tide.SlipstreamVisual);
    }
    internal static Vector2 MembraneScale(float wobble, float hit, float multiplier) =>
        new Vector2((1.14f + wobble * .015f) * (1 + hit * .15f),
                    (1.24f - wobble * .019f) * (1 + hit * .12f)) * multiplier;

    internal static DrawData BuildMembrane(Vector2 center, float time, float opacity, float hit, float multiplier)
    {
        Texture2D bubble = IsharmlaVisuals.Art("MembraneBubble");
        float wobble = MathF.Sin(time * 4.2f);
        return new DrawData(bubble, center, null, Color.White * opacity,
            wobble * .10f, bubble.Size() * .5f, MembraneScale(wobble, hit, multiplier), SpriteEffects.None, 0);
    }

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        var player = drawInfo.drawPlayer;
        if (player.dead || drawInfo.shadow != 0) return;
        var tide = player.GetModPlayer<IsharmlaPlayer>();
        Vector2 center = player.MountedCenter - Main.screenPosition + new Vector2(0, player.gfxOffY);
        float time = (Main.GameUpdateCount % 1440) / 60f;
        if (tide.HeartVisual && (tide.Membrane || tide.MembraneFlash > 0))
        {
            Texture2D bubble = IsharmlaVisuals.Art("MembraneBubble");
            float hit = IsharmlaRules.Smooth(tide.MembraneFlash / 16f);
            float opacity = tide.Membrane ? MathHelper.Lerp(.52f, .88f, tide.MembraneFill) : hit * .62f;
            float wobble = MathF.Sin(time * 4.2f);
            Vector2 radius = MembraneScale(wobble, hit, 1f);
            drawInfo.DrawDataCache.Add(BuildMembrane(center, time, opacity, hit, 1f));
            if (hit > .01f)
                drawInfo.DrawDataCache.Add(new DrawData(bubble, center, null, IsharmlaVisuals.ShotIce * (.57f * hit),
                    wobble * -.08f, bubble.Size() * .5f, radius * (1.06f + (1 - hit) * .18f), SpriteEffects.None, 0));
        }
        if (!tide.SlipstreamVisual || player.wingTimeMax <= 0 || !player.controlJump || player.velocity.Y * player.gravDir >= -.55f ||
            player.mount.Active || player.grapCount > 0) return;
        Texture2D vane = IsharmlaVisuals.Art("TideRay");
        Vector2 back = -player.velocity.SafeNormalize(-Vector2.UnitY * player.gravDir);
        Vector2 normal = new(-back.Y, back.X);
        for (int i = 0; i < 4; i++)
        {
            Vector2 at = center + back * (19 + 8 * i) + normal * MathF.Sin(time * 7f - i * .6f) * (9 + i);
            drawInfo.DrawDataCache.Add(new DrawData(vane, at, null, IsharmlaVisuals.Cyan * (.60f - .105f * i),
                (-back).ToRotation(), vane.Size() * .5f, .29f - i * .032f, SpriteEffects.None, 0));
        }
    }
}
