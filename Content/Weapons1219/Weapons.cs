using System;
using ArknightsMod.Players;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Tiles.Infrastructure;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Weapons1219;

public abstract class FieldWeapon : ExpansionWeaponBase
{
    public override string Texture => "Terraria/Images/Item_" + (Family switch
    {
        0=>ItemID.PulseBow,1=>ItemID.Toolbox,2=>ItemID.ThrowingKnife,3=>ItemID.MechanicalLens,
        4=>ItemID.ClockworkAssaultRifle,5=>ItemID.PainterPaintballGun,_=>ItemID.SkyFracture
    });
    internal abstract int Family { get; }
    internal bool Trapper => Family is >=1 and <=3;
    internal bool Air => Family >= 4;
    public override void SetDefaults()
    {
        Item.width=38; Item.height=26;
        Item.DamageType=Trapper?DamageClass.Summon:DamageClass.Ranged;
        Item.useTime=Item.useAnimation=Family switch {0=>63,4 or 5 or 6=>45,_=>26};
        Item.noUseGraphic=Item.noMelee=Item.autoReuse=true;
        Item.useStyle=ItemUseStyleID.Shoot;
        Item.shoot=ModContent.ProjectileType<FieldCast>();
        Item.shootSpeed=16; Item.knockBack=Trapper?1:3;
        Item.rare=Family switch {0 or 1 or 4=>ItemRarityID.LightRed,2 or 5=>ItemRarityID.Lime,_=>ItemRarityID.Red};
        Item.value=Item.sellPrice(gold:Family is 3 or 6?7:3);
    }
    public override bool AltFunctionUse(Player player) => Family!=0 && !Blocked(player);
    private static bool Blocked(Player p)
    {
        if(p.mouseInterface || Main.blockMouse || Main.mapFullscreen || Main.drawingPlayerChat || Main.blockInput) return true;
        var tile=Main.MouseWorld.ToTileCoordinates();
        if(!WorldGen.InWorld(tile.X,tile.Y,4))return true;
        var t=Main.tile[tile.X,tile.Y];
        return t.HasTile && (TileID.Sets.BasicChest[t.TileType] || TileID.Sets.BasicDresser[t.TileType]);
    }
    internal static int Rank(WeaponPlayer w) =>
        Math.Clamp(w.CurrentSkill?.ForceReplaceLevel ?? w.CurrentSkill?.Level ?? 1,1,10);

    internal int Mode(Player p)
    {
        var w=p.GetModPlayer<WeaponPlayer>();
        if(w.CurrentSkill?.Key.Item!=Name)return 0;
        if(Trapper)return w.Skill+1;
        if(Family is 4 or 6 && w.Skill==0)return p.GetModPlayer<SkyFlight>().Flying?1:0;
        return w.SkillActive?w.Skill+1:0;
    }
    public override float UseSpeedMultiplier(Player player)
    {
        int mode=Mode(player);
        if(Family==0 && mode==1)return 1+Ranks.Stat(0,1,Rank(player.GetModPlayer<WeaponPlayer>()),"atk");
        if(Family==6 && mode==2)return 1.5f/(1.5f+Ranks.Stat(6,mode,Rank(player.GetModPlayer<WeaponPlayer>()),"base_attack_time"));
        return 1f;
    }
    public override void HoldItem(Player p)
    {
        base.HoldItem(p);
        if(p.whoAmI!=Main.myPlayer || p.dead || p.CCed || p.noItems)return;
        var state=p.GetModPlayer<FieldState>();
        var w=p.GetModPlayer<WeaponPlayer>();
        if(Trapper)
        {
            state.Supply(this);
            if(Main.mouseRight && !Blocked(p) && !OperatorDispatcher.IsDeployedOperator(p))
                state.TryPlace(this);
        }
        // Switching modes is independent of left-click recovery and never repeats while held.
        if(Air && Main.mouseRight && !Blocked(p))p.GetModPlayer<SkyFlight>().Toggle(this);
        if(!ArknightsKeybinds.SkillActivateJustPressed(p) || w.CurrentSkill?.Key.Item!=Name)return;
        if(Trapper)return;
        if((Family is 4 or 6 && w.Skill==0) || (Family==5 && w.Skill==1))return;
        if(Family==6 && w.Skill==2 && w.SkillActive){w.SkillActive=false;state.Rounds=0;return;}
        if(w.StockCount<=0 || w.SkillActive || w.SkillRecoveryBlocked)return;
        w.DelStockCount(); w.SkillTimer=0;
        if(Family==0 && w.Skill==1)
        {
            Start(p,p.GetSource_ItemUse(Item),2,p.GetWeaponDamage(Item),Main.MouseWorld);
            return;
        }
        w.SkillActive=true;
        if(Family==6 && w.Skill==2)state.Rounds=(int)Ranks.Stat(6,3,Rank(w),"trigger_time");
        if(Family==6 && w.Skill==1)
        {
            if(p.GetModPlayer<SkyFlight>().Flying && !p.mount.Active)
                p.velocity.X=Math.Sign(Main.MouseWorld.X-p.Center.X)*8;
            state.GravitySweep(p,Rank(w));
        }
        FieldDraw.Burst(p.Center,Family,28,1);
        SoundEngine.PlaySound(SoundID.Item29 with {Volume=.58f},p.Center);
    }
    public override bool CanUseItem(Player p)
    {
        if(ArknightsKeybinds.SkillActivatePressed(p))return false;
        if(p.altFunctionUse==2)
        {
            if(p.whoAmI==Main.myPlayer && !Blocked(p))
            {
                if(Air)p.GetModPlayer<SkyFlight>().Toggle(this);
                if(Trapper)p.GetModPlayer<FieldState>().TryPlace(this);
            }
            return false;
        }
        return base.CanUseItem(p);
    }
    public override bool Shoot(Player p,EntitySource_ItemUse_WithAmmo source,Vector2 position,Vector2 velocity,
        int type,int damage,float knockback)
    {
        if(p.whoAmI!=Main.myPlayer)return false;
        int mode=Mode(p);
        Vector2 aim=Main.MouseWorld;
        Start(p,source,mode,damage,aim);
        var st=p.GetModPlayer<FieldState>();
        if(Family==6 && mode==3 && --st.Rounds<=0)p.GetModPlayer<WeaponPlayer>().SkillActive=false;
        if(Family==3 && OperatorDispatcher.IsDeployedOperator(p) &&
            OperatorWeaponRuntime.TargetAtLaunch(p.whoAmI) is NPC target)
            st.AutoPlace(this,target);
        return false;
    }
    internal void Counter(Player player,Vector2 target)=>
        Start(player,player.GetSource_ItemUse(Item),2,player.GetWeaponDamage(Item),target);
    private void Start(Player p,IEntitySource src,int mode,int damage,Vector2 aim)
    {
        var w=p.GetModPlayer<WeaponPlayer>();
        int rank=Rank(w);
        bool flying=Air&&p.GetModPlayer<SkyFlight>().Flying;
        float scale=1;
        if(Family==3)scale+=p.GetModPlayer<FieldState>().Bonus*.02f;
        if(Air || Family==0 && mode==1)scale+=Ranks.Stat(Family,mode,rank,"atk");
        if(Family==4&&flying)scale*=1.12f;
        if(Family==6&&flying)scale*=1.18f;
        if(Family==6&&mode==3)scale*=Ranks.Stat(6,mode,rank,"atk_scale");
        var delta=aim-p.MountedCenter;
        float limit=Family==0?660:900;
        if(delta.LengthSquared()>limit*limit)delta=delta.SafeNormalize(Vector2.UnitX)*limit;
        if(delta.LengthSquared()<1)delta=Vector2.UnitX*p.direction*30;
        Projectile.NewProjectile(src,p.MountedCenter,delta,ModContent.ProjectileType<FieldCast>(),
            Math.Max(1,(int)MathF.Round(damage*scale)),Item.knockBack,p.whoAmI,Family,mode,rank);
    }
    protected void Assemble(int previous,int material,int count)
        => CreateRecipe().AddIngredient(previous).AddIngredient(material,count)
            .AddTile<FactoryTile>().Register();
}
public sealed class GreyyBeacon : FieldWeapon
{
    internal override int Family=>0;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 170;
    }
    public override void AddRecipes()=>Assemble(ItemID.Grenade,ItemID.Wire,16);
}
public sealed class RobinSnare : FieldWeapon
{
    internal override int Family=>1;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 216;
    }
    public override void AddRecipes()=>Assemble(ItemID.Chain,ItemID.Wire,15);
}
public sealed class WulfenCharge : FieldWeapon
{
    internal override int Family=>2;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 220;
    }
    public override void AddRecipes()=>Assemble(ModContent.ItemType<RobinSnare>(),ItemID.HallowedBar,12);
}
public sealed class DorothyResonator : FieldWeapon
{
    internal override int Family=>3;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 135;
    }
    public override void AddRecipes()=>Assemble(ModContent.ItemType<WulfenCharge>(),ItemID.ShroomiteBar,12);
}
public sealed class ContrailLauncher : FieldWeapon
{
    internal override int Family=>4;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 116;
    }
    public override void AddRecipes()=>Assemble(ItemID.FlintlockPistol,ItemID.Feather,10);
}
public sealed class TippiSprayer : FieldWeapon
{
    internal override int Family=>5;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 165;
    }
    public override void AddRecipes()=>Assemble(ModContent.ItemType<ContrailLauncher>(),ItemID.SoulofFlight,18);
}
public sealed class AngelinaGravityStaff : FieldWeapon
{
    internal override int Family=>6;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 237;
    }
    public override void AddRecipes()=>Assemble(ModContent.ItemType<TippiSprayer>(),ItemID.FragmentVortex,14);
}
