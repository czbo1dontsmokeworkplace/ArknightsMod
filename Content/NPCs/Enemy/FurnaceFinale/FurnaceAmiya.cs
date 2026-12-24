using System;
using System.IO;
using ArknightsMod.Content.Items.Developer.BossProgress;
using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.NPCs.Enemy.VectorTraining;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

[AutoloadBossHead]
public sealed partial class FurnaceAmiya : ModNPC, IOperatorActor, IEditableBossProgress
{
    private enum Act { Open, Quills, Relay, Redaction, Verdict, Turn, Seven, Bind, Ravens, Fall }
    private Act Action => (Act)(int)NPC.ai[0];
    private int Tick => (int)NPC.ai[1];
    private bool Unbound => NPC.ai[2] != 0;
    private int Step => (int)NPC.ai[3];
    private static bool Server => Main.netMode != NetmodeID.MultiplayerClient;
    private static int nextSerial;
    internal int Serial { get; private set; }
    private Vector2 anchor;
    private float ground;
    private int side, retreat;
    private bool exposed;
    private bool lastRite;
    internal bool InRelay => Action == Act.Relay && retreat == 0 && !exposed;
    internal bool ShowSky => Serial != 0 && NPC.active && retreat == 0;
    internal bool OpeningCrown => Action is Act.Turn or Act.Bind;
    internal bool Fighting => Serial != 0 && NPC.active && retreat == 0 && Action is not (Act.Turn or Act.Fall);

    string IEditableBossProgress.Icon => Texture + "_Head_Boss";
    bool IEditableBossProgress.Downed { get => FurnaceWorld.Downed; set => FurnaceWorld.Downed = value; }

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers {
            Scale = .48f, PortraitScale = .55f
        });
    }

    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry)
    {
        entry.Info.Add(BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Surface);
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.ArknightsMod.NPCs.FurnaceAmiya.Bestiary"));
    }

    private const int BodyWidth = 164, BodyHeight = 216, Clearance = 144;

    internal static bool TrySpawn(Player player, out Vector2 floor)
    {
        for (int i = 0; i < 16; i++)
        {
            float x = player.Center.X + player.direction * (i % 2 == 0 ? 1 : -1) * (432 - i / 2 * 32);
            if (x < 240 || x > Main.maxTilesX * 16 - 240) continue;
            if (!TrialGround.Find(x, player.Bottom.Y - 90, player.Bottom.Y + 540, out floor)) continue;
            Vector2 topLeft = floor - new Vector2(BodyWidth / 2, Clearance + BodyHeight / 2);
            if (topLeft.Y > 160 && !Collision.SolidCollision(topLeft, BodyWidth, BodyHeight)) return true;
        }
        floor = default;
        return false;
    }

    public override void SetDefaults()
    {
        NPC.width = BodyWidth;
        NPC.height = BodyHeight;
        NPC.lifeMax = 66000;
        NPC.defense = 52;
        NPC.damage = 0;
        NPC.value = Item.buyPrice(gold: 25);
        NPC.boss = NPC.noGravity = NPC.noTileCollide = NPC.netAlways = true;
        NPC.knockBackResist = 0;
        NPC.lavaImmune = true;
        NPC.HitSound = SoundID.NPCHit54;
        NPC.DeathSound = SoundID.NPCDeath51;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        => NPC.lifeMax = (int)(NPC.lifeMax * .68f * balance * bossAdjustment);

    public override void ModifyNPCLoot(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ModContent.ItemType<EmberBookmark>()));
        loot.Add(ItemDropRule.Common(ModContent.ItemType<IntegratedDevice>(), 1, 4, 6));
    }
    public override void BossLoot(ref int potionType) => potionType = ItemID.GreaterHealingPotion;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (exposed) modifiers.FinalDamage *= 1.25f;
        else if (!Unbound) modifiers.FinalDamage *= .5f;
        if (!Unbound) modifiers.SetMaxDamage(Math.Max(1, NPC.life - NPC.lifeMax / 2));
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(Serial);
        writer.WriteVector2(anchor);
        writer.Write(ground);
        writer.Write(side);
        writer.Write(retreat);
        writer.Write(exposed);
        writer.Write(lastRite);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        Serial = reader.ReadInt32();
        anchor = reader.ReadVector2();
        ground = reader.ReadSingle();
        side = reader.ReadInt32();
        retreat = reader.ReadInt32();
        exposed = reader.ReadBoolean();
        lastRite = reader.ReadBoolean();
    }

    // A re-used NPC slot must never adopt another attempt's hazards.
    internal static FurnaceAmiya Resolve(int slot, int serial) =>
        Main.npc.IndexInRange(slot) && Main.npc[slot].ModNPC is FurnaceAmiya boss &&
        boss.Serial == serial && boss.Fighting ? boss : null;

    private void ClearHazards()
    {
        if (!Server || Serial == 0) return;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.ModProjectile is FinaleCast cast && cast.Serial == Serial) p.Kill();
        foreach (NPC n in Main.ActiveNPCs)
            if (n.ModNPC is PastGuidepost mark && mark.Serial == Serial) mark.Dismiss();
    }

    public override bool CheckDead()
    {
        if (Action == Act.Fall && Tick >= DeathTicks) return true;
        // A lethal strike must not skip the form change or award drops twice.
        NPC.life = Unbound ? 1 : NPC.lifeMax / 2;
        if (!Unbound || !Server || Action == Act.Fall) return false;
        lastRite = Action == Act.Bind;
        NPC.dontTakeDamage = true;
        NPC.velocity = Vector2.Zero;
        ClearHazards();
        NPC.ai[0] = (int)Act.Fall;
        NPC.ai[1] = 0;
        NPC.netUpdate = true;
        return false;
    }

    public override void OnKill()
    {
        ClearHazards();
        if (!Server) return;
        FurnaceWorld.Downed = true;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }

    private void Enter(Act next, Player player)
    {
        NPC.ai[0] = (int)next;
        NPC.ai[1] = 0;
        if (next is Act.Verdict or Act.Relay) NPC.velocity = Vector2.Zero;
        anchor = player.Center;
        side = NPC.Center.X < anchor.X ? -1 : 1;
        exposed = false;
        NPC.netUpdate = true;
    }

    private void Dismiss()
    {
        NPC.active = false;
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    public override void AI()
    {
        NPC.timeLeft = 750;
        if (Serial == 0)
        {
            NPC.dontTakeDamage = true;
            if (!Server) return;
            if (!NPC.HasValidTarget) NPC.TargetClosest(false);
            if (!NPC.downedGolemBoss || Main.dayTime || !NPC.HasValidTarget || NPC.FindFirstNPC(Type) != NPC.whoAmI ||
                !TrySpawn(Main.player[NPC.target], out Vector2 floor))
            {
                Dismiss();
                return;
            }
            Serial = ++nextSerial;
            ground = floor.Y;
            NPC.Center = floor - new Vector2(0, Clearance);
            Enter(Act.Open, Main.player[NPC.target]);
        }

        if (Action == Act.Fall)
        {
            NPC.dontTakeDamage = true;
            NPC.velocity = Vector2.Zero;
            NPC.ai[1]++;
            if (Tick >= DeathTicks && Server)
            {
                NPC.life = 0;
                NPC.checkDead();
            }
            return;
        }

        if (Server && (!NPC.HasValidTarget || Tick == 0 || Tick % 60 == 0)) NPC.TargetClosest(false);
        if (!NPC.HasValidTarget || NPC.DistanceSQ(Main.player[NPC.target].Center) > 3600f * 3600f)
        {
            if (!Server) return;
            NPC.velocity *= .85f;
            NPC.dontTakeDamage = true;
            if (++retreat == 1) { ClearHazards(); NPC.netUpdate = true; }
            if (retreat >= 100) Dismiss();
            return;
        }

        Player target = Main.player[NPC.target];
        if (retreat != 0)
        {
            if (!Server) return;
            retreat = 0;
            Enter(Act.Open, target);
        }
        if (Server && !Unbound && NPC.life <= NPC.lifeMax / 2)
        {
            ClearHazards();
            NPC.ai[2] = 1;
            NPC.ai[3] = 0;
            Enter(Act.Turn, target);
        }
        NPC.dontTakeDamage = Action == Act.Turn || (Action == Act.Open && Tick < 40);
        if (!Main.dedServ) CastCue();
        Hover(target);
        if (Server) Cast(target);
        NPC.ai[1]++;
        if (Server && Tick >= Duration)
        {
            var sequence = Unbound ? Second : First;
            Enter(sequence[Step % sequence.Length], target);
            NPC.ai[3]++;
        }
    }

    private void Hover(Player player)
    {
        // Plant the casting point before the first warning. Remote volleys stay dangerous
        // even when a player outruns the slow body on a long bridge.
        bool planted = Action is Act.Open or Act.Turn or Act.Relay or Act.Verdict or Act.Bind;
        if (planted)
        {
            NPC.velocity = Tick < 12 ? NPC.velocity * .68f : Vector2.Zero;
            return;
        }
        float x = MathHelper.Clamp(player.Center.X + side * 335, 240, Main.maxTilesX * 16 - 240);
        // Sample the surface under the caster. A flying player cannot drag it into space.
        if (TrialGround.Find(NPC.Center.X, ground - 80, ground + 144, out Vector2 floor))
            ground = floor.Y;
        float y = ground - Clearance;
        float wave = MathF.Sin((Step * 200 + Tick) * .037f) * 13;
        Vector2 delta = new Vector2(x, y + wave) - NPC.Center;
        float cap = Unbound ? 3.7f : 3.1f;
        Vector2 wish = delta.SafeNormalize(Vector2.Zero) * Math.Min(cap, delta.Length() * .028f);
        NPC.velocity = Vector2.Lerp(NPC.velocity, wish, .065f);
        if (Server && Tick % 60 == 0) NPC.netUpdate = true;
    }
}
