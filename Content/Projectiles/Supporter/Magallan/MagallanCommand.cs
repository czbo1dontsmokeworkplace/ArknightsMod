using System;
using Microsoft.Xna.Framework;
using ArknightsMod.Content.Items.Weapons.Supporter.Magallan;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Supporter.Magallan;

// Left-click deployment gesture only. Drone creation and recall remain on the controller.
public sealed class MagallanCommand : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.timeLeft = 121;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;
    public override bool? CanCutTiles() => false;
    internal static void Begin(Player player, IEntitySource source, Vector2 point)
    {
        int type = ModContent.ProjectileType<MagallanCommand>();
        Vector2 aim = (point - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
        Projectile.NewProjectile(source, player.MountedCenter, aim, type, 0, 0f, player.whoAmI,
            Math.Clamp(player.itemAnimationMax, 6, 120));
    }
    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead || player.noItems || player.CCed ||
            player.HeldItem.ModItem is not MagallanController || ++Projectile.localAI[0] > Projectile.ai[0])
        { Projectile.Kill(); return; }
        Projectile.Center = player.MountedCenter;
        player.heldProj = Projectile.whoAmI;
        Pose(player, null);
    }
    private void Pose(Player player, Color? light)
    {
        var aim = CastAim.From(Projectile.velocity, player.direction, player.gravDir);
        aim = aim with { Pitch = aim.Pitch * .3f };
        var k = MagallanMotion.Pose((int)Projectile.ai[0], (int)Projectile.localAI[0] - 1);
        Vector2 right = new(9f + (k.RX - 79.67f) * .105f, -4f - (k.RY - 197.34f) * .17f);
        Vector2 left = new(12f + (k.LX + 91.83f) * .12f, 1f - (k.LY - 205.65f) * .18f);
        float Arm(Vector2 point) => aim.Map(point).ToRotation() * aim.GravitySign - MathHelper.PiOver2;
        const Player.CompositeArmStretchAmount stretch = Player.CompositeArmStretchAmount.ThreeQuarters;
        if (light == null)
        {
            player.ChangeDir(aim.Face);
            player.SetCompositeArmFront(true, stretch, Arm(left));
            player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Quarter, Arm(right));
            return;
        }
        var art = TextureAssets.Item[player.HeldItem.type].Value;
        Vector2 grip = aim.TextureGrip(art.Size() * new Vector2(.5f, .65f), art.Width, art.Height);
        Vector2 hand = player.GetFrontHandPosition(stretch, Arm(left)) + Vector2.UnitY * player.gfxOffY;
        float tilt = MathHelper.WrapAngle(MathHelper.ToRadians(k.LA - 157.3934f)) * .55f;
        Main.EntitySpriteDraw(art, hand - Main.screenPosition, null, light.Value,
            aim.SpriteRotation(tilt, 0), grip, .8f, aim.Effects);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        var player = Main.player[Projectile.owner];
        if (player.HeldItem.ModItem is MagallanController) Pose(player, lightColor);
        return false;
    }
}


internal static class MagallanMotion
{
    internal readonly record struct Frame(float RX,float RY,float RA,float LX,float LY,float LA);
    internal static int Release(int cycle) =>
        Math.Clamp((int)MathF.Round(cycle*(19f/33f)),1,cycle-2);
    internal static Frame Pose(int cycle,int age)
    {
        var rows = Attack;
        float key = 19f;
        int impact=Release(cycle);
        float frame=age<=impact ? key*Math.Clamp(age/(float)impact,0f,1f)
            : MathHelper.Lerp(key,rows.Length-1,Math.Clamp((age-impact)/(float)(cycle-1-impact),0f,1f));
        int i=Math.Clamp((int)frame,0,rows.Length-2);
        var a=rows[i]; var b=rows[i+1];
        float t=frame-i;
        float L(float x,float y)=>MathHelper.Lerp(x,y,t);
        float A(float x,float y)=>x+MathHelper.ToDegrees(MathHelper.WrapAngle(MathHelper.ToRadians(y-x)))*t;
        return new(L(a.RX,b.RX),L(a.RY,b.RY),A(a.RA,b.RA),L(a.LX,b.LX),L(a.LY,b.LY),A(a.LA,b.LA));
    }

    private static readonly Frame[] Attack = [
        new(79.6734f, 197.3441f, -4.2357f, -91.829f, 205.6542f, 157.3934f),
        new(75.6396f, 196.6218f, -3.367f, -95.2889f, 205.2124f, 156.1731f),
        new(67.9418f, 195.2244f, -1.9613f, -101.8296f, 204.3711f, 153.8467f),
        new(58.4481f, 193.4669f, -0.8033f, -109.7848f, 203.333f, 150.9818f),
        new(48.543f, 191.5928f, -0.9925f, -117.9544f, 202.2449f, 147.9978f),
        new(39.0185f, 189.7519f, -1.85f, -125.6856f, 201.1888f, 145.133f),
        new(31.2735f, 188.2267f, -3.1172f, -131.8833f, 200.3196f, 142.8066f),
        new(27.207f, 187.4157f, -4.6488f, -135.1057f, 199.8587f, 141.5862f),
        new(27.207f, 187.4157f, -6.3252f, -135.1057f, 199.8587f, 141.5862f),
        new(27.207f, 187.4157f, -7.6867f, -135.1057f, 199.8587f, 141.5862f),
        new(27.207f, 187.4157f, -8.4008f, -135.1057f, 199.8587f, 141.5862f),
        new(27.207f, 187.8512f, -8.1498f, -135.0443f, 201.9492f, 139.4856f),
        new(27.207f, 188.697f, -7.6494f, -134.7666f, 205.9811f, 135.4055f),
        new(27.207f, 189.6732f, -7.0185f, -134.1905f, 210.572f, 130.6967f),
        new(27.207f, 190.6494f, -6.323f, -133.3478f, 215.0756f, 125.9879f),
        new(27.207f, 191.4952f, -5.6078f, -132.4091f, 218.8912f, 121.9078f),
        new(27.207f, 191.9307f, -4.9123f, -131.8528f, 220.8197f, 119.8071f),
        new(27.207f, 190.0963f, -4.2814f, -136.4334f, 206.275f, 142.3159f),
        new(27.207f, 187.3011f, -3.781f, -135.152f, 182.3912f, 176.6128f),
        new(27.207f, 185.4667f, -3.53f, -128.8465f, 167.8017f, -160.8783f),
        new(27.207f, 185.4667f, -3.7362f, -129.7303f, 169.1908f, -163.4873f),
        new(27.207f, 185.4667f, -4.1292f, -131.0925f, 171.6551f, -167.95f),
        new(27.207f, 185.4667f, -4.6132f, -132.2588f, 174.2179f, -172.4127f),
        new(27.207f, 185.4667f, -5.1173f, -132.847f, 175.7556f, -175.0217f),
        new(29.4463f, 185.9975f, -5.7196f, -131.18f, 177.0162f, -176.1955f),
        new(34.0515f, 187.0825f, -6.3561f, -127.729f, 179.6147f, -178.6104f),
        new(39.9452f, 188.4578f, -6.874f, -123.2672f, 182.951f, 178.2972f),
        new(46.5466f, 189.9807f, -6.857f, -118.2088f, 186.7009f, 174.831f),
        new(53.4831f, 191.561f, -6.5261f, -112.8234f, 190.6537f, 171.1859f),
        new(60.4137f, 193.1195f, -6.0335f, -107.37f, 194.6138f, 167.5407f),
        new(66.9982f, 194.5814f, -5.487f, -102.1211f, 198.3837f, 164.0746f),
        new(72.8678f, 195.8692f, -4.9387f, -97.386f, 201.7489f, 160.9822f),
        new(77.4481f, 196.864f, -4.4837f, -93.6539f, 204.3769f, 158.5673f),
        new(79.6734f, 197.3441f, -4.2357f, -91.829f, 205.6542f, 157.3934f),
    ];
}
