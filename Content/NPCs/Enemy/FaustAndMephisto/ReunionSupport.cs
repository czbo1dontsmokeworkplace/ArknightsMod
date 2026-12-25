using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;

public abstract class ReunionSupport : ModNPC
{
    // ai: Faust slot + 1 / encounter token / local attack clock / reserved.
    protected abstract int MasterLife { get; }
    protected abstract int MasterDamage { get; }
    protected abstract Color Tint { get; }
    public override string LocalizationCategory => "FaustAndMephisto.NPCs";
    public override string Texture => "Terraria/Images/NPC_22";
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        if (this is ReunionBallista) NPCID.Sets.MustAlwaysDraw[Type] = true;
    }
    public override void SetDefaults()
    {
        NPC.width = 34; NPC.height = 50; NPC.aiStyle = -1;
        NPC.lifeMax = DuoRules.Life(MasterLife, false, false);
        NPC.damage = MasterDamage / 2; NPC.defense = 4; NPC.knockBackResist = .25f;
        NPC.npcSlots = 1; NPC.HitSound = SoundID.NPCHit1; NPC.DeathSound = SoundID.NPCDeath1;
        NPC.value = 0;
    }
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = DuoRules.Life(MasterLife, Main.expertMode, Main.masterMode);
        NPC.damage = MasterDamage == 0 ? 0 : DuoRules.Life(MasterDamage, Main.expertMode, Main.masterMode);
    }
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.ArknightsMod.FaustAndMephisto.SupportBestiary"));
    public override bool CheckActive() => false;
    public override bool CanHitNPC(NPC target) => false;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => this is not ReunionBallista && this is not ReunionCaster;
    private Vector2 aim;
    private int interval => this is ReunionBallista ? DuoRules.TurretShotInterval : 171;
    private bool Ranged => this is ReunionBallista or ReunionCaster;
    private bool Telegraph => Ranged && NPC.ai[2] >= interval - 38;

    public override void AI()
    {
        Faust f = DuoEncounter.Owner(NPC.ai[0], NPC.ai[1]);
        if (f == null) { DuoEncounter.Remove(NPC); return; }
        if (f.Retreating) { NPC.velocity.X *= .75f; return; }
        if ((uint)f.NPC.target >= (uint)Main.maxPlayers || !f.InArena(Main.player[f.NPC.target])) { NPC.velocity.X *= .85f; return; }
        Player player = Main.player[f.NPC.target];
        NPC.target = f.NPC.target;
        if (NPC.ai[3] > 0) NPC.ai[3]--;
        int clock = (int)++NPC.ai[2];
        float rally = NPC.ai[3] > 0 ? 1.24f : 1f;
        if (this is ReunionBallista) { NPC.noGravity = true; NPC.velocity = Vector2.Zero; NPC.knockBackResist = 0; }
        else if (!Ranged || NPC.Distance(player.Center) > 420)
            DuoEncounter.Walk(NPC, player.Center, (this is ReunionHost ? 2.68f : this is ReunionCrusher ? 1.7f : 1.3f) * rally);
        else NPC.velocity.X *= .81f;

        if (!Ranged)
        {
            if (clock > 1400) NPC.ai[2] = 0;
            return;
        }
        if (clock <= interval - 24)
        {
            aim = player.Center + player.velocity * (this is ReunionBallista ? 4 : 1.5f);
            NPC.direction = NPC.spriteDirection = aim.X < NPC.Center.X ? -1 : 1;
            if (DuoEncounter.Authority && clock == interval - 24) NPC.netUpdate = true;
        }
        if (clock < interval || (f.LateTell && clock < interval + 35)) return;
        NPC.ai[2] = 0;
        if (DuoEncounter.Authority)
        {
            bool turret = this is ReunionBallista;
            Vector2 muzzle = turret ? BallistaMuzzle : NPC.Center - Vector2.UnitY * 11;
            Vector2 direction = (aim - muzzle).SafeNormalize(Vector2.UnitX * NPC.direction);
            Projectile.NewProjectile(NPC.GetSource_FromAI(), muzzle, direction * (turret ? 15.5f : 6.6f),
                turret ? ModContent.ProjectileType<BallistaBolt>() : ModContent.ProjectileType<ReunionArts>(),
                DuoRules.Attack * (turret ? 54 : 44) / 100, 0, Main.myPlayer, NPC.ai[0], NPC.ai[1]);
            NPC.netUpdate = true;
        }
    }

    private Vector2 BallistaMuzzle => NPC.Center + new Vector2(21 * NPC.direction, -5);

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (this is ReunionBallista)
        {
            Vector2 dir = (aim - BallistaMuzzle).SafeNormalize(Vector2.UnitX * NPC.direction);
            if (Telegraph) DuoVisuals.AimCue(spriteBatch, aim - screenPos, dir, .5f, false);
            DuoVisuals.Ballista(spriteBatch, NPC, screenPos, drawColor, dir, Telegraph);
            return false;
        }
        DuoVisuals.Support(spriteBatch, NPC, screenPos, drawColor, Tint, Telegraph);
        return false;
    }

    public override void SendExtraAI(BinaryWriter writer) => writer.WriteVector2(aim);
    public override void ReceiveExtraAI(BinaryReader reader) => aim = reader.ReadVector2();
}

public sealed class ReunionCrusher : ReunionSupport
{
    protected override int MasterLife => 560;
    protected override int MasterDamage => 48;
    protected override Color Tint => new(139, 128, 116);
    public override void SetDefaults() { base.SetDefaults(); NPC.defense = 7; NPC.width = 42; NPC.knockBackResist = .1f; }
}
public sealed class ReunionCaster : ReunionSupport
{
    protected override int MasterLife => 280;
    protected override int MasterDamage => 0;
    protected override Color Tint => new(161, 127, 171);
}
public sealed class ReunionHost : ReunionSupport
{
    protected override int MasterLife => 360;
    protected override int MasterDamage => 40;
    protected override Color Tint => new(183, 114, 114);
    public override void UpdateLifeRegen(ref int damage)
    {
        Mephisto m = DuoEncounter.Partner(DuoEncounter.Owner(NPC.ai[0], NPC.ai[1]));
        NPC.lifeRegen += m != null && !m.Retreating ? 24 : 12; // 6 HP/s, doubled while Mephisto is present.
    }
}
public sealed class ReunionBallista : ReunionSupport
{
    public override string Texture => DuoVisuals.ArtRoot + "Ballista";
    protected override int MasterLife => 260;
    protected override int MasterDamage => 0;
    protected override Color Tint => new(158, 139, 178);
    public override void SetDefaults() { base.SetDefaults(); NPC.defense = 3; NPC.height = 40; NPC.knockBackResist = 0; NPC.noGravity = true; }
}
