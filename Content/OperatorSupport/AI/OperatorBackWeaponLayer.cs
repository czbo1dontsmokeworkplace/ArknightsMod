using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

// Set only during a field operator's synchronous DrawPlayer call. Normal players,
// portraits and mount dolls never enter this rendering context.
public sealed class OperatorCarryDrawState : ModPlayer
{
    internal bool FieldDraw;
    internal bool DrawBack;
    internal bool DrawHands;
    internal bool DrawReady;
    internal Item Signature;
    internal float SignatureScale;

    public override void HideDrawLayers(PlayerDrawSet drawInfo)
    {
        if (!FieldDraw) return;
        if (!DrawHands) PlayerDrawLayers.HeldItem.Hide();
        // A separately installed WeaponOut Lite would otherwise render the same
        // idle item on our surrogate as well as on real players. Scope this to
        // our dolls and leave its visuals for actual players untouched.
        if (ModLoader.TryGetMod("WeaponOutLite", out var weaponOut)
            && weaponOut.TryFind<PlayerDrawLayer>("WeaponOutItemHeldLayer", out var idleLayer))
            idleLayer.Hide();
    }
}

// Like WeaponOut, separate the resting weapon from the game's ordinary held-item
// and holdout paths. Draw behind the torso rather than painting over the arms.
public sealed class OperatorBackWeaponLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new Between(PlayerDrawLayers.HairBack, PlayerDrawLayers.BackAcc);

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) =>
        drawInfo.drawPlayer.TryGetModPlayer(out OperatorCarryDrawState carry)
        && carry.FieldDraw && carry.DrawBack && carry.Signature is { IsAir: false };

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player player = drawInfo.drawPlayer;
        var carry = player.GetModPlayer<OperatorCarryDrawState>();
        Item weapon = carry.Signature;
        Main.GetItemDrawFrame(weapon.type, out Texture2D texture, out Rectangle frame);

        float gravity = player.gravDir < 0f ? -1f : 1f;
        bool horizontal = weapon.useStyle == ItemUseStyleID.Shoot && frame.Width > frame.Height * 1.30f;
        float angle = (horizontal ? .76f : .16f) * player.direction * gravity;
        Vector2 back = new(-9f * player.direction, -5f * gravity);
        Vector2 center = drawInfo.Position + (player.MountedCenter - player.position)
            + back.RotatedBy(player.bodyRotation) - Main.screenPosition;
        var flip = player.direction > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (gravity < 0f) flip |= SpriteEffects.FlipVertically;
        drawInfo.DrawDataCache.Add(new DrawData(texture, center, frame, weapon.GetAlpha(drawInfo.colorArmorBody),
            angle + player.bodyRotation, frame.Size() * .5f, carry.SignatureScale, flip));
    }
}

// Some weapons park a native aiming projectile even while completely at rest.
// Hide only its renderer on the virtual operator; its real AI keeps running.
public sealed class OperatorIdleWeaponProjectile : GlobalProjectile
{
    public override bool PreDraw(Projectile projectile, ref Color lightColor) =>
        !OperatorWeaponRuntime.HideIdleCarryProjectile(projectile);
}

// Alert pose draws the actual held item's frame without invoking item use or any weapon AI.
public sealed class OperatorReadyWeaponLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new Between(PlayerDrawLayers.SolarShield, PlayerDrawLayers.ArmOverItem);
    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) =>
        drawInfo.drawPlayer.TryGetModPlayer(out OperatorCarryDrawState carry) &&
        carry.FieldDraw && carry.DrawReady && carry.Signature is { IsAir: false };

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player doll = drawInfo.drawPlayer;
        var carry = doll.GetModPlayer<OperatorCarryDrawState>();
        Item item = carry.Signature;
        Main.GetItemDrawFrame(item.type, out Texture2D texture, out Rectangle frame);
        float gravity = doll.gravDir < 0f ? -1f : 1f;
        bool longGun = item.useStyle == ItemUseStyleID.Shoot && frame.Width > frame.Height * 1.30f;
        Vector2 position = drawInfo.Position + (doll.MountedCenter - doll.position) +
            new Vector2(doll.direction * 13f, gravity * 3f) - Main.screenPosition;
        var flip = doll.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (gravity < 0) flip |= SpriteEffects.FlipVertically;
        float angle = (longGun ? .17f : .59f) * doll.direction * gravity;
        Vector2 grip = new(frame.Width * (doll.direction > 0 ? .29f : .71f), frame.Height * .53f);
        drawInfo.DrawDataCache.Add(new DrawData(texture, position, frame, item.GetAlpha(drawInfo.colorArmorBody),
            angle, grip, carry.SignatureScale, flip));
    }
}
