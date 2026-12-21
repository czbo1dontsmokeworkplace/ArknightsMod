using ArknightsMod.Content.Projectiles.Caster.Leizi;
using ArknightsMod.Content.Items.Weapons.Caster.Passenger;
using ArknightsMod.Content.Projectiles.Caster.Passenger;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Pudding;

/// <summary>保留惊蛰的实体命中与异客的确定性选敌；飞行和弹跳使用布丁独立的视觉入口。</summary>
public sealed class PuddingFlyingDischarge : LeiziFlyingDischarge
{
    internal override LightningPalette Palette => LightningPalette.Pudding;
    internal override float VisualSize => 0.72f;
    internal override int ChainProjectileType => ModContent.ProjectileType<PuddingChainDischarge>();
    internal override int ChainTargetLimit => ChainArtsVfx.TargetCount;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 20;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override bool? CanHitNPC(NPC target) =>
        Projectile.ai[2] == target.whoAmI + 1 ? false : base.CanHitNPC(target);

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.ai[0] != 2)
        {
            base.OnHitNPC(target, hit, damageDone);
            return;
        }
        // S2 replaces the instant chain with up to three physical re-launches from the hit.
        OperatorStroke.Flash(Projectile.Center, Color.Cyan);
        if (!target.boss && target.knockBackResist > 0 && target.realLife < 0)
            target.AddBuff(ModContent.BuffType<global::ArknightsMod.Content.Buffs.PassengerCurrentSlow>(), 30);
        if (Projectile.owner != Main.myPlayer || Projectile.ai[1] >= 3) return;
        NPC next = null;
        float range = PassengerConductor.JumpRange * PassengerConductor.JumpRange;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy() || PassengerTargeting.EnemyIdentity(npc) == PassengerTargeting.EnemyIdentity(target)) continue;
            float d = npc.DistanceSQ(Projectile.Center);
            if (d < range) { range = d; next = npc; }
        }
        if (next == null) return;
        Vector2 direction = (next.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, direction * SpeedPerUpdate,
            Type, Projectile.damage, Projectile.knockBack, Projectile.owner, 2, Projectile.ai[1] + 1, target.whoAmI + 1);
    }

    protected override void EmitFlightVisuals(Vector2 start, Vector2 end, float scale, int phase)
    {
        ChainArtsVfx.Flight(start, end, scale, phase, Projectile.identity * 397 + phase * 13, Palette, 3);
        PuddingVisuals.Flight(start, end, scale, phase);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 v = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        OperatorStroke.Prism(Projectile.Center - v * 38, Projectile.Center + v * 5, Color.Cyan, 3.4f, .92f);
        return false;
    }
}

public sealed class PuddingChainDischarge : PassengerChainDischarge
{
    internal override LightningPalette Palette => LightningPalette.Pudding;
    protected override float VisualSize => 0.72f;
    protected override bool AllowRepeatTargets => Projectile.ai[0] >= 1.39f;

    protected override void BeginHopVisuals(Vector2 start, Vector2 end, float scale,
        float nodeIntensity, int seed, int hop, bool targetNode)
    {
        ChainArtsVfx.Hop(start, end, scale, nodeIntensity, seed, 3, Palette, targetNode);
        PuddingVisuals.BeginHop(start, end, scale, seed, targetNode);
        if (targetNode)
            PassengerLightningVisuals.PrepareImpact(end, nodeIntensity, seed, Palette);
        if (hop > 0 && targetNode)
            PassengerLightningVisuals.JumpAccent(start, end, nodeIntensity, seed, Palette);
    }

    protected override void AdvanceHopVisuals(Vector2 start, Vector2 end, float scale, int phase)
    {
        PassengerLightningVisuals.EmitSpan(start, end, scale, phase, Palette);
        PuddingVisuals.AdvanceHop(start, end, scale, phase);
    }

    protected override void ImpactHopVisuals(Vector2 end, float intensity, int seed,
        bool firstHop, bool collided)
    {
        ChainArtsVfx.Impact(end, intensity, 3, Palette);
        PassengerLightningVisuals.Burst(end, intensity * .65f, seed, Palette);
        PuddingVisuals.Impact(end, intensity, seed, firstHop);
        if (collided)
            PassengerLightningVisuals.ElectricImpactDust(end, intensity, firstHop, Palette);
    }
}
