using System;
using ArknightsMod.Content.Items.Weapons.Scatterguns;
using ArknightsMod.Content.Projectiles.Phalanx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.GameContent;
using Microsoft.Xna.Framework.Graphics;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Scatterguns;

public sealed class ScattergunHoldout : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private int age;
    private static FirearmMount Mount(int tier) => tier switch
    {
        0 => new(16, 23, 41, 12, 56f / 42),
        1 => new(9, 24, 55, 10),
        _ => new(11, 14, 44, 7, 56f / 44)
    };
    internal static Vector2 Tip(Player p, Vector2 aim, int tier) =>
        Mount(tier).Tip(FirearmMount.Hand(p, aim.ToRotation()), aim.ToRotation(), (aim.X < 0 ? -1 : 1) * p.gravDir < 0);
    private float shotSerial = -1;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2; Projectile.tileCollide = false;
        Projectile.ignoreWater = true; Projectile.timeLeft = 90;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        int tier = (int)Projectile.ai[0];
        if (!player.active || player.dead || player.HeldItem.ModItem is not Scattergun gun || gun.Tier != tier)
        { Projectile.Kill(); return; }
        Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        var extension = shotSerial == Projectile.ai[2] && age < (tier == 1 ? 6 : 4)
            ? Player.CompositeArmStretchAmount.ThreeQuarters : Player.CompositeArmStretchAmount.Full;
        player.ChangeDir(aim.X < 0 ? -1 : 1);
        Projectile.Center = FirearmMount.Hand(player, aim.ToRotation(), extension);
        player.heldProj = Projectile.whoAmI;
        player.SetCompositeArmFront(true, extension, aim.ToRotation() * player.gravDir - MathHelper.PiOver2);
        if (shotSerial != Projectile.ai[2])
        {
            shotSerial = Projectile.ai[2];
            age = 0;
            Projectile.timeLeft = 90;
            SoundEngine.PlaySound((tier == 2 ? SoundID.Item84 : tier == 1 ? SoundID.Item38 : SoundID.Item11)
                with { Volume = tier == 1 ? .85f : .55f, Pitch = tier == 0 ? .25f : tier == 1 ? -.1f : 0f,
                    MaxInstances = 6 }, Projectile.Center);
            if (tier == 1) ScatterVisuals.ExecutorMuzzle(Tip(player, aim, tier), aim);
            else if (tier == 2)
            {
                ScatterVisuals.Spray(Tip(player, aim, tier), aim, tier, 35, 9);
                ChalterVfx.Muzzle(Tip(player, aim, tier), aim, player.GetModPlayer<ScattergunPlayer>().Mode);
            }
            else ScatterVisuals.Spray(Tip(player, aim, tier), aim, tier, tier == 2 ? 35 : 22, 9);
        }
        if (++age >= Projectile.ai[1]) Projectile.Kill();
    }
    public override bool PreDraw(ref Color lightColor) => false;
}
