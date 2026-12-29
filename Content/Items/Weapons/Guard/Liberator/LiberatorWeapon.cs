using System;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Liberator;

public enum LiberatorKind { Tequila,Mlynar,Leizi }

public abstract class LiberatorWeapon : ExpansionWeaponBase
{
    public abstract LiberatorKind Kind { get; }
    public override string Texture => LiberatorArt.Asset(LiberatorArt.Style(Kind)+"Icon");
    public override void SetDefaults()
    {
        Item.DamageType=DamageClass.Melee;
        Item.width=44; Item.height=54;
        Item.useTime=Item.useAnimation=66;
        Item.knockBack=4; Item.useStyle=ItemUseStyleID.Shoot;
        Item.noMelee=Item.noUseGraphic=Item.autoReuse=true;
        Item.shoot=ModContent.ProjectileType<LiberatorHeld>();
        Item.shootSpeed=1;
        Item.rare=Kind switch { LiberatorKind.Tequila=>ItemRarityID.LightRed,
            LiberatorKind.Mlynar=>ItemRarityID.Lime,_=>ItemRarityID.Red };
        Item.value=Item.sellPrice(gold:5+(int)Kind*5);
    }
    public override bool AltFunctionUse(Player player)=>false;
    public override void HoldItem(Player player)
    {
        base.HoldItem(player);
        if(player.whoAmI!=Main.myPlayer||player.dead)return;
        foreach(Projectile p in Main.ActiveProjectiles)
            if(p.owner==player.whoAmI&&p.ModProjectile is LiberatorHeld h&&h.Kind==Kind)return;
        Projectile.NewProjectile(player.GetSource_ItemUse(Item),player.MountedCenter,Vector2.Zero,
            Item.shoot,0,0,player.whoAmI,(int)Kind,player.selectedItem);
    }
    public override bool CanUseItem(Player p)
    {
        var stance=p.GetModPlayer<LiberatorPlayer>();
        if(p.altFunctionUse==2 || ArknightsKeybinds.SkillActivatePressed(p) || !stance.CanSwing)
        {
            if(p.altFunctionUse!=2 && !ArknightsKeybinds.SkillActivatePressed(p) && !stance.IsAuthorized)
                stance.WaitHint(false);
            return false;
        }
        Item.useTime=Item.useAnimation=LiberatorRules.Cadence(Kind,stance.Mode);
        return true;
    }
    public override bool Shoot(Player p,EntitySource_ItemUse_WithAmmo source,Vector2 position,Vector2 velocity,
        int type,int damage,float knockback)
    {
        if(p.whoAmI==Main.myPlayer)
            p.GetModPlayer<LiberatorPlayer>().BeginSwing(velocity.SafeNormalize(new(p.direction,0)),damage,knockback,source);
        return false;
    }
}

public sealed class TequilaLiberationBlade : LiberatorWeapon
{
    public override LiberatorKind Kind=>LiberatorKind.Tequila;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 211;
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient(ItemID.HellstoneBar,15)
        .AddIngredient(ItemID.Topaz,3).AddIngredient(ItemID.SoulofLight,8).AddTile(TileID.MythrilAnvil).Register();
}
public sealed class MlynarWanderersSword : LiberatorWeapon
{
    public override LiberatorKind Kind=>LiberatorKind.Mlynar;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 905;
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient<TequilaLiberationBlade>()
        .AddIngredient(ItemID.ChlorophyteBar,16).AddIngredient(ItemID.Ectoplasm,10)
        .AddTile(TileID.MythrilAnvil).Register();
}
public sealed class LeiziThunderbringerBlade : LiberatorWeapon
{
    public override LiberatorKind Kind=>LiberatorKind.Leizi;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 822;
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient<MlynarWanderersSword>()
        .AddIngredient(ItemID.FragmentSolar,12).AddIngredient(ItemID.FragmentNebula,8)
        .AddTile(TileID.LunarCraftingStation).Register();
}

internal static class LiberatorRules
{
    internal const int MaxStance=40*60;
    internal const int ReturnHit=32; // Mlynar S2, second contact in the 90 tick cycle.
    internal static int Cadence(LiberatorKind k,int m)=>(k,m) switch {
        (LiberatorKind.Tequila,1)=>48,(LiberatorKind.Tequila,2)=>72,
        (LiberatorKind.Mlynar,2)=>90,(LiberatorKind.Mlynar,_)=>72,
        (LiberatorKind.Leizi,1)=>30,(LiberatorKind.Leizi,2)=>72,_=>120};
    internal static int Contact(LiberatorKind k,int m)=>(k,m) switch {
        (LiberatorKind.Tequila,1)=>17,(LiberatorKind.Tequila,2)=>27,
        (LiberatorKind.Mlynar,2)=>15,(LiberatorKind.Mlynar,_)=>32,
        (LiberatorKind.Leizi,1)=>18,(LiberatorKind.Leizi,2)=>26,_=>24};
    internal static float Reach(LiberatorKind k,int m)=>(k,m) switch {
        (LiberatorKind.Tequila,1)=>132,(LiberatorKind.Tequila,2)=>220,
        (LiberatorKind.Mlynar,1)=>155,(LiberatorKind.Mlynar,2)=>245,(LiberatorKind.Mlynar,3)=>380,
        (LiberatorKind.Leizi,1)=>212,(LiberatorKind.Leizi,2)=>315,_=>405};
    internal static float Rank(int lvl,float low,float high)=>MathHelper.Lerp(low,high,Math.Clamp((lvl-1)/9f,0,1));
    internal static float Multiplier(LiberatorKind k,int m,int lvl)=>(k,m) switch {
        (LiberatorKind.Tequila,1)=>Rank(lvl,1.2f,1.7f),(LiberatorKind.Tequila,2)=>Rank(lvl,1.6f,2.3f),
        (LiberatorKind.Mlynar,1)=>Rank(lvl,1.5f,2f),(LiberatorKind.Mlynar,2)=>Rank(lvl,1.35f,1.9f),
        (LiberatorKind.Mlynar,3)=>Rank(lvl,1.4f,1.8f),
        (LiberatorKind.Leizi,1)=>Rank(lvl,2.5f,3.55f),(LiberatorKind.Leizi,2)=>Rank(lvl,1.15f,1.5f),
        _=>Rank(lvl,2.2f,3f)};
    internal static int Targets(LiberatorKind k,int m,bool full)=>(k,m) switch {
        (LiberatorKind.Tequila,2)=>full?3:2,(LiberatorKind.Mlynar,3)=>5,
        (LiberatorKind.Leizi,1)=>3,(LiberatorKind.Leizi,2)=>4,(LiberatorKind.Leizi,3)=>10,_=>1};
}
