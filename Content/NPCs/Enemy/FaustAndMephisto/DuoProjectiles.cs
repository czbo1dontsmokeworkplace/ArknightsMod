using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;

public abstract class DuoProjectile : ModProjectile
{
    // ai: Faust slot + 1 / encounter token / target or shot variant.
    public override string LocalizationCategory => "FaustAndMephisto.Projectiles";
    public override string Texture => DuoVisuals.Arrow;
    private readonly Vector2[] history = new Vector2[10];
    private int recorded;
    protected void RecordMotion()
    {
        if (Main.dedServ) return;
        recorded = Math.Min(recorded + 1, history.Length);
        for (int i = recorded - 1; i > 0; i--) history[i] = history[i - 1];
        history[0] = Projectile.Center;
    }
    protected bool DrawDrift(Color shade, bool powder)
    {
        DuoVisuals.Drift(Main.spriteBatch, Projectile, shade, powder, history, recorded);
        return false;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 10;
        Projectile.hostile = true; Projectile.friendly = false; Projectile.tileCollide = false;
        Projectile.ignoreWater = true; Projectile.penetrate = -1; Projectile.timeLeft = 180;
    }
    // The server resolves the first swept collision. A targeted packet uses normal Player.Hurt
    // on that player's owning client, retaining defence, dodge and immunity without a second hit.
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;
    internal int FirstPlayer(Vector2 from, Vector2 to, out float contact)
    {
        int result = -1; contact = 2;
        Faust owner = DuoEncounter.Owner(Projectile.ai[0], Projectile.ai[1]);
        for (int i = 0; owner != null && i < Main.maxPlayers; i++)
            if (owner.InArena(Main.player[i]) && DuoRules.SegmentHit(from, to, Main.player[i].Hitbox, Projectile.width * .5f, out float t) && t < contact)
            { result = i; contact = t; }
        return result;
    }
    protected bool ValidateOwner(out Faust f)
    {
        f = DuoEncounter.Owner(Projectile.ai[0], Projectile.ai[1]);
        if (f != null) return true;
        if (DuoEncounter.Authority) Projectile.Kill();
        return false;
    }
}

public class FaustBolt : DuoProjectile
{
    private bool playedSound;
    protected virtual Color BoltColor => DuoVisuals.ShotColor(Projectile.ai[2] > 0);
    protected virtual bool Powder => false;
    public override void AI()
    {
        if (!ValidateOwner(out Faust f)) return;
        if (!Main.dedServ && !playedSound)
        {
            playedSound = true;
            SoundEngine.PlaySound(SoundID.Item5 with { Volume = .65f, Pitch = Projectile.ai[2] > 0 ? -.3f : .1f }, Projectile.Center);
        }
        bool strong = Projectile.ai[2] > 0;
        if (strong && Projectile.velocity.LengthSquared() < 28f * 28f)
            Projectile.velocity *= 1.031f;
        int target = (int)Projectile.ai[2] - 1;
        if (target >= 0 && target < Main.maxPlayers && f.InArena(Main.player[target]) &&
            Projectile.timeLeft < 172 && Projectile.timeLeft > 136)
        {
            float heading = Projectile.velocity.ToRotation();
            float wanted = (Main.player[target].Center - Projectile.Center).ToRotation();
            // Weak steering only while approaching; no U-turn after passing the player.
            if (Math.Abs(MathHelper.WrapAngle(wanted - heading)) < .7f)
                Projectile.velocity = heading.AngleTowards(wanted, .006f).ToRotationVector2() * Projectile.velocity.Length();
        }
        Vector2 next = Projectile.Center + Projectile.velocity;
        if (DuoEncounter.Authority)
        {
            int player = FirstPlayer(Projectile.Center, next, out float t);
            if (player >= 0)
            {
                Projectile.Center = Vector2.Lerp(Projectile.Center, next, t);
                DuoNet.Apply(player, f, DuoNet.Action.Hit, Projectile.damage, Math.Sign(Projectile.velocity.X));
                Projectile.Kill(); return;
            }
        }
        RecordMotion();
        Projectile.Center = next; Projectile.rotation = Projectile.velocity.ToRotation();
        if (!Main.dedServ)
        {
            Lighting.AddLight(Projectile.Center, BoltColor.ToVector3() * .21f);
            if (Projectile.timeLeft % (strong ? 3 : 5) == 0)
                Dust.NewDustPerfect(Projectile.Center - Projectile.velocity * .35f,
                    Powder ? DustID.Cloud : strong ? DustID.GemAmethyst : DustID.Torch,
                    -Projectile.velocity * .07f + Main.rand.NextVector2Circular(.5f, .5f), 180,
                    BoltColor, strong ? .72f : .53f).noGravity = true;
        }
    }
    public override void OnKill(int timeLeft) => DuoImpacts.Emit(Projectile, BoltColor);
    public override bool PreDraw(ref Color lightColor) => DrawDrift(BoltColor, Powder);
}

public sealed class BallistaBolt : FaustBolt
{
    public override string Texture => DuoVisuals.ArtRoot + "gongjian_02";
    protected override Color BoltColor => new(247, 181, 107);
}

public sealed class ReunionArts : FaustBolt
{
    protected override Color BoltColor => new(187, 128, 151);
    protected override bool Powder => true;
    public override void SetDefaults() { base.SetDefaults(); Projectile.timeLeft = 150; Projectile.width = Projectile.height = 18; }
}

public sealed class MephistoMedicine : DuoProjectile
{
    private int intendedType;
    public override string Texture => DuoVisuals.ArtRoot + "yumao_01";
    public override void SetDefaults() { base.SetDefaults(); Projectile.width = Projectile.height = 16; Projectile.timeLeft = 300; }
    public override void OnSpawn(IEntitySource source)
    {
        int index = (int)Projectile.ai[2] - 1;
        if (index >= 0 && index < Main.maxNPCs) intendedType = Main.npc[index].type;
    }
    public override void AI()
    {
        if (!ValidateOwner(out Faust f)) return;
        int index = (int)Projectile.ai[2] - 1;
        NPC target = index >= 0 && index < Main.maxNPCs ? Main.npc[index] : null;
        if (target == null || target.type != intendedType || !DuoEncounter.IsSupport(target, f) ||
            target.friendly || target.dontTakeDamage || target.life <= 0 || target.ModNPC is ReunionBallista)
        { if (DuoEncounter.Authority) Projectile.Kill(); return; }
        Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * 7;
        Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, .075f);
        Vector2 next = Projectile.Center + Projectile.velocity;
        if (DuoEncounter.Authority)
        {
            int player = FirstPlayer(Projectile.Center, next, out float playerTime);
            bool hitsTarget = DuoRules.SegmentHit(Projectile.Center, next, target.Hitbox, 8, out float targetTime);
            if (player >= 0 && (!hitsTarget || playerTime <= targetTime))
            {
                DuoNet.Apply(player, f, DuoNet.Action.Dust);
                Projectile.Center = Vector2.Lerp(Projectile.Center, next, playerTime); Projectile.Kill(); return;
            }
            if (hitsTarget)
            {
                int heal = Math.Min(Math.Min(DuoRules.Attack + 12, target.lifeMax / 3), target.lifeMax - target.life);
                if (heal > 0) { target.life += heal; target.HealEffect(heal, true); target.netUpdate = true; }
                Projectile.Kill(); return;
            }
        }
        RecordMotion();
        Projectile.Center = next;
        Projectile.rotation += .12f;
        if (!Main.dedServ && Main.rand.NextBool(3))
            Dust.NewDustPerfect(Projectile.Center, DustID.Cloud, -Projectile.velocity * .1f, 130, Color.LightGray, .7f).noGravity = true;
    }
    public override void SendExtraAI(System.IO.BinaryWriter writer) => writer.Write(intendedType);
    public override void ReceiveExtraAI(System.IO.BinaryReader reader) => intendedType = reader.ReadInt32();
    public override void OnKill(int timeLeft) => DuoImpacts.Emit(Projectile, new Color(213, 243, 182));
    public override bool PreDraw(ref Color lightColor) => DrawDrift(new Color(214, 223, 185), true);
}

// Kept registered to preserve old projectile IDs; unfinished execution
// markers in older saves cannot deal damage or persist.
public sealed class FaustExecution : DuoProjectile
{
    public override void SetDefaults() { base.SetDefaults(); Projectile.timeLeft = 2; }
    public override bool PreDraw(ref Color lightColor) => false;
}
