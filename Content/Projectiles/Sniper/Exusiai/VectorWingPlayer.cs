using ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Exusiai;

// The cosmetic belongs to the player, not the weapon's holdout or any armor set.
public sealed class VectorWingPlayer : ModPlayer
{
    private VectorWingMotion wings;
    public VectorWingPose Pose => wings?.Pose ?? default;

    private Projectile FindVectorHoldout()
    {
        int held = ModContent.ProjectileType<ExusiaiVectorHoldout>();
        foreach (Projectile projectile in Main.ActiveProjectiles)
            if (projectile.owner == Player.whoAmI && projectile.type == held &&
                (int)projectile.ai[0] == Player.selectedItem)
                return projectile;
        return null;
    }

    public override void PostUpdate()
    {
        if (Main.dedServ) return;
        if (!Player.active || Player.dead) { wings = null; return; }

        var gun = Player.HeldItem.ModItem as ExusiaiVector;
        bool local = Player.whoAmI == Main.myPlayer;
        Projectile holdout = gun != null && !local ? FindVectorHoldout() : null;
        bool enabled = gun != null && (local ? gun.Mode(Player) > 0 : holdout?.ai[2] > 0);
        if (!enabled && wings == null) return;

        // While the Vector is held, take facing from the same aim as its holdout
        // instead of sampling the movement direction before the holdout's update.
        var input = VectorWingInput.From(Player);
        if (gun != null)
        {
            float aimX = local ? Main.MouseWorld.X - Player.MountedCenter.X : holdout?.velocity.X ?? 0f;
            if (aimX != 0f) input = input with { Direction = aimX < 0f ? -1 : 1 };
        }
        wings ??= new();
        wings.Step(input, enabled);
        VectorVisualEffects.Wings(Player, 3, wings.Pose);
        if (!enabled && Pose.Presence <= .001f) wings = null;
    }

    public override void UpdateDead() => wings = null;
    public override void PlayerDisconnect() => wings = null;
}

public sealed class VectorWingLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new BeforeParent(PlayerDrawLayers.Wings);

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player player = drawInfo.drawPlayer;
        if (drawInfo.shadow != 0 || player.dead || player.invis) return;
        VectorWingPose pose = player.GetModPlayer<VectorWingPlayer>().Pose;
        // Terraria has already applied gfxOffY and the mount's horizontal draw offset to
        // drawInfo.Position. Applying gfxOffY again doubles its step/landing correction.
        // Snap this shared anchor once, like the torso, while leaving feather motion subpixel.
        Vector2 center = drawInfo.Center - Main.screenPosition;
        center = new Vector2((int)center.X, (int)center.Y);

        VectorArt.CollectWings(drawInfo.DrawDataCache, center, player.direction, pose, player.HeldItem.ModItem is ExusiaiVector);
    }
}
