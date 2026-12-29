using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Items.Weapons.Defender;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Defender;

public sealed partial class DefenderHoldout
{
    // Circumcenter and tip radius of the three corners in the 38 x 38 shield sprite.
    private static readonly Vector2 SawHub = new(22f, 22f);
    private const float TipRadius = 22.5f;
    private bool IsHannya => Owner.HeldItem.ModItem is HoshigumaShield;
    private float SawRadius => TipRadius * Projectile.scale;
    private float lastSawAim;
    private ulong nextSawImpact, nextCutFlash;
    private int spinTicks;

    private static bool HoldingHannya(Player p) =>
        OperatorWeaponRuntime.IsSurrogate(p) ? p.controlUseItem : p.channel && p.controlUseItem;

    private void UpdateHannya(Player p)
    {
        Item item = p.HeldItem;
        shield.mp = p.GetModPlayer<Defender_Player>();
        shield.mp.ParryThemeColor = DefenderRules.Color(item);
        p.heldProj = Projectile.whoAmI;
        p.SetDummyItemTime(2);
        float arm = p.gravDir * aim - MathHelper.PiOver2;
        p.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm);
        hand = p.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, arm);

        // The handle follows the cursor, while the shield spins about its own hub.
        Projectile.scale = 1.32f * p.GetAdjustedItemScale(item);
        Projectile.Center = hand + aim.ToRotationVector2() * (SawRadius * .72f);
        float speed = p.GetTotalAttackSpeed(item.DamageType) * DefenderSkillRules.Stats(p).Speed;
        float spinUp = MathHelper.SmoothStep(.25f, 1f, Math.Min(1f, ++spinTicks / 8f));
        Projectile.rotation = MathHelper.WrapAngle(Projectile.rotation + p.direction * Math.Min(.59f, .35f * speed) * spinUp);
        Projectile.localNPCHitCooldown = Math.Max(1, (int)MathF.Round(item.useTime / Math.Max(.1f, speed)));

        if (Projectile.owner == Main.myPlayer)
        {
            // Long holds can span both ends of a skill or an equipment buff.
            int damage = p.GetWeaponDamage(item);
            if (Projectile.damage != damage) Projectile.netUpdate = true;
            Projectile.damage = damage;
            Projectile.CritChance = p.GetWeaponCrit(item);
        }
        if (Main.dedServ) return;
        Lighting.AddLight(Projectile.Center, .05f, .18f, .13f);
        if (Projectile.soundDelay == 0)
        {
            Projectile.soundDelay = 18;
            SoundEngine.PlaySound(SoundID.Item22 with { Volume = .28f, Pitch = -.15f, MaxInstances = 2 }, Projectile.Center);
        }
    }

    private bool SawTouches(Rectangle target) =>
        Vector2.DistanceSquared(Projectile.Center, target.ClosestPointInRect(Projectile.Center)) <= SawRadius * SawRadius;

    private void CutHannyaTiles()
    {
        Point min = (Projectile.Center - new Vector2(SawRadius)).ToTileCoordinates();
        Point max = (Projectile.Center + new Vector2(SawRadius)).ToTileCoordinates();
        DelegateMethods.tilecut_0 = Terraria.Enums.TileCuttingContext.AttackProjectile;
        for (int x = min.X; x <= max.X; x++)
            for (int y = min.Y; y <= max.Y; y++)
                if (WorldGen.InWorld(x, y, 1) && SawTouches(new Rectangle(x * 16, y * 16, 16, 16)))
                    DelegateMethods.CutTiles(x, y);
    }

    private void HannyaContact(NPC target)
    {
        Vector2 contact = target.Hitbox.ClosestPointInRect(Projectile.Center);
        if (!Main.dedServ && ParticleManager.activeParticles.Count < 1000)
        {
            Vector2 radial = (contact - Projectile.Center).SafeNormalize(aim.ToRotationVector2());
            Vector2 tangent = new Vector2(-radial.Y, radial.X) * Owner.direction;
            if (Main.GameUpdateCount >= nextCutFlash)
            {
                nextCutFlash = Main.GameUpdateCount + 6;
                DefenderImpact.Emit("HoshigumaShield", contact, radial, size: .72f);
            }
            for (int i = 0; i < 4; i++)
            {
                Vector2 velocity = tangent.RotatedByRandom(.48f) * Main.rand.NextFloat(3f, 7f);
                Color tint = i == 0 ? new Color(255, 227, 132) : new Color(117, 247, 189);
                new T_Gavial_Saw_Spark_Particle(Projectile.Center + radial * SawRadius, velocity,
                    tint, Main.rand.NextFloat(10f, 17f), .07f * Owner.direction, 14).Spawn();
            }
        }
        // Retain the second skill's splash at the former swing cadence. Direct
        // cutting has its own per-target immunity and never hits the victim twice.
        if (Main.GameUpdateCount < nextSawImpact || !DefenderRules.Skill(Owner, 1)) return;
        nextSawImpact = Main.GameUpdateCount + (ulong)Projectile.localNPCHitCooldown * 4;
        DefenderPulse.Spawn(Owner, contact, Projectile.damage, 105, false, target.whoAmI);
    }

    private void DrawHannya(Texture2D texture, Color lightColor)
    {
        Vector2 hub = Projectile.Center;
        float angle = Projectile.rotation;
        bool powered = DefenderRules.Skill(Owner, 1);
        Color jade = powered ? new Color(65, 255, 156) : new Color(86, 202, 169);
        Vector2 grip = hand - aim.ToRotationVector2() * 3f;
        ArtsPulse.Line(grip, hub, 6f, new Color(37, 38, 45), 1f, solid: true);
        ArtsPulse.Line(grip, hub, 2f, Color.Silver, .8f, solid: true);
        for (int i = 3; i >= 1; i--)
            Main.EntitySpriteDraw(texture, hub - Main.screenPosition, null, lightColor * (.075f * (4 - i)),
                angle - i * Owner.direction * .17f, SawHub, Projectile.scale, SpriteEffects.None);
        Main.EntitySpriteDraw(texture, hub - Main.screenPosition, null, lightColor, angle, SawHub,
            Projectile.scale, SpriteEffects.None);
        for (int i = 0; i < 3; i++)
        {
            float tip = angle + MathHelper.PiOver4 + i * MathHelper.TwoPi / 3;
            ArtsPulse.Arc(hub, tip - .61f * Owner.direction, SawRadius, 1.52f, powered ? 6f : 4f,
                jade, Color.White, powered ? .96f : .65f);
        }
        StrikeLight.Ring(hub, SawRadius, angle, 1f, jade, powered ? .68f : .26f);
    }
}
