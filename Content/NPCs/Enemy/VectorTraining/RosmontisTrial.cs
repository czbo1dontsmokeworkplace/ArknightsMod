using System;
using System.IO;
using ArknightsMod.Content.Items.Developer.BossProgress;
using ArknightsMod.Content.Items.BossArsenal.Vector;
using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.VectorTraining;

public sealed partial class RosmontisTrial : ModNPC, IOperatorActor, IEditableBossProgress
{
    private enum Move { Deploy, Advance, Throw, Twin, Leap, Wall, Mark, Press, Fault, Barrage, Shift }
    private Move Action => (Move)(int)NPC.ai[0];
    private int Time => (int)NPC.ai[1];
    private int Stage => (int)NPC.ai[2];
    private int Step => (int)NPC.ai[3];
    private static int nextSerial;
    internal int Serial { get; private set; }
    internal float Ground { get; private set; }
    // Ground follows her feet. The two arena boundaries belong to the encounter.
    internal float ArenaFloor { get; private set; }
    internal float Ceiling => ArenaFloor - 50 * 16;
    internal bool Active => Serial != 0 && retreat == 0 && NPC.active;
    private int retreat;
    private Vector2 origin, landing;
    private float stride;
    private bool Authority => Main.netMode != NetmodeID.MultiplayerClient;
    private bool Air => Action == Move.Leap && Time >= Lift && Time <= Impact;
    private const int Lift = 27, Apex = 61, Drop = 72, Impact = 92;
    // The rig and the equipment-inclusive hitbox share NPC.Bottom, not a scale.
    private const int RigHeight = 42 * 5;
    internal const int HitboxWidth = 276;
    private const int HitboxHeight = 256;
    // 迷迭香 Boss 预留素材，暂未使用。Reserved/RosmontisFrames.png 为上下两帧（每帧 52x42），Reserved/RosmontisPreview.gif 为动图预览。
    public override string Texture => "ArknightsMod/Content/NPCs/Enemy/VectorTraining/RosmontisTrialHead";
    string IEditableBossProgress.Icon => Texture;
    bool IEditableBossProgress.Downed { get => VectorAssessment.Downed; set => VectorAssessment.Downed = value; }

    public override void Load() { if (!Main.dedServ) Mod.AddBossHeadTexture(Texture); }
    public override void BossHeadSlot(ref int index) => index = NPCHeadLoader.GetBossHeadSlot(Texture);
    public override void SetStaticDefaults() => NPCID.Sets.MPAllowedEnemies[Type] = true;
    public override void SetDefaults()
    {
        NPC.width = HitboxWidth;
        NPC.height = HitboxHeight;
        NPC.lifeMax = 60000;
        NPC.defense = 50;
        NPC.damage = 110;
        NPC.value = Item.buyPrice(gold: 20);
        NPC.boss = NPC.noGravity = NPC.noTileCollide = true;
        NPC.knockBackResist = 0;
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath14;
        NPC.lavaImmune = true;
        NPC.netAlways = true;
        if (!Main.dedServ) Music = MusicID.Boss2;
    }
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(NPC.lifeMax * .65f * balance * bossAdjustment);
    }
    public override void ModifyNPCLoot(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ModContent.ItemType<IntegratedDevice>(), 1, 3, 5));
        loot.Add(ItemDropRule.Common(ItemID.ChlorophyteBar, 1, 8, 12));
        loot.Add(ItemDropRule.OneFromOptions(1, VectorLoot.Weapons()));
    }
    public override void BossLoot(ref int potionType) => potionType = ItemID.GreaterHealingPotion;
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(Serial); w.Write(Ground); w.Write(ArenaFloor); w.Write(retreat);
        w.WriteVector2(origin); w.WriteVector2(landing);
        w.Write(stride);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        Serial = r.ReadInt32(); Ground = r.ReadSingle(); ArenaFloor = r.ReadSingle(); retreat = r.ReadInt32();
        origin = r.ReadVector2(); landing = r.ReadVector2();
        stride = r.ReadSingle();
    }
    private void ClearOrdnance()
    {
        if (!Authority || Serial == 0) return;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.ModProjectile is VectorOrdnance shot && shot.Serial == Serial ||
                p.ModProjectile is VectorFragment shard && shard.Serial == Serial) p.Kill();
    }
    public override void OnKill()
    {
        ClearOrdnance();
        if (!Authority) return;
        VectorAssessment.Downed = true;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }
    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return Active && NPC.damage > 0;
    }
    private void Next(Move move)
    {
        NPC.ai[0] = (int)move;
        NPC.ai[1] = 0;
        NPC.velocity = Vector2.Zero;
        NPC.netUpdate = true;
    }

    public override void AI()
    {
        NPC.damage = 0;
        NPC.timeLeft = 750;
        if (Serial == 0)
        {
            if (!Authority) return;
            if (!NPC.HasValidTarget) NPC.TargetClosest(false);
            if (!NPC.downedPlantBoss || !NPC.HasValidTarget || NPC.FindFirstNPC(Type) != NPC.whoAmI ||
                !TrialGround.TrySpawn(Main.player[NPC.target], out var initial))
            {
                NPC.active = false;
                NPC.netUpdate = true;
                return;
            }
            Serial = ++nextSerial;
            NPC.Bottom = origin = landing = initial;
            Ground = ArenaFloor = initial.Y;
            NPC.direction = Main.player[NPC.target].Center.X > initial.X ? 1 : -1;
            NPC.netUpdate = true;
        }

        if (!NPC.HasValidTarget || Action == Move.Advance) NPC.TargetClosest(false);
        if (!NPC.HasValidTarget || NPC.DistanceSQ(Main.player[NPC.target].Center) > 4400f * 4400f)
        {
            NPC.velocity = Vector2.Zero;
            NPC.dontTakeDamage = true;
            if (++retreat == 1) { ClearOrdnance(); NPC.netUpdate = true; }
            if (retreat >= 120 && Authority) { NPC.active = false; NPC.netUpdate = true; }
            return;
        }
        Player target = Main.player[NPC.target];
        if (retreat > 0)
        {
            if (!Authority) return;
            retreat = 0;
            NPC.Bottom = Air ? origin : NPC.Bottom;
            Next(Move.Advance);
        }
        NPC.dontTakeDamage = Action == Move.Deploy && Time < 38;
        NPC.velocity = Vector2.Zero;
        if (Action != Move.Leap && Action != Move.Deploy)
        {
            float dx = target.Center.X - NPC.Center.X;
            if (Action == Move.Advance && Math.Abs(dx) > 25) NPC.direction = Math.Sign(dx);
            float vx = Action == Move.Advance && Math.Abs(dx) > 110 ? NPC.direction * (1.6f + Stage * .23f) : 0;
            Walk(vx);
        }
        NPC.spriteDirection = NPC.direction;
        int duration = RunMove(target);
        NPC.ai[1]++;
        if (Time < duration || !Authority) return;
        if (Action == Move.Advance)
        {
            if (Stage < 2 && NPC.life <= NPC.lifeMax * (Stage == 0 ? .66f : .32f))
            {
                NPC.ai[2]++;
                NPC.ai[3] = 0;
                Next(Move.Shift);
            }
            else
            {
                Move[] set = Patterns[Stage];
                Move chosen = set[Step % set.Length];
                if (Math.Abs(target.Center.X - NPC.Center.X) > 850 || Math.Abs(target.Bottom.Y - Ground) > 500 && Step % 2 == 0)
                    chosen = Move.Leap;
                NPC.ai[3]++;
                Next(chosen);
            }
        }
        else Next(Move.Advance);
    }

    private float fall;
    private void Walk(float vx)
    {
        Vector2 foot = NPC.Bottom;
        float x = Math.Clamp(foot.X + vx, 192, Main.maxTilesX * 16 - 192);
        if (FindSupport(x, foot.Y - 17, foot.Y + 18, out var tile))
        {
            if (!Collision.SolidCollision(tile - new Vector2(16, 78), 32, 60))
            {
                Ground = tile.Y;
                NPC.Bottom = tile;
                stride += Math.Abs(x - foot.X) * MathHelper.TwoPi / 68f;
            }
            fall = 0;
            return;
        }
        fall = Math.Min(fall + .68f, 17);
        NPC.Bottom = new Vector2(x, Math.Min(foot.Y + fall, Main.maxTilesY * 16 - 200));
    }
    private void Leap(Player p)
    {
        if (Time == Lift && Authority)
        {
            origin = NPC.Bottom;
            float x = Math.Clamp(p.Center.X + Math.Clamp(p.velocity.X * 18, -128, 128), 200, Main.maxTilesX * 16 - 200);
            if (!FloorAt(x, p, out landing)) landing = origin;
            Fire(VectorKind.Landing, landing, Impact - Lift);
            NPC.netUpdate = true;
        }
        if (Time < Lift) return;
        float peak = Math.Min(origin.Y, landing.Y) - 665f;
        if (Time < Drop)
        {
            float t = Math.Clamp((Time - Lift) / (float)(Apex - Lift), 0, 1);
            // Quadratic Bézier: push off almost vertically, arc toward the marked
            // landing point, and ease into the apex before the existing slam.
            float u = 1f - (1f - t) * (1f - t);
            Vector2 apex = new(landing.X, peak);
            Vector2 control = new(MathHelper.Lerp(origin.X, landing.X, .18f), peak);
            NPC.Bottom = Vector2.Lerp(Vector2.Lerp(origin, control, u), Vector2.Lerp(control, apex, u), u);
        }
        else
        {
            float t = Math.Min(1, (Time - Drop) / (float)(Impact - Drop));
            NPC.Bottom = new Vector2(landing.X, MathHelper.Lerp(peak, landing.Y, t * t));
            if (Time >= Drop + 4 && Time < Impact) NPC.damage = NPC.defDamage;
            if (Time == Impact) { Ground = landing.Y; fall = 0; NPC.netUpdate = true; }
        }
    }
    internal static float Smooth(float t)
    {
        t = MathHelper.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
