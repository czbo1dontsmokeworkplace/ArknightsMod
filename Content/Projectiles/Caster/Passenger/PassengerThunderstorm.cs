using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons.Caster.Passenger;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Passenger;

public sealed class PassengerThunderstorm : ModProjectile
{
    internal const float Radius = 256f;
    private const int Lifetime = 240;
    private int Age => (int)Projectile.ai[1];
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.None;
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1000;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.friendly = false;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Lifetime;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        // 收起武器即撤去雷暴，防止切换别的装备后继续后台输出。
        if (!owner.active || owner.dead || owner.HeldItem.ModItem is not PassengerConductor || Age >= Lifetime)
        {
            Projectile.Kill();
            return;
        }

        Projectile.ai[1]++;
        if (Age == 1 && !Main.dedServ)
            SoundEngine.PlaySound(SoundID.Item122 with { Volume = .6f, Pitch = -.4f }, Projectile.Center);

        // 0、0.5、...、3.5 秒共八次，不把视觉裂纹的更新次数乘进伤害次数。
        if ((Age - 1) % 30 == 0 && Projectile.owner == Main.myPlayer)
            Strike(owner);

        if (!Main.dedServ) Lighting.AddLight(Projectile.Center, .42f, .25f, .06f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        ChainArt.Storm(Projectile.Center, Radius, Age, Lifetime, Projectile.identity);
        return false;
    }

    private void Strike(Player owner)
    {
        List<NPC> targets = new();
        HashSet<int> seen = new();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy(Projectile) || npc.Distance(Projectile.Center) > Radius
                || !PassengerTargeting.ClearPath(Projectile.Center, npc.Center)
                || !seen.Add(PassengerTargeting.EnemyIdentity(npc)))
                continue;
            targets.Add(npc);
        }
        int rank = Math.Clamp((int)Projectile.ai[0], 0, 9);
        float multiplier = rank == 9 ? 1.5f : 1f + rank * 0.05f;
        if (targets.Count == 0 || owner.HeldItem.ModItem is not PassengerConductor staff) return;
        NPC victim = targets[Main.rand.Next(targets.Count)];
        Vector2 bolt = victim.Center + new Vector2(Main.rand.Next(-46,47), -245);
        PassengerChainDischarge.Start(Projectile, staff, 3, bolt, victim,
            (int)MathF.Round(owner.GetWeaponDamage(owner.HeldItem) * multiplier));
    }
}
