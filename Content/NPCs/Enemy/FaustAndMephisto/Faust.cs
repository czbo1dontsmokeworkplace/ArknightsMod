using System;
using System.IO;
using ArknightsMod.Content.OperatorSupport;
using ArknightsMod.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;

[AutoloadBossHead]
public sealed partial class Faust : ModNPC, IOperatorActor
{
    // ai: partner slot + 1 / phase / shot timer / encounter token.
    internal Vector2 Arena, Aim;
    internal int Shot;
    private int supportClock, abandonedTicks;
    private Vector2 lastVisualPosition;
    private bool visualInitialized;
    internal bool FinalPhase => NPC.ai[1] == 1;
    internal bool Retreating => DuoEncounter.Partner(this)?.Retreating == true;
    internal bool InArena(Player p) => DuoEncounter.Alive(p) && p.DistanceSQ(Arena) < DuoRules.EscapeRadius * DuoRules.EscapeRadius;
    internal bool LateTell => (int)NPC.ai[2] >= DuoRules.LockTick(FinalPhase);
    public override bool IsLoadingEnabled(Mod mod) => DuoEncounter.Enabled;
    public override string LocalizationCategory => "FaustAndMephisto.NPCs";
    public override string Texture => DuoVisuals.ArtRoot + "Faust";
    public override string BossHeadTexture => Texture + "_Head_Boss";

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        NPCID.Sets.MPAllowedEnemies[Type] = true;
        NPCID.Sets.MustAlwaysDraw[Type] = true;
    }
    public override void SetDefaults()
    {
        NPC.width = 32; NPC.height = 52; NPC.aiStyle = -1;
        NPC.lifeMax = DuoRules.Life(DuoRules.FaustMasterLife, false, false);
        NPC.damage = 0; NPC.defense = 8; NPC.boss = true; NPC.dontTakeDamage = true;
        NPC.knockBackResist = 0; NPC.npcSlots = 10; NPC.netAlways = true;
        NPC.value = Item.buyPrice(gold: 4); NPC.HitSound = SoundID.NPCHit1; NPC.DeathSound = SoundID.NPCDeath1;
        if (!Main.dedServ) Music = MusicID.Boss2;
    }
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
        NPC.lifeMax = DuoRules.Life(DuoRules.FaustMasterLife, Main.expertMode, Main.masterMode, balance);
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.ArknightsMod.FaustAndMephisto.FaustBestiary"));
    public override void OnSpawn(IEntitySource source) => DuoEncounter.Initialize(NPC);
    public override bool CheckActive() => false;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
    public override bool CanHitNPC(NPC target) => false;
    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) => modifiers.FinalDamage *= DuoRules.TurretMultiplier(DuoEncounter.Turrets(this));
    public override void OnKill()
    {
        DuoEncounter.Cleanup(this);
        if (DuoEncounter.Authority && FinalPhase)
            DownedBossSystem.MarkDowned(ref DownedBossSystem.DownedFaustAndMephisto);
    }
    internal void BeginFinalPhase()
    {
        if (!DuoEncounter.Authority || FinalPhase) return;
        NPC.ai[1] = 1; NPC.ai[2] = -42; Shot = 0; supportClock = 0;
        NPC.dontTakeDamage = false; NPC.netUpdate = true;
    }

    private int ChoosePlayer()
    {
        int chosen = Main.maxPlayers; float nearest = float.MaxValue;
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player candidate = Main.player[i];
            if (!InArena(candidate)) continue;
            float distance = candidate.DistanceSQ(NPC.Center);
            if (distance < nearest) { chosen = i; nearest = distance; }
        }
        return chosen;
    }

    public override void AI()
    {
        UpdateVisuals();
        if (NPC.ai[3] <= 0) return;
        if (DuoEncounter.Authority)
        {
            int target = ChoosePlayer();
            if (NPC.target != target) { NPC.target = target; NPC.netUpdate = true; }
        }
        if (NPC.target < 0 || NPC.target >= Main.maxPlayers || !InArena(Main.player[NPC.target]))
        {
            if (DuoEncounter.Authority && ++abandonedTicks >= DuoRules.EscapeGrace)
            { DuoEncounter.Cleanup(this); DuoEncounter.Remove(NPC); }
            return;
        }
        abandonedTicks = 0;
        Player player = Main.player[NPC.target];
        Mephisto partner = DuoEncounter.Partner(this);
        // A vanished partner is an interrupted encounter, not a free phase clear.
        if (!FinalPhase && partner == null)
        {
            if (DuoEncounter.Authority) { DuoEncounter.Cleanup(this); DuoEncounter.Remove(NPC); }
            return;
        }
        NPC.dontTakeDamage = !FinalPhase;
        NPC.velocity.X *= .77f;
        if (Retreating) return;
        int timer = (int)++NPC.ai[2], interval = DuoRules.ShotInterval(FinalPhase);
        int lockTick = DuoRules.LockTick(FinalPhase);
        if (timer == RelocationTick && AfterHeavy && DuoEncounter.Authority)
            Relocate(player);
        if (timer <= lockTick && !Recovering)
        {
            NPC.direction = NPC.spriteDirection = player.Center.X < NPC.Center.X ? -1 : 1;
            Aim = player.Center + player.velocity * 6f;
            if (DuoEncounter.Authority && (timer % 12 == 0 || timer == lockTick)) NPC.netUpdate = true;
        }
        if (!Main.dedServ && timer == lockTick)
        {
            SoundEngine.PlaySound(SoundID.MenuTick with { Volume = .59f, Pitch = DuoRules.StrongShot(Shot) ? -.41f : .10f }, player.Center);
            DuoVisuals.Puff(socket, DuoVisuals.ShotColor(DuoRules.StrongShot(Shot)), 7);
        }
        if (!DuoEncounter.Authority) return;
        if (FinalPhase && ++supportClock % DuoRules.TurretInterval == 0)
            DuoEncounter.SpawnSupport(this, ModContent.NPCType<ReunionBallista>(), NPC.Center + new Vector2(Main.rand.NextBool() ? -156 : 156, 0));
        if (timer >= interval)
        {
            bool strong = DuoRules.StrongShot(Shot);
            Vector2 velocity = (Aim - Muzzle).SafeNormalize(Vector2.UnitX * NPC.direction) * (strong ? 13f : 18f);
            Projectile.NewProjectile(NPC.GetSource_FromAI(), Muzzle, velocity, ModContent.ProjectileType<FaustBolt>(),
                DuoRules.Attack * (strong ? 155 : 100) / 100, 0, Main.myPlayer,
                NPC.whoAmI + 1, NPC.ai[3], strong ? NPC.target + 1 : 0);
            Shot++; NPC.ai[2] = strong ? -43 : -14; NPC.netUpdate = true;
        }
    }
    // Source Muzzle at OnAttack. Also used on servers without graphics.
    internal Vector2 Muzzle => NPC.Bottom + (DuoRules.StrongShot(Shot)
        ? new Vector2(236 * NPC.direction, -244)
        : new Vector2(197 * NPC.direction, -178)) * PoseScale;

    private void Relocate(Player player)
    {
        Vector2 origin = NPC.Center;
        Vector2 offset = player.Center - Arena;
        Vector2 focus = Arena + (offset.LengthSquared() > 560 * 560 ? offset.SafeNormalize(Vector2.UnitX) * 560 : offset);
        for (int attempt = 0; attempt < 12; attempt++)
        {
            int side = attempt == 0 ? (NPC.Center.X < player.Center.X ? 1 : -1) : (Main.rand.NextBool() ? 1 : -1);
            if (!DuoEncounter.TryGround(focus + new Vector2(side * Main.rand.Next(500, 780), Main.rand.Next(-50, 30)),
                NPC.width, NPC.height, out Vector2 point)) continue;
            float range = point.Distance(player.Center);
            if (point.Distance(origin) < 310 || range < 435 || range > 1050) continue;
            NPC.Center = point; NPC.velocity = Vector2.Zero; break;
        }
        NPC.netUpdate = true;
    }

    private void UpdateVisuals()
    {
        if (Main.dedServ) return;
        if (visualInitialized && Vector2.DistanceSquared(lastVisualPosition, NPC.Center) > 270 * 270)
        {
            DuoVisuals.Smoke(lastVisualPosition); DuoVisuals.Smoke(NPC.Center);
            SoundEngine.PlaySound(SoundID.Item8 with { Volume = .50f, Pitch = -.35f }, NPC.Center);
        }
        lastVisualPosition = NPC.Center; visualInitialized = true;
        if (!FinalPhase && Main.rand.NextBool(9))
            Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(18, 23), DustID.Smoke,
                -Vector2.UnitY * .3f, 150, new Color(100, 145, 122), .73f).noGravity = true;
    }
    public override void FindFrame(int frameHeight) => NPC.frameCounter++;

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (NPC.IsABestiaryIconDummy || rig == null) return true;
        float tell = Retreating || NPC.target >= Main.maxPlayers ? 0 : DuoRules.TellPower((int)NPC.ai[2], FinalPhase);
        Vector2 dir = (Aim - Muzzle).SafeNormalize(Vector2.UnitX * NPC.direction);
        bool strong = DuoRules.StrongShot(Shot);
        if (tell > 0)
        {
            DuoVisuals.AimCue(spriteBatch, Aim - screenPos, dir, tell, strong);
            DuoVisuals.Charge(spriteBatch, socket - screenPos, dir, tell, strong);
        }
        float opacity = FinalPhase ? 1 : .62f + .36f * tell;
        rig.Draw(NPC.Bottom - screenPos, Color.Lerp(drawColor, Color.White, .81f) * opacity);
        if (!FinalPhase) DuoVisuals.Camouflage(spriteBatch, NPC.Center - screenPos, 1 - tell);
        if (FinalPhase && DuoEncounter.Turrets(this) > 0)
            DuoVisuals.GlowAt(spriteBatch, NPC.Center - screenPos + new Vector2(0, -44),
                new Color(157, 112, 227), .47f, 27);
        return false;
    }
    public override void SendExtraAI(BinaryWriter writer) { writer.WriteVector2(Arena); writer.WriteVector2(Aim); writer.Write(Shot); }
    public override void ReceiveExtraAI(BinaryReader reader) { Arena = reader.ReadVector2(); Aim = reader.ReadVector2(); Shot = reader.ReadInt32(); }
}
