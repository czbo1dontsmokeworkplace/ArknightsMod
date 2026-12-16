using System;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Renderers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Draws the same live player doll used by a deployed operator, beneath its rider.</summary>
public sealed class OperatorRideVisual : ModSystem
{
    private readonly ConditionalWeakTable<Player, RideVisual> riders = new();
    internal static readonly ConditionalWeakTable<Player, OperatorProfile> MountedPoses = new();

    private sealed class RideVisual
    {
        internal int OperatorId;
        internal Player Doll;
    }

    public override void Load()
    {
        if (!Main.dedServ)
            On_LegacyPlayerRenderer.DrawPlayerFull += DrawRider;
    }

    public override void Unload()
    {
        if (!Main.dedServ)
            On_LegacyPlayerRenderer.DrawPlayerFull -= DrawRider;
    }

    internal static float ArmRotation(Player doll) => -MathHelper.PiOver2 * doll.direction;

    private void DrawRider(On_LegacyPlayerRenderer.orig_DrawPlayerFull orig, LegacyPlayerRenderer renderer,
        Camera camera, Player rider)
    {
        if (rider.mount.Active && !rider.dead && !rider.invis && !rider.ShouldNotDraw &&
            MountLoader.GetMount(rider.mount.Type) is OperatorRide ride &&
            OperatorCatalog.TryGet(ride.OperatorId, out OperatorProfile profile))
        {
            RideVisual state = riders.GetValue(rider, static _ => new RideVisual());
            if (state.Doll == null || state.OperatorId != profile.Id)
            {
                state.OperatorId = profile.Id;
                state.Doll = OperatorVisual.Create(Mod, profile);
                MountedPoses.Add(state.Doll, profile);
            }

            Player doll = state.Doll;
            doll.direction = rider.direction;
            doll.gravDir = rider.gravDir;
            // The operator stays player-sized. Offset the rider behind the operator's shoulder.
            Vector2 feet = (doll.gravDir < 0f ? rider.Top : rider.Bottom) +
                new Vector2(doll.direction * 11f, -doll.gravDir * 2f);
            if (doll.gravDir < 0f)
                doll.Top = feet;
            else
                doll.Bottom = feet;
            doll.velocity = rider.velocity;
            doll.wet = rider.wet;
            doll.itemAnimation = doll.itemAnimationMax = doll.itemTime = doll.itemTimeMax = 0;
            doll.compositeFrontArm = doll.compositeBackArm = default;
            doll.PlayerFrame();
            doll.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, ArmRotation(doll));

            // Draw before the actual rider, outside its draw-cache pass; nested DrawPlayer
            // calls from ModMount.Draw would clear the shared camera renderer's layer cache.
            renderer.DrawPlayer(camera, doll, doll.position, 0f, Vector2.Zero);
        }

        orig(renderer, camera, rider);
    }
}

/// <summary>Uses the signature weapon's already registered item texture, under the front hand.</summary>
public sealed class OperatorRideHeldWeaponLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new BeforeParent(PlayerDrawLayers.ArmOverItem);

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) =>
        drawInfo.shadow == 0f && OperatorRideVisual.MountedPoses.TryGetValue(drawInfo.drawPlayer, out _);

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player doll = drawInfo.drawPlayer;
        if (!OperatorRideVisual.MountedPoses.TryGetValue(doll, out OperatorProfile profile))
            return;

        Main.instance.LoadItem(profile.WeaponType);
        Texture2D weapon = TextureAssets.Item[profile.WeaponType].Value;
        Vector2 hand = doll.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,
            OperatorRideVisual.ArmRotation(doll)) - Main.screenPosition;
        Vector2 grip = new(weapon.Width * .34f, weapon.Height * .66f);
        SpriteEffects effects = SpriteEffects.None;
        if (doll.direction < 0)
        {
            grip.X = weapon.Width - grip.X;
            effects |= SpriteEffects.FlipHorizontally;
        }
        if (doll.gravDir < 0f)
        {
            grip.Y = weapon.Height - grip.Y;
            effects |= SpriteEffects.FlipVertically;
        }
        // Existing spear inventory sprites point top-right along a 45-degree axis.
        // This compensating turn is fixed, so the tip never follows mouse, slope, or gait.
        float angle = MathHelper.PiOver4 * doll.direction * doll.gravDir;
        // Keep the signature item's actual held dimensions; it is not an inventory icon.
        float scale = ContentSamples.ItemsByType.TryGetValue(profile.WeaponType, out Item item)
            ? item.scale : 1f;
        drawInfo.DrawDataCache.Add(new DrawData(weapon, hand.Floor(), null, drawInfo.colorArmorBody,
            angle, grip, scale, effects, 0));
    }
}
