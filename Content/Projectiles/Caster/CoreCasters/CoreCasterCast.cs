using System;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Items.Weapons.Caster.CoreCasters;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.CoreCasters;

internal static class CoreCasterCast
{
    internal static bool Begin(Player owner, EntitySource_ItemUse_WithAmmo source, Vector2 velocity,
        Action<Vector2, Vector2> fire)
    {
        if (owner.whoAmI != Main.myPlayer) return false;
        Item item = owner.HeldItem;
        Vector2 aim = velocity.SafeNormalize(Vector2.UnitX * owner.direction);
        // Deployed operators have their own timed launch and their surrogate only exists during this call.
        if (OperatorWeaponRuntime.IsSurrogate(owner))
        {
            fire(owner.MountedCenter, aim);
            return false;
        }
        var pose = CoreCasterCadence.For(item.ModItem);
        bool rapid = item.useLimitPerAnimation > 1 || item.useAnimation <= 8;
        bool volcano = pose.Kind == CoreCasterKind.Eyjafjalla && rapid;
        if (volcano) aim = -Vector2.UnitY * owner.gravDir;
        int duration = Math.Clamp(owner.itemAnimationMax > 0 ? owner.itemAnimationMax : item.useAnimation, 2, 175);
        int key = rapid ? 0 : Math.Clamp((int)MathF.Round(pose.Release * duration / (float)pose.Duration), 1, duration - 1);
        owner.GetModPlayer<OperatorUse>().Schedule(key, () => fire(ClearTip(owner, owner.MountedCenter + aim * (pose.Reach + 10)), aim));
        return false;
    }

    private static Vector2 ClearTip(Player owner, Vector2 tip)
    {
        Vector2 start = owner.MountedCenter;
        if (Collision.CanHitLine(start, 1, 1, tip, 1, 1)) return tip;
        // Never spawn beyond the near face of an obstruction.
        for (int i = 3; i > 0; --i)
        {
            Vector2 near = Vector2.Lerp(start, tip, i * .25f);
            if (Collision.CanHitLine(start, 1, 1, near, 1, 1)) return near;
        }
        return start;
    }
}
