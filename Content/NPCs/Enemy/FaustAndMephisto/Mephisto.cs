using System;
using ArknightsMod.Content.OperatorSupport;
using System.Linq;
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
public sealed partial class Mephisto : global::ArknightsMod.Common.Networking.LegacyEnemyNetwork, IOperatorActor
{
    // ai: Faust + 1 / phrase clock / retreat flag / shared token.
    internal bool Retreating => NPC.ai[2] == 1;
    public override bool IsLoadingEnabled(Mod mod) => DuoEncounter.Enabled;
    public override string LocalizationCategory => "FaustAndMephisto.NPCs";
    public override string Texture => DuoVisuals.ArtRoot + "Mephisto";
    public override string BossHeadTexture => Texture + "_Head_Boss";
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }
    public override void SetDefaults()
    {
        NPC.width = 32; NPC.height = 52; NPC.aiStyle = -1;
        NPC.lifeMax = DuoRules.Life(DuoRules.MephistoMasterLife, false, false);
        NPC.damage = 0; NPC.defense = 4; NPC.boss = true; NPC.knockBackResist = 0;
        NPC.npcSlots = 10; NPC.netAlways = true;
        NPC.HitSound = SoundID.NPCHit1; NPC.DeathSound = SoundID.NPCDeath6;
        if (!Main.dedServ) Music = MusicID.Boss2;
    }
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
        NPC.lifeMax = DuoRules.Life(DuoRules.MephistoMasterLife, Main.expertMode, Main.masterMode, balance);
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.ArknightsMod.FaustAndMephisto.MephistoBestiary"));
    public override void OnSpawn(IEntitySource source) => DuoEncounter.Initialize(NPC);
    public override bool CheckActive() => false;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
    public override bool CanHitNPC(NPC target) => false;
    public override bool CheckDead()
    {
        NPC.life = 1; NPC.dontTakeDamage = true;
        if (DuoEncounter.Authority && !Retreating) { NPC.ai[2] = 1; NPC.ai[1] = 0; NPC.netUpdate = true; }
        return false;
    }

    public override void AI()
    {
        Faust faust = DuoEncounter.Owner(NPC.ai[0], NPC.ai[3]);
        if (faust == null)
        {
            if (NPC.ai[3] != 0) DuoEncounter.Remove(NPC);
            return;
        }
        if (Retreating)
        {
            NPC.velocity.X *= .72f;
            int tick = (int)++NPC.ai[1];
            if (tick == 1 && !Main.dedServ) DuoVisuals.Smoke(NPC.Center, 16);
            if (tick >= DuoRules.RetreatTicks && DuoEncounter.Authority)
            {
                // Both item drops come from the completed encounter.
                DuoEncounter.ClearSupport(faust);
                faust.BeginFinalPhase();
                DuoEncounter.Remove(NPC);
            }
            return;
        }

        if ((uint)faust.NPC.target >= (uint)Main.maxPlayers || !faust.InArena(Main.player[faust.NPC.target])) return;
        Player player = Main.player[faust.NPC.target];
        NPC.target = faust.NPC.target;
        int clock = (int)++NPC.ai[1];
        bool winding = clock >= DuoRules.CommandWindup;
        // Mephisto stays in his command envelope and backs away from pressure,
        // instead of walking bodily through the target.
        float dx = player.Center.X - NPC.Center.X;
        Vector2 destination = player.Center - Vector2.UnitX * Math.Sign(dx == 0 ? NPC.direction : dx) * 176f;
        if (Vector2.DistanceSquared(destination, faust.Arena) > 430 * 430)
            destination = faust.Arena + (destination - faust.Arena).SafeNormalize(Vector2.UnitX) * 430f;
        if (winding) NPC.velocity.X *= .82f;
        else DuoEncounter.Walk(NPC, destination, 2.35f);
        NPC.direction = NPC.spriteDirection = dx < 0 ? -1 : 1;
        if (!Main.dedServ && clock == DuoRules.CommandWindup)
        {
            DuoVisuals.Puff(NPC.Center - new Vector2(0, 15), new Color(204, 217, 177), 9);
            SoundEngine.PlaySound(SoundID.Item29 with { Volume = .48f, Pitch = -.33f }, NPC.Center);
        }
        if (clock < DuoRules.HealInterval) return;
        // Allow Faust's locked shot to pass before putting new obstacles into its dodge lane.
        if (faust.LateTell && clock < DuoRules.HealInterval + 42) return;
        commanded = true;
        NPC.ai[1] = 0;
        if (!DuoEncounter.Authority) return;
        Vector2 source = NPC.Bottom + new Vector2(74 * NPC.direction, -236) * PoseScale;
        var allies = Main.npc.Take(Main.maxNPCs).Where(n => DuoEncounter.HealTarget(n, NPC))
            .OrderBy(n => n.life / (float)n.lifeMax).ThenBy(n => n.DistanceSQ(NPC.Center)).Take(3).ToArray();
        foreach (NPC ally in allies)
            global::ArknightsMod.Common.Networking.EnemyAuthority.NewProjectile(NPC.GetSource_FromAI(), source,
                (ally.Center - source).SafeNormalize(Vector2.UnitY) * 4.3f,
                ModContent.ProjectileType<MephistoMedicine>(), 0, 0, Main.myPlayer,
                NPC.ai[0], NPC.ai[3], ally.whoAmI + 1);

        if (allies.Length == 0)
        {
            // The host must approach and can be cleared; it isn't a forced heal
            // or instantly damaging projectile in the middle of the arena.
            int side = player.Center.X > NPC.Center.X ? -1 : 1;
            DuoEncounter.SpawnSupport(faust, ModContent.NPCType<ReunionHost>(), NPC.Center + Vector2.UnitX * side * 92);
        }
        foreach (NPC npc in Main.ActiveNPCs)
            if (DuoEncounter.IsSupport(npc, faust) && npc.ModNPC is not ReunionBallista)
            { npc.ai[3] = DuoRules.RallyTicks; npc.netUpdate = true; }
        NPC.netUpdate = true;
    }

    public override void FindFrame(int frameHeight) => NPC.frameCounter++;

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (NPC.IsABestiaryIconDummy || rig == null) return true;
        float opacity = Retreating ? MathHelper.Clamp((DuoRules.RetreatTicks - NPC.ai[1]) / 32f, 0, 1) : 1;
        float charge = Retreating ? 0 : MathHelper.Clamp((NPC.ai[1] - DuoRules.CommandWindup) /
            (DuoRules.HealInterval - (float)DuoRules.CommandWindup), 0, 1);
        rig.Draw(NPC.Bottom - screenPos, Color.Lerp(drawColor, Color.White, .81f) * opacity);
        if (charge > 0) DuoVisuals.Cast(spriteBatch, socket - screenPos, charge);
        return false;
    }
}
