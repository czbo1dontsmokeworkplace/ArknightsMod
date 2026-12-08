using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class TideEchoCharm : TideItem
{
    public override bool IsLoadingEnabled(Mod mod) => false;
    protected override string IconArt => "TideHarpoon";
    public override void SetDefaults()
    {
        Item.width = Item.height = 28;
        Item.accessory = true;
        Item.rare = ItemRarityID.Red;
        Item.value = Item.sellPrice(gold: 12);
    }
    public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<TideEchoPlayer>().Source = Item;
}

public sealed class SlipstreamPin : TideItem
{
    public override bool IsLoadingEnabled(Mod mod) => false;
    protected override string IconArt => "TideRay";
    public override void SetDefaults()
    {
        Item.width = Item.height = 28;
        Item.accessory = true;
        Item.rare = ItemRarityID.Red;
        Item.value = Item.sellPrice(gold: 12);
    }
    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        var tide = player.GetModPlayer<IsharmlaPlayer>();
        tide.SlipstreamEquipped = true;
        tide.SlipstreamVisual |= !hideVisual;
    }
}

public sealed class SlipstreamWingTuning : GlobalItem
{
    public override void VerticalWingSpeeds(Item item, Player player, ref float ascentWhenFalling,
        ref float ascentWhenRising, ref float maxCanAscendMultiplier, ref float maxAscentMultiplier, ref float constantAscend)
    {
        if (!player.GetModPlayer<IsharmlaPlayer>().SlipstreamEquipped || !IsharmlaPlayer.CanSlipstream(player)) return;
        ascentWhenFalling *= 1.50f;
        ascentWhenRising *= 1.45f;
        maxCanAscendMultiplier *= 1.36f;
        maxAscentMultiplier *= 1.36f;
        constantAscend *= 1.32f;
    }
}

public sealed class TideEchoPlayer : ModPlayer
{
    internal Item Source;
    internal const int Cooldown = 90, BaseDamage = 175;
    private int remaining;
    public override void ResetEffects() => Source = null;
    public override void PostUpdateEquips() { if (remaining > 0) remaining--; }
    public override void UpdateDead() => remaining = Cooldown;
    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => Echo(target, damageDone);
    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (proj.ModProjectile is not TideEchoHarpoon) Echo(target, damageDone);
    }

    private void Echo(NPC target, int damageDone)
    {
        if (Source == null || Player.whoAmI != Main.myPlayer || Player.dead || remaining > 0 || damageDone <= 0 ||
            !target.CanBeChasedBy(Player)) return;
        Vector2 difference = target.Center - Player.MountedCenter;
        if (difference.LengthSquared() > 760f * 760f) return;
        Vector2 axis = difference.SafeNormalize(Vector2.UnitX * Player.direction);
        int damage = Math.Max(1, (int)Player.GetTotalDamage(DamageClass.Generic).ApplyTo(BaseDamage));
        int slot = Projectile.NewProjectile(Player.GetSource_Accessory(Source), Player.MountedCenter + axis * 14f,
            axis * 18f, ModContent.ProjectileType<TideEchoHarpoon>(), damage, 1.5f, Player.whoAmI, target.whoAmI);
        if (slot < Main.maxProjectiles) remaining = Cooldown;
    }
}

public sealed class TideEchoHarpoon : ModProjectile
{
    public override string Texture => Isharmla.Root + "TideHarpoon";
    public override void SetDefaults()
    {
        Projectile.width = 20;
        Projectile.height = 16;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Generic;
        Projectile.scale = .55f;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = true;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 51;
    }

    public override void AI()
    {
        int targetIndex = (int)Projectile.ai[0];
        if (Projectile.timeLeft > 27 && (uint)targetIndex < Main.maxNPCs)
        {
            NPC target = Main.npc[targetIndex];
            Vector2 axis = target.Center - Projectile.Center;
            if (target.CanBeChasedBy(Projectile) && axis.LengthSquared() > 28 * 28)
                Projectile.velocity = Projectile.velocity.ToRotation().AngleTowards(axis.ToRotation(), .043f).ToRotationVector2() * 18f;
        }
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (!Main.dedServ) IsharmlaNativeWake.Shot(Projectile.Center, Projectile.velocity, 51 - Projectile.timeLeft, Projectile.identity, dense: true);
    }
}
