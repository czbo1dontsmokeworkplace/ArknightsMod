using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons.Endfield.Arsenal;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Sword = ArknightsMod.Content.Items.Weapons.Endfield.Hrafn.Hrafn;

namespace ArknightsMod.Content.Projectiles.Endfield.Hrafn;

// The back-mounted sword is cosmetic. FieldSlash owns the swing and its hitbox.
public sealed class Hrafn_Projectile : ModProjectile
{
    public override string LocalizationCategory => "Projectiles.FieldBlades";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.timeLeft = 4;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.netImportant = true;
        Projectile.hide = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void AI()
    {
        var player = Main.player[Projectile.owner];
        if (!player.active || player.dead || player.HeldItem.ModItem is not Sword)
        {
            Projectile.Kill();
            return;
        }
        Projectile.Center = player.MountedCenter;
        Projectile.timeLeft = 4;
    }

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs,
        List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) => behindNPCs.Add(index);

    public override bool PreDraw(ref Color lightColor)
    {
        var p = Main.player[Projectile.owner];
        if (p.invis || p.HeldItem.ModItem is not Sword || p.itemAnimation > 0 ||
            p.ownedProjectileCounts[ModContent.ProjectileType<FieldSlash>()] > 0 ||
            p.GetModPlayer<BladePlayer>().State(true).Active > 0) return false;

        Vector2 grip = p.MountedCenter - Main.screenPosition + new Vector2(-5 * p.direction, 12 * p.gravDir + p.gfxOffY);
        Vector2 axis = new(-.79f * p.direction, -.61f * p.gravDir);
        BladeArt.DrawHrafn(TextureAssets.Projectile[Type].Value, grip, axis.ToRotation(), 65,
            Color.Lerp(lightColor, Color.White, .4f), p.direction * p.gravDir < 0);
        return false;
    }
}
