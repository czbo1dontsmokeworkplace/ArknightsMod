using System;
using System.IO;
using Terraria.Audio;
using Terraria.ID;
using ArknightsMod.Content.Items.Weapons.Phalanx;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Terraria.GameContent;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Phalanx;

public sealed class PhalanxFocus : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private float opacity, flash;
    private int layers, serial;
    private bool attacking;
    private int chargeFrames, releaseSerial;
    private float releaseFlash;
    internal float ChargeProgress => chargeFrames / (float)PhalanxCycle.ChargeDuration;
    internal int ReleaseSequence => releaseSerial;
    internal bool ChargingForEffects => chargeFrames > 0 && HoldingForDraw(Main.player[Projectile.owner])
        && Main.player[Projectile.owner].active && !Main.player[Projectile.owner].dead;
    internal Vector2 FocusPosition()
    {
        Player player = Main.player[Projectile.owner];
        if (player.HeldItem.ModItem is not PhalanxStaff staff) return player.MountedCenter;
        return StaffTip(player, staff);
    }
    internal static Vector2 StaffTip(Player player, PhalanxStaff staff)
    {
        if (staff is CarnelianStaff)
        {
            // The held sprite is 58 x 58. Resolve the same tip without loading art on a server.
            Vector2 offset = (staff.VerticalTip - staff.VerticalOrigin) * 58f *
                new Vector2(player.direction, player.gravDir);
            return VerticalStaffBase.HeldStaffCenter(player, staff)
                + offset.RotatedBy(staff.VerticalRotation * player.direction * player.gravDir);
        }
        var texture = ModContent.Request<Microsoft.Xna.Framework.Graphics.Texture2D>(staff.HeldTexture).Value;
        float scale = 58f / Math.Max(texture.Width, texture.Height);
        return VerticalStaffBase.HeldStaffPoint(player, texture, VerticalStaffBase.HeldStaffCenter(player, staff),
            staff.VerticalTip, staff.VerticalRotation * player.direction * player.gravDir, staff.VerticalOrigin, scale);
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false; Projectile.ignoreWater = true;
        Projectile.penetrate = -1; Projectile.timeLeft = 30;
        Projectile.netImportant = true;
    }
    public override bool? CanDamage() => false;
    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(opacity); writer.Write(layers); writer.Write(serial); writer.Write(attacking);
        writer.Write((byte)chargeFrames); writer.Write(releaseSerial);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        opacity = reader.ReadSingle(); layers = reader.ReadInt32();
        int next = reader.ReadInt32();
        if (next != serial) { flash = 1; OperatorDust.Scatter(Projectile.Center, 15, 7); }
        serial = next; attacking = reader.ReadBoolean();
        chargeFrames = Math.Clamp((int)reader.ReadByte(), 0, PhalanxCycle.ChargeDuration - 1);
        int nextRelease = reader.ReadInt32();
        if (nextRelease != releaseSerial) releaseFlash = 1f;
        releaseSerial = nextRelease;
    }
    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead) { Projectile.Kill(); return; }
        var state = player.GetModPlayer<PhalanxPlayer>();
        bool holding = player.HeldItem.ModItem is PhalanxStaff && !player.CCed && !player.noItems;
        Projectile.Center = player.MountedCenter;
        if (holding) Projectile.timeLeft = 30;
        else opacity = MathHelper.Max(0, opacity - 1f / 24f);
        flash = MathHelper.Max(0, flash - .055f);
        releaseFlash = Math.Max(0, releaseFlash - 1f / 16f);
        int previousCharge = chargeFrames;
        if (Main.myPlayer == Projectile.owner)
        {
            if (serial != state.FlashSerial)
            {
                flash = 1; OperatorDust.Scatter(Projectile.Center, 15, 7);
            }
            int tier = state.Staff?.Tier ?? (int)Projectile.ai[0];
            int nextLayers = state.Shield.Remaining(tier);
            bool release = releaseSerial != state.ReleaseSerial;
            if (release) releaseFlash = 1f;
            bool chargeSync = (state.ChargeFrames == 0 && chargeFrames != 0)
                || (state.ChargeFrames > 0 && chargeFrames == 0) || (state.ChargeFrames > 0 && state.ChargeFrames % 6 == 0);
            bool changed = release || chargeSync || serial != state.FlashSerial || layers != nextLayers || attacking != state.Attacking
                || Projectile.ai[0] != tier || System.Math.Abs(opacity - state.Opacity) > .015f;
            serial = state.FlashSerial; opacity = state.Opacity; layers = nextLayers;
            attacking = state.Attacking; Projectile.ai[0] = tier;
            chargeFrames = state.ChargeFrames; releaseSerial = state.ReleaseSerial;
            if (changed) Projectile.netUpdate = true;
        }
        else chargeFrames = holding && attacking ? Math.Min(chargeFrames + 1, PhalanxCycle.ChargeDuration - 1) : 0;
        if (!Main.dedServ && chargeFrames > 0)
        {
            if (previousCharge == 0)
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = .25f, Pitch = -.45f }, Projectile.Center);
            if (previousCharge < 65 && chargeFrames >= 65)
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = .38f, Pitch = .2f }, Projectile.Center);
        }
        if (holding)
        {
            Lighting.AddLight(player.Center, PhalanxVisuals.Palette((int)Projectile.ai[0]).ToVector3() * .35f);
        }
        if (!Main.dedServ && ChargingForEffects && chargeFrames % 4 == 0)
        {
            Vector2 tip = player.MountedCenter + player.itemRotation.ToRotationVector2() * (player.direction * 32);
            var spark = Dust.NewDustPerfect(tip, 15, Main.rand.NextVector2Circular(1,1), 100, default, 1.25f);
            spark.noGravity = true;
        }
    }
    private static bool HoldingForDraw(Player player) => player.HeldItem.ModItem is PhalanxStaff && !player.CCed && !player.noItems;
    public override bool PreDraw(ref Color lightColor) => false;
}
