using System;
using System.Collections.Generic;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Defender;

public sealed class DefenderElectron : ModProjectile
{
    private int struck = -1;
    private string emitter;
    private Color tracer = new(115, 210, 255);
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Bullet;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = 1;
        Projectile.extraUpdates = 1;
        Projectile.timeLeft = 100;
    }
    public override void AI()
    {
        if (Projectile.localAI[1]++ == 0 && ContentSamples.ItemsByType.TryGetValue((int)Projectile.ai[1], out var source))
        {
            emitter = source.ModItem?.Name;
            tracer = DefenderRules.Color(source);
            if (emitter == "JessicaLiberatedGun") Projectile.penetrate = 2;
        }
        Projectile.GetGlobalProjectile<ArtsProjectileMarker>().IsArtsDamage = true;
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (Main.dedServ) return;
        if (Projectile.timeLeft % 5 == 0)
            DefenderSkillVisuals.Burst(Projectile.Center, tracer, 1);
        Lighting.AddLight(Projectile.Center, tracer.ToVector3() * .62f);
        if (emitter == "LiskarmPistol" && Main.rand.NextBool(3))
        {
            Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Electric, -Projectile.velocity * .1f, 120, default, .65f);
            d.noGravity = true;
        }
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        struck = target.whoAmI;
        DefenderSentinelImpact.Hit(Projectile, target);
        target.AddBuff(BuffID.Electrified, 180);
        if (Terraria.ID.ContentSamples.ItemsByType.TryGetValue((int)Projectile.ai[1], out var source)) {
            if (source.ModItem?.Name == "BlitzPistol") target.AddBuff(BuffID.Slow, 90);
            if (source.ModItem?.Name == "MechanistGun") target.AddBuff(BuffID.Ichor, 180);
        }
    }
    public override void OnKill(int timeLeft)
    {
        if (Projectile.owner == Main.myPlayer && Projectile.ai[0] == 2f)
            DefenderSkillArea.Spawn(Main.player[Projectile.owner], Projectile.Center, Projectile.damage, 70f, DefenderAreaKind.Impact, sourceItemType: (int)Projectile.ai[1], crit: Projectile.CritChance);
        if (Projectile.owner == Main.myPlayer && Projectile.ai[0] == 1f)
            DefenderPulse.Spawn(Main.player[Projectile.owner], Projectile.Center, Projectile.damage, 125, true, struck, Projectile.CritChance);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 tip = Projectile.Center;
        Vector2 axis = Projectile.rotation.ToRotationVector2();
        switch (emitter)
        {
            case "MechanistGun":
                OperatorStroke.Prism(tip - axis * 18f, tip, tracer, 3.2f, .95f);
                break;
            case "LiskarmPistol":
                Vector2 normal = new(-axis.Y, axis.X);
                Vector2 bend = tip - axis * 13f + normal * (Projectile.timeLeft % 4 < 2 ? 3 : -3);
                OperatorStroke.Line(tip - axis * 28f, bend, tracer, 2.5f);
                OperatorStroke.Line(bend, tip, tracer, 2.5f);
                OperatorStroke.Line(tip - axis * 13f, tip, Color.White, 1.2f);
                break;
            default:
                float length = emitter == "JessicaLiberatedGun" ? 38f : emitter == "BlitzPistol" ? 24f : 16f;
                OperatorStroke.Line(tip - axis * length, tip, tracer, 3f, .75f);
                OperatorStroke.Line(tip - axis * length * .5f, tip, Color.White, 1.4f);
                break;
        }
        return false;
    }
}

public sealed class DefenderPulse : ModProjectile
{
    private readonly HashSet<int> hitGroups = new();
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Grenade;
    internal static void Spawn(Player owner, Vector2 center, int damage, float radius, bool arts, int ignore = -1, int crit = -1)
    {
        int i = Projectile.NewProjectile(owner.GetSource_ItemUse(owner.HeldItem), center, Vector2.Zero,
            ModContent.ProjectileType<DefenderPulse>(), damage, 9f, owner.whoAmI, radius, arts ? 1 : 0, ignore + 1);
        if (Main.projectile.IndexInRange(i)) Main.projectile[i].CritChance = crit >= 0 ? crit : owner.GetWeaponCrit(owner.HeldItem);
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.friendly = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.timeLeft = 20;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Projectile.timeLeft >= 18;
    public override bool? CanHitNPC(NPC target)
    {
        int group = target.realLife >= 0 ? target.realLife : target.whoAmI;
        int ignored = (int)Projectile.ai[2] - 1;
        int ignoredGroup = Main.npc.IndexInRange(ignored) && Main.npc[ignored].realLife >= 0 ? Main.npc[ignored].realLife : ignored;
        return group == ignoredGroup || hitGroups.Contains(group) ? false : null;
    }
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Vector2.DistanceSquared(Projectile.Center, Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight())) <= Projectile.ai[0] * Projectile.ai[0]
        && Collision.CanHitLine(Projectile.Center, 1, 1, targetHitbox.Center.ToVector2(), 1, 1);
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        hitGroups.Add(target.realLife >= 0 ? target.realLife : target.whoAmI);
        if (Projectile.ai[1] == 1) target.AddBuff(BuffID.Electrified, 180);
    }
    public override void AI()
    {
        bool arts = Projectile.ai[1] == 1;
        Projectile.DamageType = arts ? DamageClass.Magic : DamageClass.Melee;
        Projectile.GetGlobalProjectile<ArtsProjectileMarker>().IsArtsDamage = arts;
        if (Projectile.localAI[0]++ != 0 || Main.dedServ) return;
        for (int i = 0; i < 28; i++)
        {
            Vector2 v = (MathHelper.TwoPi * i / 28).ToRotationVector2();
            Dust d = Dust.NewDustPerfect(Projectile.Center + v * Projectile.ai[0] * .25f,
                arts ? DustID.Electric : DustID.Stone, v * 5f, 100, default, 1.1f);
            d.noGravity = true;
        }
        SoundEngine.PlaySound(arts ? SoundID.Item93 : SoundID.Item14, Projectile.Center);
    }
    public override bool PreDraw(ref Color lightColor) => false;
}
