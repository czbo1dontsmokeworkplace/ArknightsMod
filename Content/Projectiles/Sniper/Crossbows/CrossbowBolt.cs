using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Projectiles.Sniper.Schwarz;

namespace ArknightsMod.Content.Projectiles.Sniper.Crossbows;

// All four wooden-arrow conversions use this class. ai[0]=palette, ai[1]=skill snapshot,
// ai[2]=Schwarz penetration count. No rendering reads the local player's current weapon/skill.
public sealed class CrossbowBolt : ModProjectile
{
    // The rendered core is selected per shot in CrossbowSignatureVfx (Schwarz/Pozemka use native art).
    public override string Texture => "Terraria/Images/MagicPixel";
    internal CrossbowKind Kind => (CrossbowKind)(int)Projectile.ai[0];
    private int age;
    private int returnTarget = -1;
    private ulong lastVisualHitTick = ulong.MaxValue;
    public override void SendExtraAI(BinaryWriter writer) => writer.Write(returnTarget);
    public override void ReceiveExtraAI(BinaryReader reader) => returnTarget = reader.ReadInt32();
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 24;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 10;
        Projectile.timeLeft = 600;
        Projectile.aiStyle = -1;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.arrow = Projectile.friendly = true;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = true;
        Projectile.penetrate = 1;
        Projectile.extraUpdates = 1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override void OnSpawn(IEntitySource source)
    {
        ConfigureBallistics();
        var data = Projectile.GetGlobalProjectile<CrossbowShotData>();
        data.Kind = (int)Kind;
        data.Skill = (int)Projectile.ai[1];
    }
    internal void ConfigureBallistics()
    {
        Projectile.extraUpdates = Kind == CrossbowKind.Schwarz ? 3 : Kind == CrossbowKind.Pozemka ? 2 : 1;
        if (Kind == CrossbowKind.Schwarz)
        {
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
        }
        if (Kind == CrossbowKind.Pozemka)
        {
            Projectile.penetrate = 1;
            Projectile.localNPCHitCooldown = -1;
        }
        if (Kind == CrossbowKind.Melanite) Projectile.penetrate = Projectile.ai[1] == 2 ? 8 : 6;
        if (Kind == CrossbowKind.Provence) Projectile.penetrate = 9;
        if (Kind == CrossbowKind.BluePoison) Projectile.penetrate = 2;
    }
    public override void AI()
    {
        Projectile.extraUpdates = Kind == CrossbowKind.Schwarz ? 3 : Kind == CrossbowKind.Pozemka ? 2 : 1;
        age++;
        if (Kind == CrossbowKind.Schwarz) Projectile.penetrate = -1;
        // The rose arrow ends on first impact; its separate blink strike never turns back.
        else if (Kind == CrossbowKind.Pozemka) { }
        else if (age >= 15 && Kind < CrossbowKind.Melanite) Projectile.velocity.Y = Math.Min(16f, Projectile.velocity.Y + .2f);
        if (Kind >= CrossbowKind.Melanite && age > 150) { Projectile.Kill(); return; }
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
        if (!Main.dedServ)
        {
            Color color = CrossbowVisuals.ColorFor(Kind);
            Lighting.AddLight(Projectile.Center, color.ToVector3() * .16f);
            CrossbowFlightVfx.Wake(Projectile, Kind);
            if (Kind == CrossbowKind.Schwarz && Projectile.ai[1] == 3 && Projectile.numUpdates == 0)
                SchwarzTerminalFlight.Emit(Projectile);
        }
    }
    public override bool? CanHitNPC(NPC target)
        => Kind == CrossbowKind.Pozemka && Projectile.ai[2] < 0f
            || Kind == CrossbowKind.Provence && Projectile.ai[1] == 2 && target.life > target.lifeMax * .8f
                && !ContractTarget(target) ? false : null;

    private static bool ContractTarget(NPC npc) =>
        global::ArknightsMod.Content.Contracts.ContractRun.Owns(npc.GetGlobalNPC<global::ArknightsMod.Content.Contracts.ContractNpc>().Encounter);

    private void UpdateRoseHoming()
    {
        // Zero means this arrow has never hit an enemy: do not acquire a target or steer.
        if (Projectile.ai[2] == 0f) return;
        // 3 updates per frame: thirty straight-flight updates equal ten game frames.
        // No second damage is allowed during the fly-through, even against another nearby NPC.
        if (Projectile.ai[2] < 0f)
        {
            Projectile.ai[2]++;
            if (Projectile.ai[2] == 0f) Projectile.ai[2] = 1f;
            return;
        }
        NPC target = returnTarget >= 0 && returnTarget < Main.maxNPCs ? Main.npc[returnTarget] : null;
        if (target == null || !target.CanBeChasedBy(Projectile) || target.DistanceSQ(Projectile.Center) > 1200f * 1200f)
            target = Projectile.FindTargetWithinRange(1200f, true);
        if (target == null) return;
        float speed = Projectile.velocity.Length();
        float desired = (target.Center - Projectile.Center).ToRotation();
        float angle = Projectile.velocity.ToRotation().AngleTowards(desired, .09f);
        Projectile.velocity = angle.ToRotationVector2() * speed;
    }
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Kind == CrossbowKind.Pozemka && projHitbox.Intersects(targetHitbox)) return true;
        float point = 0;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            Projectile.Center - Projectile.velocity, Projectile.Center, Kind == CrossbowKind.Schwarz ? 12f : 6f, ref point);
    }
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Kind == CrossbowKind.Schwarz)
            modifiers.SourceDamage *= CrossbowBallistics.PiercingMultiplier((int)Projectile.ai[2]);
        if (Kind == CrossbowKind.Melanite) modifiers.ArmorPenetration += Projectile.ai[1] == 2 ? 20 : 12;
        if (Kind == CrossbowKind.Provence)
        {
            modifiers.ArmorPenetration += 25;
            // Full-health contract waves still receive the normal bolt, without S2's execute bonus.
            if (Projectile.ai[1]==2 && target.life > target.lifeMax*.8f && ContractTarget(target))
                modifiers.SourceDamage /= CrossbowBranchSkills.DamageMultiplier(Kind,2);
        }
        if (Kind == CrossbowKind.Provence && Projectile.ai[1] == 1)
            modifiers.SourceDamage *= 1f + .6f * (1f - target.life / (float)Math.Max(1, target.lifeMax));
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if(Kind==CrossbowKind.Kroos)OperatorStroke.Flash(target.Center,Color.Gold,22);
        // Local contact feedback also runs on piercing hits. It cannot deal damage or spawn arrows.
        CrossbowSignatureVfx.Hit(Projectile, Kind);
        lastVisualHitTick = Main.GameUpdateCount;
        if (Kind == CrossbowKind.BluePoison) target.AddBuff(BuffID.Venom, 240);
        if (Kind == CrossbowKind.KroosAlter)
        {
            target.AddBuff(BuffID.Frostburn, 180);
            if (Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_OnHit(target), Projectile.Center, Vector2.Zero,
                    ModContent.ProjectileType<KroosNitrogenPocket>(), Math.Max(1, (int)(Projectile.damage * .18f)),
                    0f, Projectile.owner, Projectile.velocity.ToRotation());
        }
        if (Kind == CrossbowKind.Schwarz)
        {
            // Apply decay to the NEXT target, preserving precision instead of flooring damage every hit.
            Projectile.ai[2]++;
            Projectile.netUpdate = true;
        }
    }
    public override void OnKill(int timeLeft)
    {
        if (Kind != CrossbowKind.Schwarz && lastVisualHitTick != Main.GameUpdateCount)
            CrossbowVisuals.SpawnPulse(Projectile.GetSource_Death(), Projectile.Center,
                Projectile.velocity.SafeNormalize(Vector2.UnitX), Kind, false);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if(Kind is CrossbowKind.Schwarz or CrossbowKind.Provence)
        {
            Vector2 axis=Projectile.velocity.SafeNormalize(Vector2.UnitX);
            bool terminal=Kind==CrossbowKind.Schwarz && Projectile.ai[1]==3;
            Color beam=Kind==CrossbowKind.Provence?new Color(164,64,255):new Color(255,22,36);
            Vector2 mid=Projectile.Center-axis*50;
            if(terminal) StrikeLight.Ray(mid,axis.ToRotation(),163,41,new Color(18,2,12),.98f,true);
            StrikeLight.Ray(mid,axis.ToRotation(),141,terminal?22:9,beam,1,true);
            StrikeLight.Ray(mid,axis.ToRotation(),115,terminal?9:4,beam,.96f);
        }
        if (Kind == CrossbowKind.Schwarz && Projectile.ai[1] == 3)
        {
            // Keep the terminal skill artwork and layer the shared branch trail beneath it.
            KroosLegacyVfx.Draw(Projectile, Kind, null, false);
            SchwarzTerminalFlight.Draw(Projectile);
            return false;
        }
        if (Kind >= CrossbowKind.Melanite) { CrossbowBranchSkills.Draw(Projectile, Kind); return false; }
        CrossbowVisuals.DrawBolt(Projectile, Kind, age);
        return false;
    }
}
