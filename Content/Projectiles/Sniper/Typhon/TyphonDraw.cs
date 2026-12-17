using System;
using ArknightsMod.Content.Items.Weapons.Sniper.Typhon;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Typhon;

public sealed class TyphonDraw : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=8;
        Projectile.ignoreWater=true;
        Projectile.tileCollide=false;
        Projectile.netImportant=true;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override void AI()
    {
        Player player=Main.player[Projectile.owner];
        if (!player.active || player.dead || player.CCed || player.noItems || player.selectedItem!=(int)Projectile.ai[0]
            || player.HeldItem.ModItem is not TyphonBow bow || player.GetModPlayer<WeaponPlayer>() is {SkillActive:true,Skill:2})
        { Projectile.Kill(); return; }
        Projectile.timeLeft=2;
        if (Projectile.owner==Main.myPlayer)
        {
            Vector2 aim=(Main.MouseWorld-player.MountedCenter).SafeNormalize(Vector2.UnitX*player.direction);
            if (Vector2.DistanceSquared(aim,Projectile.velocity)>.0004f) Projectile.netUpdate=true;
            Projectile.velocity=aim;
            if (!player.channel || !player.controlUseItem)
            {
                bow.ReleaseLeft(player,aim,Projectile.ai[1]/72f);
                player.itemTime=player.itemAnimation=Math.Max(2,player.HeldItem.useTime/3);
                Projectile.Kill(); return;
            }
        }
        Projectile.ai[1]=Math.Min(72,Projectile.ai[1]+1);
        player.heldProj=Projectile.whoAmI;
        player.itemTime=player.itemAnimation=2;
        player.ChangeDir(Projectile.velocity.X>=0?1:-1);
        Projectile.rotation=Projectile.velocity.ToRotation();
        player.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,Projectile.rotation-MathHelper.PiOver2);
        Projectile.Center=player.MountedCenter+Projectile.velocity*22;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Player player=Main.player[Projectile.owner];
        if (player.heldProj != Projectile.whoAmI || player.HeldItem.ModItem is not TyphonBow) return false;
        var tex=TextureAssets.Item[ModContent.ItemType<TyphonBow>()].Value;
        Main.EntitySpriteDraw(tex,Projectile.Center-Main.screenPosition,null,lightColor,
            Projectile.rotation+(player.direction<0?MathHelper.Pi:0),tex.Size()/2,1,
            player.direction<0?Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipHorizontally:0);
        float t=Projectile.ai[1]/72;
        var c=Projectile.Center+Projectile.velocity*(22-14*t);
        ArtsPulse.Mask("StarCore",c,new Vector2(10+36*t),t*4,new Color(199,93,255),.4f+t);
        ArtsPulse.Arc(player.MountedCenter,Projectile.rotation,58,1.8f*t,5,new Color(179,54,255),Color.White,t);
        return false;
    }
}
