using System;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Items.Weapons.Defender.Horn;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Defender;

public sealed partial class DefenderHoldout
{
    // Use the actual use clock for each family. Faster attacks compress the kick and
    // recovery together, and the aim sent over the network stays on the ballistic axis.
    private readonly record struct ShotPose(float Kick, float Flash, float Settle, int Barrel);

    private ShotPose RangedPose(Player p)
    {
        float span = Attacking ? duration : Math.Max(1, p.itemAnimationMax);
        float age = Attacking ? duration - Projectile.ai[2] - 1 : span - p.itemAnimation;
        if (p.HeldItem.ModItem is HornGrenadeLauncher && p.GetModPlayer<HornLauncherPlayer>().Dumping)
        {
            span = 4f;
            age = Projectile.localAI[0] % 4f;
        }

        float t = MathHelper.Clamp(age / span, 0f, 1f);
        if (DefenderRules.IsSentinel(p.HeldItem))
            return SentinelPose(p, span, t);

        float settle = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((t - .68f) / .32f, 0f, 1f));
        float kick = t < .12f ? MathHelper.SmoothStep(0f, 1f, t / .12f)
            : MathHelper.SmoothStep(1f, 0f, MathHelper.Clamp((t - .12f) / .52f, 0f, 1f));
        float flash = MathHelper.Clamp(1f - t * span / Math.Clamp(span * .20f, 2.5f, 5f), 0f, 1f);
        return new ShotPose(kick, flash, settle, 0);
    }

    private static ShotPose SentinelPose(Player p, float span, float t)
    {
        string weapon = p.HeldItem.ModItem.Name;
        bool brace = weapon == "JessicaLiberatedGun" && DefenderRules.Skill(p, 0);
        bool rapid = weapon == "JessicaLiberatedGun" && DefenderRules.Skill(p, 1);
        bool burst = weapon == "FaithMixer" && DefenderRules.Skill(p, 0);
        int barrel = 0;
        float age = t * span;
        if (burst)
        {
            // rmixer skill 1: 0, 7, 14 frames of a 36-frame loop. Snap each
            // visual beat to a game tick. The existing spread still fires once.
            float beat = MathF.Max(2f, MathF.Round(span * 7f / 36f));
            barrel = Math.Min(2, (int)((age + .001f) / beat));
            age -= beat * barrel;
            t = age / (barrel < 2 ? beat : span - 2f * beat);
        }

        // Attack_Loop keys relative to the shot, expressed as fractions of a
        // cycle. The mixer slides back on rails and needs longer to run out.
        (float peak, float end, float power) = weapon switch
        {
            "LiskarmPistol" => (.112f, .455f, 1.6f),
            "BlitzPistol" => (.112f, .455f, 2.25f),
            "JessicaLiberatedGun" when rapid => (.15f, .84f, 2.3f),
            "JessicaLiberatedGun" when brace => (.09f, .35f, 2.1f),
            "JessicaLiberatedGun" => (.115f, .49f, 1.75f),
            "MechanistGun" => (.145f, .63f, 1.7f),
            "FaithMixer" when burst => (.27f, .97f, 1.65f),
            _ => (.14f, .82f, 2.1f)
        };
        float kick = t < peak ? 1f - MathF.Pow(1f - t / peak, 3f)
            : MathF.Pow(MathHelper.Clamp((end - t) / (end - peak), 0f, 1f), power);
        float settle = weapon == "JessicaLiberatedGun" && !rapid
            ? MathHelper.SmoothStep(0f, 1f, (t - .56f) / .23f)
            : 0f;
        float fade = MathHelper.Clamp(1f - age / Math.Clamp(span * (burst ? .10f : .14f), 2f, 5f), 0f, 1f);
        return new ShotPose(kick, fade * fade, settle, barrel);
    }

    private float RangedArmAngle(Player p, float arm)
    {
        if (!MainWeaponInHands) return arm;
        var pose = RangedPose(p);
        float pitch = p.HeldItem.ModItem?.Name switch
        {
            "LiskarmPistol" => -.21f - .48f * pose.Kick,
            "BlitzPistol" => -.36f - .19f * pose.Kick,
            "JessicaLiberatedGun" => DefenderRules.SkillActive(p) ? -.28f - .10f * pose.Kick
                : -.12f - .23f * pose.Kick + .68f * pose.Settle,
            "MechanistGun" => .86f - .44f * pose.Kick,
            "FaithMixer" => .20f + .16f * pose.Kick,
            "FirewhistleLauncher" => .15f - .28f * pose.Kick + .31f * pose.Settle,
            "AshlockLauncher" => -.04f - .13f * pose.Kick + .20f * pose.Settle,
            _ => -.16f * pose.Kick + .18f * pose.Settle
        };
        return arm + pitch * p.direction * p.gravDir;
    }

    private bool DrawRangedWeapon(Player p, SpriteBatch sb, Vector2 hand, float angle, Color lightColor)
    {
        if (DefenderRules.MainArt(p.HeldItem) is not string path) return false;
        string name = p.HeldItem.ModItem.Name;
        bool rifle = name == "JessicaLiberatedGun" && DefenderRules.SkillActive(p);
        if (rifle) path = "ArknightsMod/Content/Projectiles/Defender/Equipment/15Rifle";
        var gun = ModContent.Request<Texture2D>(path).Value;
        var pose = RangedPose(p);
        float sign = p.direction * p.gravDir;
        var forward = angle.ToRotationVector2();
        var up = new Vector2(forward.Y, -forward.X) * sign;

        // Recoil translates the receiver as well as lifting the muzzle. The heavy
        // cannon has a longer piston travel than the shield-top pistols.
        (float rise, float travel, float lower) = name switch
        {
            "LiskarmPistol" => (MathHelper.ToRadians(55f), 4f, 0f),
            "BlitzPistol" => (MathHelper.ToRadians(25f), 2f, 0f),
            "JessicaLiberatedGun" when rifle && DefenderRules.Skill(p, 0) => (.05f, 3f, .24f),
            "JessicaLiberatedGun" when rifle => (.09f, 4f, 0f),
            "JessicaLiberatedGun" => (.31f, 3f, .51f),
            "MechanistGun" => (.08f, 6f, 0f),
            "FaithMixer" => (.045f, DefenderRules.Skill(p, 0) ? 5f : 8f, 0f),
            "FirewhistleLauncher" => (.30f, 7f, .31f),
            "AshlockLauncher" => (.13f, 11f, .19f),
            "HornGrenadeLauncher" => (.21f, 8f, .22f),
            _ => (0f, 0f, 0f)
        };
        if (travel == 0f) return false;
        var grip = hand - forward * (pose.Kick * travel);
        if (name == "MechanistGun")
        {
            bool high = (attackSequence & 1) == 0;
            var root = p.MountedCenter - forward * 8f + up * 4f;
            var joint = root - forward * ((high ? 9f : 14f) + 3f * pose.Kick)
                + up * ((high ? 15f : 8f) + (high ? 3f : -3f) * pose.Kick);
            grip = root + up * (high ? 16f : 10f) + forward * (14f - travel * pose.Kick);
            DrawLoaderLink(sb, root, joint);
            DrawLoaderLink(sb, joint, grip);
        }
        else if (name == "BlitzPistol") grip += up * 5f;
        else if (rifle) grip += up * 2f - forward * 4f;
        if (name == "JessicaLiberatedGun") grip -= forward * (pose.Settle * 4f);

        float barrelAngle = angle + sign * (pose.Settle * lower - pose.Kick * rise);
        var axis = barrelAngle.ToRotationVector2();
        var normal = new Vector2(axis.Y, -axis.X) * sign;
        var origin = new Vector2(gun.Width * .15f, gun.Height * .5f);
        var muzzle = grip + axis * (gun.Width * .85f);
        float spriteAngle = barrelAngle;
        if (name == "HornGrenadeLauncher")
        {
            // The existing Horn mortar is drawn diagonally on its source sheet.
            spriteAngle -= sign * MathHelper.ToRadians(25f);
            origin = gun.Size() * .5f;
            grip += axis * 10f;
            muzzle = grip + axis * (gun.Size().Length() * .45f);
        }
        sb.Draw(gun, grip - Main.screenPosition, null, lightColor, spriteAngle, origin, 1f,
            sign < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);

        var color = name == "FirewhistleLauncher" ? new Color(255, 128, 56)
            : name == "HornGrenadeLauncher" ? Horn.HornVisuals.Gold : DefenderRules.Color(p.HeldItem);
        if (name == "FaithMixer")
        {
            for (int i = 0; i < 3; i++)
            {
                float roll = (duration - Projectile.ai[2]) * .41f + i * MathHelper.TwoPi / 3f;
                var rail = muzzle + normal * (MathF.Sin(roll) * 4f);
                OperatorStroke.Line(rail - axis * 17f, rail - axis * 2f, color, 1.6f, .42f + .3f * MathF.Cos(roll));
            }
            muzzle += normal * ((1 - pose.Barrel) * 4f);
        }

        if (pose.Flash > 0)
        {
            if (name == "FaithMixer")
            {
                color = new Color(255, 117, 70);
                OperatorStroke.Ring(muzzle, 5f + 8f * (1f - pose.Flash), color, .72f * pose.Flash);
            }
            float length = DefenderRules.IsFortress(p.HeldItem) ? 28f : rifle ? 21f : 15f;
            OperatorTextureEffects.Glow(muzzle, length * 1.65f, color, pose.Flash * .9f);
            OperatorStroke.Prism(muzzle, muzzle + axis * length, color, length * .18f, pose.Flash);
            OperatorStroke.Line(muzzle - normal * 7f, muzzle + normal * 7f, Color.White, 2f, pose.Flash);
        }
        return true;
    }

    private static void DrawLoaderLink(SpriteBatch sb, Vector2 from, Vector2 to)
    {
        var pixel = TextureAssets.MagicPixel.Value;
        var delta = to - from;
        var source = new Rectangle(0, 0, 1, 1);
        var start = from - Main.screenPosition;
        var edge = new Color(40, 37, 45);
        sb.Draw(pixel, start, source, edge, delta.ToRotation(), new Vector2(0, .5f),
            new Vector2(delta.Length(), 7), SpriteEffects.None, 0f);
        sb.Draw(pixel, start, source, new Color(227, 164, 45), delta.ToRotation(), new Vector2(0, .5f),
            new Vector2(delta.Length(), 4), SpriteEffects.None, 0f);
        sb.Draw(pixel, start, source, edge, 0f, new Vector2(.5f), new Vector2(8), SpriteEffects.None, 0f);
        sb.Draw(pixel, start, source, Color.LightSteelBlue, 0f, new Vector2(.5f), new Vector2(4), SpriteEffects.None, 0f);
    }
}
