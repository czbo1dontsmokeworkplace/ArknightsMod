using System.IO;
using ArknightsMod.Content.Items.Weapons.Guard.Frostleaf;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.Projectiles.Guard.BladeRoutes;

// Use the actual Ice Queen projectile (348), including native AI, alpha pulse and native drawing.
// Only explicitly bound player shots receive friendly flags; hostile Ice Queen attacks stay untouched.
public sealed class FrostleafQueenWave : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) => entity.type == ProjectileID.FrostWave;
    internal bool Bound;
    private BladeRouteCombat.FrostleafAttack attack;
    private int age;

    internal static Projectile Spawn(Projectile source, Vector2 origin, Vector2 velocity, int damage,
        BladeRouteCombat.FrostleafAttack attack)
    {
        var shot = Projectile.NewProjectileDirect(source.GetSource_FromAI(), origin, velocity,
            ProjectileID.FrostWave, damage, source.knockBack, source.owner);
        var wave = shot.GetGlobalProjectile<FrostleafQueenWave>();
        wave.Bound = true;
        wave.attack = attack;
        shot.CritChance = source.CritChance; shot.timeLeft = 360;
        Configure(shot); shot.netUpdate = true;
        return shot;
    }
    private static void Configure(Projectile projectile)
    {
        projectile.friendly = true; projectile.hostile = false; projectile.npcProj = false;
        projectile.DamageType = DamageClass.Melee; projectile.penetrate = -1;
        projectile.tileCollide = false; projectile.usesLocalNPCImmunity = true; projectile.localNPCHitCooldown = -1;
    }
    public override bool PreAI(Projectile projectile)
    {
        if (Bound) Configure(projectile);
        return true;
    }
    public override void PostAI(Projectile projectile)
{ if (!Bound || projectile.numUpdates != 0) return; age++; if (!Main.dedServ && age % 6 == 0) { var dust = Dust.NewDustPerfect(projectile.Center, DustID.IceTorch, -projectile.velocity * .08f, 130, default, .7f); dust.noGravity = true; } }
    public override bool CanHitPlayer(Projectile projectile, Player target) => !Bound;
    public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Bound && Main.player[projectile.owner].HeldItem.ModItem is FrostleafAxe)
            BladeRouteCombat.FrostleafHit(Main.player[projectile.owner], target, attack);
    }
    public override bool PreDraw(Projectile projectile, ref Color lightColor)
{ return true; }
    public override void SendExtraAI(Projectile projectile, BitWriter bitWriter, BinaryWriter writer)
    {
        writer.Write(Bound);
        if (Bound) { writer.Write(projectile.CritChance); writer.Write(projectile.timeLeft); }
    }
    public override void ReceiveExtraAI(Projectile projectile, BitReader bitReader, BinaryReader reader)
    {
        Bound = reader.ReadBoolean();
        if (Bound) { projectile.CritChance = reader.ReadInt32(); projectile.timeLeft = reader.ReadInt32(); Configure(projectile); }
    }
}
