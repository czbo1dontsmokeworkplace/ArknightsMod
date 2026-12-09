using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;

namespace ArknightsMod.Content.NPCs.Friendly;

[AutoloadHead]
public sealed class Kaltsit : ModNPC
{
    internal const int PlayerRange = 10 * 16;
    internal const int TownRange = 120 * 16;
    internal const int PlayerInterval = 5 * 60;
    internal const int TownInterval = 60;
    private int playerCooldown, townCooldown;

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 22;
        NPCID.Sets.ExtraFramesCount[Type] = 6;
        NPCID.Sets.AttackFrameCount[Type] = 1;
        NPCID.Sets.DangerDetectRange[Type] = 220;
        NPCID.Sets.AttackType[Type] = -1;
    }

    public override void SetDefaults()
    {
        NPC.townNPC = NPC.friendly = true;
        NPC.width = 18;
        NPC.height = 40;
        NPC.aiStyle = NPCAIStyleID.Passive;
        NPC.lifeMax = 350;
        NPC.defense = 15;
        NPC.knockBackResist = .5f;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
        AnimationType = NPCID.Guide;
    }

    public override bool CanTownNPCSpawn(int numTownNPCs)
    {
        if (NPC.AnyNPCs(Type) || !ModContent.GetInstance<KaltsitWorld>().HasNurseHistory()) return false;
        foreach (Player player in Main.ActivePlayers)
            if (player.statLifeMax >= 300) return true;
        return false;
    }

    public override List<string> SetNPCNameList() => [];
    public override bool CanGoToStatue(bool toQueenStatue) => toQueenStatue;
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement(this.GetLocalizationKey("Bestiary")));

    public override string GetChat()
    {
        var lines = new WeightedRandom<string>();
        lines.Add(this.GetLocalizedValue("Chat.Examination"));
        lines.Add(this.GetLocalizedValue("Chat.FieldCare"));
        lines.Add(this.GetLocalizedValue("Chat.Rounds"));
        return lines;
    }

    internal static bool PlayerCandidate(NPC doctor, Player player) =>
        KaltsitRecovery.Alive(player) && player.statLife < player.statLifeMax2 &&
        !player.GetModPlayer<KaltsitRecovery>().TakingCourse && !KaltsitRecovery.HealingBlocked(player) &&
        player.DistanceSQ(doctor.Center) <= PlayerRange * PlayerRange &&
        Collision.CanHitLine(doctor.position, doctor.width, doctor.height, player.position, player.width, player.height);

    internal static bool TownCandidate(NPC doctor, NPC patient) =>
        patient is { active: true, friendly: true, townNPC: true, life: > 0 } &&
        patient.life < patient.lifeMax && patient.DistanceSQ(doctor.Center) <= TownRange * TownRange;

    public override void AI()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (playerCooldown > 0) playerCooldown--;
        if (townCooldown > 0) townCooldown--;

        if (playerCooldown == 0)
        {
            Player closest = null;
            float best = float.MaxValue;
            foreach (Player player in Main.ActivePlayers)
            {
                float distance = player.DistanceSQ(NPC.Center);
                if (distance >= best || !PlayerCandidate(NPC, player)) continue;
                closest = player;
                best = distance;
            }
            if (closest != null && FireNeedle(closest, false, 0))
                playerCooldown = PlayerInterval;
        }

        if (townCooldown == 0)
        {
            NPC closest = null;
            float best = float.MaxValue;
            foreach (NPC patient in Main.ActiveNPCs)
            {
                float distance = patient.DistanceSQ(NPC.Center);
                if (distance >= best || !TownCandidate(NPC, patient)) continue;
                closest = patient;
                best = distance;
            }
            if (closest != null && FireNeedle(closest, true, closest.type))
                townCooldown = TownInterval;
        }
    }

    private bool FireNeedle(Entity target, bool town, int targetType)
    {
        Vector2 origin = NPC.Center - new Vector2(0, 7);
        Vector2 direction = (target.Center - origin).SafeNormalize(Vector2.UnitX);
        int index = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, direction * 15f,
            ModContent.ProjectileType<KaltsitHealingNeedle>(), 0, 0f, Main.myPlayer,
            target.whoAmI, town ? 1f : 0f, targetType);
        return index >= 0 && index < Main.maxProjectiles;
    }
}

public sealed class KaltsitWorld : ModSystem
{
    private const string NurseKey = "KaltsitNurseVisited";
    internal bool NurseVisited;

    public override void ClearWorld() => NurseVisited = false;

    internal bool HasNurseHistory()
    {
        // Active nurses cover saves predating this NPC, even if never spoken to.
        // A saved bestiary conversation also covers older saves with a dead nurse.
        if (NurseVisited || NPC.AnyNPCs(NPCID.Nurse) ||
            (ContentSamples.NpcsByNetId.TryGetValue(NPCID.Nurse, out NPC nurse) &&
                Main.BestiaryTracker?.Chats.GetWasChatWith(nurse) == true))
        {
            NurseVisited = true;
            return true;
        }
        return false;
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient && !NurseVisited) HasNurseHistory();
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (HasNurseHistory()) tag[NurseKey] = true;
    }

    public override void LoadWorldData(TagCompound tag) => NurseVisited = tag.GetBool(NurseKey);
    public override void NetSend(BinaryWriter writer) => writer.Write(NurseVisited);
    public override void NetReceive(BinaryReader reader) => NurseVisited = reader.ReadBoolean();
}

public sealed class KaltsitNurseHistory : GlobalNPC
{
    public override void OnSpawn(NPC npc, IEntitySource source)
    {
        if (npc.type == NPCID.Nurse && npc.townNPC && Main.netMode != NetmodeID.MultiplayerClient)
            ModContent.GetInstance<KaltsitWorld>().NurseVisited = true;
    }
}

public sealed class KaltsitHealingNeedle : ModProjectile
{
    public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.NurseSyringeHeal}";
    private bool Town => Projectile.ai[1] == 1f;
    private Color Tint => Town ? new Color(85, 226, 214) : new Color(170, 247, 126);

    public override void SetStaticDefaults()
    {
        // The server owns these needles. The client only draws their motion.
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 10;
        Projectile.timeLeft = 55;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.penetrate = -1;
    }

    public override bool? CanDamage() => false;

    public override void AI()
    {
        int slot = (int)Projectile.ai[0];
        NPC town = Town && (uint)slot < Main.maxNPCs ? Main.npc[slot] : null;
        Player player = !Town && (uint)slot < Main.maxPlayers ? Main.player[slot] : null;
        if (Town
            ? town is not { active: true, friendly: true, townNPC: true, life: > 0 } || town.type != (int)Projectile.ai[2]
            : !KaltsitRecovery.Alive(player))
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }

        Entity target = Town ? town : player;
        Projectile.tileCollide = !Town;
        Vector2 delta = target.Center - Projectile.Center;
        float speed = Town ? MathHelper.Clamp(delta.Length() * .09f + 16f, 16f, 96f) : 18f;
        float arrivalRadius = speed + 6f;
        if (delta.LengthSquared() <= arrivalRadius * arrivalRadius)
        {
            if (!Town && !Collision.CanHitLine(Projectile.position, Projectile.width, Projectile.height,
                    player.position, player.width, player.height))
            {
                if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
                return;
            }

            if (!Main.dedServ && Projectile.localAI[0] == 0)
            {
                Projectile.localAI[0] = 1;
                Burst(target.Center, Tint, Town ? 11 : 7);
                if (Town) SoundEngine.PlaySound(SoundID.Item4 with { Volume = .33f, Pitch = .25f }, target.Center);
            }
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                if (Town)
                {
                    int missing = town.lifeMax - town.life;
                    if (missing > 0)
                    {
                        town.life = town.lifeMax;
                        if (!Main.dedServ || Main.netMode == NetmodeID.Server) town.HealEffect(missing, true);
                        town.netUpdate = true;
                    }
                }
                else if (player.statLife < player.statLifeMax2)
                    player.GetModPlayer<KaltsitRecovery>().Begin();
                Projectile.Kill();
            }
            else Projectile.velocity = Vector2.Zero;
            return;
        }

        Projectile.velocity = delta.SafeNormalize(Vector2.UnitX) * speed;
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
        if (!Main.dedServ)
        {
            Lighting.AddLight(Projectile.Center, Tint.ToVector3() * .28f);
            if (Main.GameUpdateCount % 2 == 0)
                Speck(Projectile.Center, -Projectile.velocity * .06f, Tint, .87f);
        }
    }

    internal static void Speck(Vector2 position, Vector2 velocity, Color tint, float scale)
    {
        Dust d = Dust.NewDustPerfect(position, DustID.TintableDustLighted, velocity, 55, tint, scale);
        d.noGravity = true;
        d.noLight = false;
    }

    internal static void Burst(Vector2 at, Color tint, int count)
    {
        for (int i = 0; i < count; i++)
            Speck(at + Main.rand.NextVector2Circular(7, 13),
                Main.rand.NextVector2Circular(2.3f, 1.7f) - Vector2.UnitY, tint, Main.rand.NextFloat(.85f, 1.4f));
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Main.instance.LoadProjectile(ProjectileID.NurseSyringeHeal);
        Texture2D art = TextureAssets.Projectile[ProjectileID.NurseSyringeHeal].Value;
        Vector2 origin = art.Size() * .5f;
        for (int i = Projectile.oldPos.Length - 1; i >= 0; i--)
        {
            if (Projectile.oldPos[i] == Vector2.Zero) continue;
            float fade = 1f - (i + 1f) / (Projectile.oldPos.Length + 1f);
            Main.EntitySpriteDraw(art, Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition,
                null, Tint * (fade * .35f), Projectile.oldRot[i], origin, 1f, SpriteEffects.None);
        }
        Main.EntitySpriteDraw(art, Projectile.Center - Main.screenPosition, null,
            Color.Lerp(Tint, Color.White, .58f), Projectile.rotation, origin, 1f, SpriteEffects.None);
        return false;
    }
}

public sealed class KaltsitRecovery : ModPlayer
{
    internal const int Pulses = 5;
    internal const int PulseInterval = 60;
    internal const int PulseHeal = 50;
    private int remaining, visualRemaining;
    internal bool TakingCourse => remaining > 0;
    private static readonly Color Tint = new(167, 246, 123);

    internal static bool Alive(Player player) => player is { active: true, dead: false, ghost: false };
    internal static bool HealingBlocked(Player player) => player.GetModPlayer<global::ArknightsMod.Players.IncomingHealingPlayer>().HealingBlocked;
    internal static int InitialAmount(int missing) => Math.Max(0, missing / 2);

    internal void Begin()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Alive(Player) || HealingBlocked(Player)) return;
        remaining = Pulses * PulseInterval;
        Apply(InitialAmount(Player.statLifeMax2 - Player.statLife), true);
    }

    public override void PostUpdate()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient && remaining > 0 && Alive(Player))
        {
            remaining--;
            if (remaining % PulseInterval == 0) Apply(PulseHeal, false);
        }
        if (!Main.dedServ && visualRemaining > 0)
        {
            visualRemaining--;
            if (visualRemaining % 11 == 0)
                KaltsitHealingNeedle.Speck(Player.Center + Main.rand.NextVector2Circular(15f, 20f),
                    new Vector2(Main.rand.NextFloat(-.5f, .5f), -1.5f), Tint, 1.05f);
        }
    }

    public override void UpdateDead() => remaining = visualRemaining = 0;

    private void Apply(int requested, bool initial)
    {
        if (HealingBlocked(Player)) return;
        int amount = Math.Clamp(requested, 0, Math.Max(0, Player.statLifeMax2 - Player.statLife));
        Player.statLife += amount;
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            if (Main.dedServ) return;
            if (amount > 0) Player.HealEffect(amount, false);
            if (initial || amount > 0) ShowRecovery(initial);
        }
        else if (initial || amount > 0)
        {
            ModPacket packet = ModContent.GetInstance<global::ArknightsMod.ArknightsMod>().GetPacket();
            packet.Write((short)global::ArknightsMod.ArknightsMod.ArkMessageID.KaltsitRecoveryGrant);
            packet.Write((byte)Player.whoAmI);
            packet.Write(amount);
            packet.Write(initial);
            packet.Send();
        }
    }

    internal static void Receive(BinaryReader reader)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient) return;
        int slot = reader.ReadByte();
        int amount = reader.ReadInt32();
        bool initial = reader.ReadBoolean();
        if ((uint)slot >= Main.maxPlayers || !Alive(Main.player[slot]) || HealingBlocked(Main.player[slot]) || amount < 0) return;
        Player player = Main.player[slot];
        if (slot == Main.myPlayer)
        {
            int actual = Math.Min(amount, Math.Max(0, player.statLifeMax2 - player.statLife));
            if (actual > 0)
            {
                player.statLife += actual;
                player.HealEffect(actual, false);
                NetMessage.SendData(MessageID.PlayerLifeMana, number: slot);
            }
        }
        player.GetModPlayer<KaltsitRecovery>().ShowRecovery(initial);
    }

    private void ShowRecovery(bool initial)
    {
        if (initial)
        {
            visualRemaining = Pulses * PulseInterval;
            SoundEngine.PlaySound(SoundID.Item4 with { Volume = .45f, Pitch = .15f }, Player.Center);
        }
        KaltsitHealingNeedle.Burst(Player.Center, Tint, initial ? 12 : 5);
    }
}
