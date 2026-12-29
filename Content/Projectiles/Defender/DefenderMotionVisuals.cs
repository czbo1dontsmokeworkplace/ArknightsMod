using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Defender;

public sealed partial class DefenderHoldout
{
    private void DrawMeleeWeapon(Player p, Texture2D tex, string path, Color light)
    {
        if (Attacking && IsChain)
        {
            Vector2 delta = hitEnd - hand;
            Vector2 segment = hand;
            float sag = MathHelper.Clamp((72 - delta.Length()) * .32f, 0f, 11f);
            for (int i = 1; i <= 12; i++)
            {
                float t = i / 12f;
                Vector2 end = hand + delta * t + Vector2.UnitY * (4 * t * (1 - t) * sag * p.gravDir);
                ArtsPulse.Line(segment, end, 4, new Color(25, 26, 37), 1, true);
                ArtsPulse.Line(segment, end, i % 2 == 0 ? 2 : 1, motion == Motion.Hook ? ArtsPulse.Ice : Color.Silver, .86f, true);
                segment = end;
            }
            Main.EntitySpriteDraw(tex, hitEnd - Main.screenPosition, null, light, delta.ToRotation(),
                tex.Size() * .5f, 1f, SpriteEffects.None);
            return;
        }
        if (Attacking && motion == Motion.SawArm)
        {
            ArtsPulse.Line(hand, hitEnd, 12, new Color(34, 38, 46), 1, true);
            ArtsPulse.Line(hand, hitEnd, 7, Color.Orange, 1, true);
            for (int j = 0; j < 12; j++)
            {
                float a = phase * 20 * p.direction + j * MathHelper.TwoPi / 12;
                ArtsPulse.Line(hitEnd, hitEnd + a.ToRotationVector2() * 14, 7, Color.SlateGray, 1, true);
                ArtsPulse.Line(hitEnd + a.ToRotationVector2() * 11, hitEnd + (a + .24f).ToRotationVector2() * 18, 4, Color.Silver, 1, true);
            }
            StrikeLight.Ring(hitEnd, 10, phase * 12, 1, Color.Orange, .88f);
            return;
        }

        float length = DefenderRules.WeaponLength(p.HeldItem);
        if (!path.Contains("/Equipment/"))
        {
            shield.DrawMainWeapon(p, tex, hand, bladeRotation, light, length);
            return;
        }
        var effects = p.direction < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Main.EntitySpriteDraw(tex, hand - Main.screenPosition, null, light, bladeRotation,
            new Vector2(tex.Width * .15f, tex.Height * .5f), (length - 12f) / (.85f * tex.Width), effects);
    }

    // Source pixels describe the silhouette, not its reach. A carried shield hangs
    // beside the torso. Blocks, shield strikes and cast effects share their pivot.
    private void DrawEquipmentShield(Player p, Texture2D tex)
    {
        string name = p.HeldItem.ModItem.Name;
        Vector2 center = Projectile.Center;
        float angle = Projectile.rotation;
        float height = 42f;
        bool raised = Guarding || p.GetModPlayer<EunectesDashPlayer>().Dashing || (Attacking && (IsShieldStrike || IsDevice))
            || (name == "BubbleMaul" && DefenderRules.Skill(p, 1));
        if (!raised)
        {
            // Liskarm sights above the viewport. Blitz turns the flash array
            // sideways. The artillery shields sit behind the recoil path.
            (float dx, float dy, float tilt, float size) = name switch
            {
                "BlitzPistol" when MainWeaponInHands => (3f, 7f, -1.27f, 34f),
                "LiskarmPistol" when MainWeaponInHands => (4f, 5f, .12f, 30f),
                "FirewhistleLauncher" => (-12f, 2f, .08f, 36f),
                "AshlockLauncher" or "JessicaLiberatedGun" => (-13f, 2f, -.08f, 36f),
                "BisonShield" or "HoshigumaBlazingBlade" => (-11f, 2f, -.11f, 34f),
                "YuBlade" or "SanbyBlade" => (-13f, 4f, 0f, 34f),
                _ => (-12f, 1f, -.08f, 38f)
            };
            center = p.MountedCenter + new Vector2(dx * p.direction, dy * p.gravDir);
            angle = tilt * p.direction * p.gravDir;
            height = size;
        }
        else if (Attacking && IsShieldStrike)
        {
            // Keep the lower edge clear as the arm draws back before impact.
            float push = MathHelper.Clamp((Vector2.Distance(p.MountedCenter, center) - 9f) / 20f, 0, 1);
            center.Y -= (1f - push) * 5f * p.gravDir;
            height = MathHelper.Lerp(34f, 42f, push);
        }
        float scale = Math.Min(1f, height / tex.Height);
        var flip = p.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (p.gravDir < 0) flip |= SpriteEffects.FlipVertically;
        Main.spriteBatch.Draw(tex, center - Main.screenPosition, null, Color.White, angle,
            tex.Size() * .5f, new Vector2(Guarding ? scale * .8f : scale, scale), flip, 0f);
    }

    private void DrawShieldEffect(Player p)
    {
        Color color = DefenderRules.Color(p.HeldItem);
        if (motion == Motion.Spin)
        {
            for (int j = 0; j < 3; j++)
                ArtsPulse.Arc(Projectile.Center, Projectile.rotation + 2.094f * j, 23, 1.5f, 5,
                    Color.OrangeRed, Color.White, .85f * extension);
            return;
        }
        if (!contact) return;
        Vector2 axis = aim.ToRotationVector2(), normal = new(-axis.Y, axis.X);
        if (IsShieldStrike)
        {
            float power = .62f * (1f - Ease(phase, beat, beat + .13f));
            ArtsPulse.Arc(Projectile.Center, aim, 19 + 8 * phase, 2.05f, 6f, color, Color.White, power);
            for (int j = -1; j <= 1; j++)
            {
                Vector2 end = hitEnd + normal * (j * 11);
                ArtsPulse.Line(end - axis * (35 - Math.Abs(j) * 8), end, 2, color, power);
            }
        }
        if (motion is Motion.Horn or Motion.Keys)
        {
            for (int j = 0; j < 3; j++)
                ArtsPulse.Arc(hitStart, aim, 12 + j * 10 + 10 * extension, 1.5f, 3, color, Color.LightYellow, .83f * extension);
        }
        if (motion is Motion.Tome or Motion.Vent)
        {
            Color tint = motion == Motion.Tome ? new Color(193, 83, 255) : new Color(255, 122, 43);
            Vector2 muzzle = hitStart + axis * 10;
            ArtsPulse.Mask("StarCore", muzzle, new Vector2(39, 31), aim, tint, extension);
            ArtsPulse.Line(muzzle, hitEnd, 6, tint, .68f);
            if (motion == Motion.Tome)
                StrikeLight.Ring(muzzle, 13, phase * 6, .55f, tint, .92f);
            else
                for (int j = -2; j <= 2; j++)
                    ArtsPulse.Line(muzzle, hitEnd + j * normal * 5, 2, Color.Orange, .61f);
        }
    }

    private void DrawMotionEffect(Player p)
    {
        Vector2 blade = bladeRotation.ToRotationVector2(), normal = new(-blade.Y, blade.X);
        if (motion == Motion.Drill)
        {
            // Sliding ridges show axial rotation without spinning the whole tool.
            for (int i = 0; i < 6; i++)
            {
                float spin = phase * 40 + i * 1.42f;
                Vector2 center = hitEnd - blade * (10 + 7 * i) + normal * (4 * MathF.Sin(spin));
                ArtsPulse.Line(center - blade * 3 - normal * 2, center + blade * 2 + normal * 3, 2, Color.LightYellow, .53f);
            }
            if (contact)
                OperatorTextureEffects.Glow(hitEnd, 19f, Color.Orange, .63f * extension);
        }
        else if (motion == Motion.Spear && contact)
            ArtsPulse.Arc(hand, bladeRotation, 68, .73f, 12, ArtsPulse.Ice, Color.White, .86f);
        else if (motion == Motion.Serve)
            ArtsPulse.Arc(hand, bladeRotation, 37, 1.28f, 7, Color.OrangeRed, Color.Gold, extension);
        else if (p.HeldItem.ModItem?.Name == "NianWeapon")
        {
            for (int i = 1; i < 6; i++)
            {
                float spread = (1 - extension) * 13 * MathF.Sin(i * 3.65f + phase * 4);
                Vector2 point = Vector2.Lerp(hand, hitEnd, i / 6f) + normal * spread;
                ArtsPulse.Mask("StarCore", point, new Vector2(19, 10), bladeRotation, i % 2 == 0 ? Color.OrangeRed : ArtsPulse.Azure, .84f);
            }
        }
    }
}
