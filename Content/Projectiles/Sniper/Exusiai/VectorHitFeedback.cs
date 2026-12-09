using ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;
using ArknightsMod.Content.Projectiles.Guard.Reaper.Phoenix;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Exusiai;

// Tag actual rounds from the Vector, including bullets it leaves unconverted.
// Check the skill at contact time, not at launch, and never shake for tile impacts
// or for a shot delivered by another player.
public sealed class VectorHitFeedback : GlobalProjectile
{
    private ExusiaiVector sourceWeapon;
    public override bool InstancePerEntity => true;

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        sourceWeapon = !Main.dedServ && projectile.owner == Main.myPlayer
            && source is EntitySource_ItemUse_WithAmmo { Item.ModItem: ExusiaiVector weapon }
            ? weapon : null;
    }

    public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (sourceWeapon == null || Main.dedServ || projectile.owner != Main.myPlayer || damageDone <= 0)
            return;

        Player owner = Main.LocalPlayer;
        if (!owner.active || owner.dead || !ReferenceEquals(owner.HeldItem.ModItem, sourceWeapon)
            || sourceWeapon.Mode(owner) == 0)
            return;

        owner.GetModPlayer<VectorHitFeedbackPlayer>().TryShake(target.Center);
    }
}

public sealed class VectorHitFeedbackPlayer : ModPlayer
{
    private ulong nextShake;

    public override void OnEnterWorld() => nextShake = 0;

    internal void TryShake(Vector2 position)
    {
        ulong tick = Main.GameUpdateCount;
        if (tick < nextShake) return;
        // The imported pulse is only 0.6 pixels for 3 ticks. No stacking
        // from simultaneous skill lanes or high-rate piercing ammunition.
        nextShake = tick + 6;
        PhoenixFx.Burst("shake.player.weapon.45.impact", position, Vector2.UnitX);
    }
}
