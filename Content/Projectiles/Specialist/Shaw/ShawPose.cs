using System;
using ArknightsMod.Content.Items.Weapons.Specialist.Shaw;
using ArknightsMod.Players;
using ArknightsMod.Content.Projectiles.Charged;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Specialist.Shaw;

internal enum ShawAction { Swing, Steam, HighPressure, Spray }

public sealed class ShawPose : ModProjectile
{
    private const int SwingHit = 20, WaterRelease = 36;
    private Player Owner => Main.player[Projectile.owner];
    private ShawAction Action => (ShawAction)Projectile.ai[1];
    private int Age => (int)Projectile.localAI[0];
    private int Duration => Action == ShawAction.Swing ? ShawAxe.SwingTime : ShawAxe.SprayTime;
    private ShawAim Aim => ShawAim.From(Projectile.ai[0].ToRotationVector2(), Owner.direction, Owner.gravDir);

    public override string Texture => ShawAxe.Art + "ShawAxe";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = ShawAxe.SprayTime + 4;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    private (Vector2 Hand, float Angle) Pose(ShawAim aim, int frame, bool animate = false)
    {
        Vector3 sample = ShawAxeTracks.Sample(aim, Action == ShawAction.Swing, Action == ShawAction.Swing ? frame * 72f / ShawAxe.SwingTime : frame);
        float tilt = MathF.Atan2(sample.Y, Math.Max(4f, sample.X));
        return (aim.Hand(Owner, tilt, animate), sample.Z);
    }

    private void DrawSwingTrail(ShawAim aim)
    {
        if (Age < SwingHit - 4 || Age > SwingHit + 6) return;
        // Trace the head using the same transformed grip as the visible axe, including reverse gravity.
        Vector2 last = default;
        float fade = Math.Clamp((SwingHit + 6 - Age) / 5f, 0, 1);
        for (int offset = 0; offset <= 5; offset++)
        {
            var (hand, angle) = Pose(aim, Age - offset);
            Vector2 point = hand + aim.Axis(angle) * 31f;
            if (offset > 0)
            {
                float alpha = fade * (6 - offset) / 6f;
                ChargedOperatorVfx.Line(last, point, new Color(68, 130, 252) * (alpha * .55f), 7f);
                ChargedOperatorVfx.Line(last, point, new Color(144, 230, 255) * alpha, 2f);
            }
            last = point;
        }
    }

    public override void AI()
    {
        if (!Owner.active || Owner.dead || Owner.CCed || Owner.noItems || Owner.HeldItem.ModItem is not ShawAxe || Age >= Duration)
        {
            Projectile.Kill();
            return;
        }

        Projectile.localAI[0]++;
        ShawAim aim = Aim;
        Owner.ChangeDir(aim.Face);
        Owner.heldProj = Projectile.whoAmI;
        Projectile.Center = Pose(aim, Age, true).Hand;
        Vector2 origin = Owner.MountedCenter;
        Vector2 axis = aim.Axis();
        if (Action == ShawAction.Swing)
        {
            if (Age == 12)
                SoundEngine.PlaySound(SoundID.Item1 with { Volume = .52f, Pitch = -.26f }, Projectile.Center);
            if (Age == SwingHit && Projectile.owner == Main.myPlayer)
                foreach (int id in ShawCombat.Pick(origin, axis, 78f, 33f, 2, false))
                    ShawCombat.Hit(Projectile, id, 100);
            return;
        }

        if (Age != WaterRelease) return;
        bool high = Action == ShawAction.HighPressure;
        SoundEngine.PlaySound(SoundID.Item85 with { Volume = high ? .58f : .4f, Pitch = high ? -.29f : .13f }, Projectile.Center);
        if (Projectile.owner != Main.myPlayer) return;
        float range = high ? 160f : 84f;
        int[] target = Action == ShawAction.Spray ? Array.Empty<int>()
            : ShawCombat.Pick(origin, axis, range, high ? 40f : 34f, 1, true);
        // Right-click should not dry-fire at range just because the skill reached full SP.
        if (Action == ShawAction.Spray || (Projectile.ai[2] == 1 && target.Length == 0))
        {
            Vector2 start = ShawCombat.ClearMuzzle(Owner, origin + axis * 24);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), start, axis * 12f,
                ModContent.ProjectileType<ShawWaterCannon_Projectile>(), Projectile.damage, Projectile.knockBack, Projectile.owner);
            return;
        }

        bool freeAim = target.Length == 0;
        if (!freeAim && !ShawCombat.Spend(Owner, Action)) return;
        Vector2 end = freeAim ? origin + axis * range : Main.npc[target[0]].Center;
        Vector2 nozzle = ShawCombat.ClearMuzzle(Owner, Projectile.Center + axis * 13f);
        Vector2 velocity = ShawCombat.WaterVelocity(origin, axis, ref nozzle, end, out int ticks);
        // A negative lifetime marks a free shot. It only costs SP if it actually meets a target.
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), nozzle, velocity,
            ModContent.ProjectileType<ShawSkillWater>(), Projectile.damage, 0, Projectile.owner,
            freeAim ? -ticks : ticks, (int)Action, axis.ToRotation());
    }

    public override void OnKill(int timeLeft)
    {
        // The remainder of the firing pose is the skill recovery window.
        if (Projectile.owner == Main.myPlayer && Owner.HeldItem.ModItem is ShawAxe &&
            Action is ShawAction.Steam or ShawAction.HighPressure)
        {
            var skills = Owner.GetModPlayer<WeaponPlayer>();
            if (skills.Skill + 1 == (int)Action) skills.SkillActive = false;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        ShawAim aim = Aim;
        var (hand, angle) = Pose(aim, Age);
        bool axe = Action == ShawAction.Swing;
        if (axe) DrawSwingTrail(aim);
        var tex = ModContent.Request<Texture2D>(axe ? Texture : ShawAxe.Art + "ShawWaterCannon").Value;
        Vector2 grip = new(tex.Width * (axe ? .09f : .36f), tex.Height * (axe ? .91f : .61f));
        Main.EntitySpriteDraw(tex, hand - Main.screenPosition, null, lightColor,
            aim.SpriteRotation(angle, axe ? -MathHelper.PiOver4 : 0f), aim.TextureGrip(grip, tex.Width, tex.Height),
            axe ? .87f : .78f, aim.Effects);
        return false;
    }
}
