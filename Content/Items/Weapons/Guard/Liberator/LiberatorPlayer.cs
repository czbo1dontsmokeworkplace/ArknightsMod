using System;
using ArknightsMod.Players;
using ArknightsMod.Systems.Gameplay.Skill;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Liberator;

public sealed class LiberatorPlayer : ModPlayer, IActiveSkillTimeReset
{
    private readonly int[] charge=new int[3];
    // One SP pool per weapon kind and skill, independent of the 40-second readiness meter.
    // Native WeaponPlayer initializes on slot switches, so publish this owned pool afterwards.
    private readonly int[,] pools=new int[3,3];
    private readonly bool[,] loaded=new bool[3,3];
    private readonly float[,] fractions=new float[3,3];
    private Item source;
    private int mode,remaining,duration,opening,closing,level,locked,hint,thunder,kills,slot,token;
    private bool doubleStock,keyLast;
    public int Mode=>IsAuthorized?mode:0;
    internal int Token=>token;
    internal int Rank=>level;
    internal bool FullSkill=>doubleStock;
    internal int ThreatStacks=>thunder;
    internal LiberatorKind Kind=>Player.HeldItem.ModItem is LiberatorWeapon w?w.Kind:LiberatorKind.Tequila;
    internal float Stance=>charge[(int)Kind]/(float)LiberatorRules.MaxStance;
    internal bool IsAuthorized=>mode>0&&remaining>0&&Player.active&&!Player.dead&&!Player.noItems&&!Player.CCed
        && Player.selectedItem==slot&&ReferenceEquals(Player.HeldItem,source)
        && Player.GetModPlayer<WeaponPlayer>().Skill==mode-1;
    internal bool CanSwing=>IsAuthorized&&opening<=0&&!(Kind==LiberatorKind.Leizi&&mode==1)
        && !LiberatorSlash.Exists(Player);
    internal int Opening=>opening;
    internal int Closing=>closing;
    internal float SkillProgress=>duration<=0?0:remaining/(float)duration;
    public void ResetActiveSkillTime(){if(IsAuthorized&&!(Kind==LiberatorKind.Leizi&&mode==1))remaining=duration;}
    public override void PostUpdateEquips()
    {
        if(IsAuthorized&&Kind==LiberatorKind.Mlynar&&mode==1)
            Player.statDefense+=Math.Max(0,(int)MathF.Round(Player.statDefense*LiberatorRules.Rank(level,.30f,.60f)));
    }
    internal void WaitHint(bool ground)
    {
        if(Player.whoAmI!=Main.myPlayer||hint>0||Main.gameMenu||Main.playerInventory||
            global::ArknightsMod.Content.OperatorSupport.OperatorDispatcher.IsDeployedOperator(Player))return;
        var shared=Player.GetModPlayer<WeaponPlayer>();
        hint=72;
        string key=ground?"Ground":shared.StockCount>0?"Ready":"Wait";
        CombatText.NewText(Player.Hitbox,LiberatorArt.ColorOf(Kind),Language.GetTextValue("Mods.ArknightsMod.Liberator1218."+key));
    }
    public override void PostUpdate()
    {
        if(Player.whoAmI!=Main.myPlayer)return;
        if(hint>0)--hint; if(closing>0)--closing;
        bool down=ArknightsKeybinds.SkillActivatePressed(Player);
        if(mode!=0&&!IsAuthorized)End(false);
        if(mode!=0)
        {
            if(opening>0)--opening;
            var shared=Player.GetModPlayer<WeaponPlayer>();
            shared.SkillActive=true;shared.SkillTimer=duration-remaining;
            if(!global::ArknightsMod.Systems.Gameplay.MujicaFeverSystem.PauseSkill(Player)&&--remaining<=0)End(true);
        }
        else if(Player.HeldItem.ModItem is LiberatorWeapon sync&&!Player.dead)
        {
            int i=(int)sync.Kind;
            int old=charge[i]; charge[i]=Math.Min(LiberatorRules.MaxStance,old+1);
            if(old<LiberatorRules.MaxStance&&charge[i]==LiberatorRules.MaxStance)
            {
                if(sync.Kind==LiberatorKind.Tequila)LiberatorArt.Snd(Player.Center,"p_skill_goldswordcold",.56f);
                LiberatorArt.Wisp(Player.Center,sync.Kind,10,2f);
            }
        }
        if(Player.HeldItem.ModItem is LiberatorWeapon current)
            UpdateStock(current,Player.GetModPlayer<WeaponPlayer>(),true);
        if(down&&!keyLast)TryActivate();
        keyLast=down;
    }
    public override void UpdateDead(){if(mode!=0)End(false);Array.Clear(charge);Array.Clear(pools);Array.Clear(loaded);Array.Clear(fractions);hint=closing=0;keyLast=true;}
    internal bool TryActivate()
    {
        if(Player.whoAmI!=Main.myPlayer||Player.dead||Player.noItems||Player.CCed||Main.playerInventory||
            Main.drawingPlayerChat||Main.mapFullscreen||Main.blockInput||Player.mouseInterface||
           Player.HeldItem.ModItem is not LiberatorWeapon weapon||NecrosisPlayer.BlocksSkill(Player))return false;
        var shared=Player.GetModPlayer<WeaponPlayer>();
        if(IsAuthorized)
        {
            if(mode==2&&(Kind==LiberatorKind.Tequila||Kind==LiberatorKind.Mlynar)){End(true);return true;}
            return false;
        }
        UpdateStock(weapon,shared,false);
        int skill=shared.Skill+1;
        if(shared.SkillActive||shared.CurrentSkill==null||shared.StockCount<=0||skill<1||skill>(Kind==LiberatorKind.Tequila?2:3)){
            WaitHint(false);return false;
        }
        Vector2 aim=(Main.MouseWorld-Player.MountedCenter).SafeNormalize(new(Player.direction,0));
        bool instant=Kind==LiberatorKind.Leizi&&skill==1;
        if(instant&&!LiberatorGround.Find(Player.Bottom+new Vector2(aim.X*68f,-12f),56,94,out _)){
            WaitHint(true);return false;
        }
        mode=skill; slot=Player.selectedItem;source=Player.HeldItem; closing=0; opening=instant?0:10;
        level=Math.Clamp(shared.CurrentSkill.ForceReplaceLevel??shared.CurrentSkill.Level,1,10);
        locked=charge[(int)weapon.Kind]; kills=thunder=0;token++;
        doubleStock=weapon.Kind==LiberatorKind.Tequila&&skill==2&&shared.StockCount>=2;
        float seconds = instant?.60f:doubleStock?30f:shared.CurrentSkill.CurrentLevelData.ActiveTime;
        remaining=duration=Math.Max(1,(int)MathF.Round(seconds*60*(instant?1:WeaponPlayer.ActiveDurationMultiplier)));
        // A full charged release costs both stocks in one transaction; partial progress is not convertible to trait charge.
        pools[(int)weapon.Kind,skill-1]-=(doubleStock?2:1)*Math.Max(1,shared.SkillChargeMax);
        UpdateStock(weapon,shared,false);
        shared.SkillActive=true;shared.SkillTimer=0;
        LiberatorArt.Activate(Player,weapon.Kind,skill,doubleStock);
        if(instant)
            BeginSwing(aim,Player.GetWeaponDamage(Player.HeldItem),Player.GetWeaponKnockback(Player.HeldItem),Player.GetSource_ItemUse(Player.HeldItem),true);
        return true;
    }
    private void UpdateStock(LiberatorWeapon weapon,WeaponPlayer shared,bool step)
    {
        var data=shared.CurrentSkill; int i=(int)weapon.Kind,j=shared.Skill;
        if(data==null||data.Key.Item!=weapon.Name||(uint)j>=3u||shared.SkillChargeMax<=0)return;
        var row=data.CurrentLevelData; int threshold=shared.SkillChargeMax;
        int cap=threshold*Math.Max(1,row.MaxStack);
        if(!loaded[i,j])
        {
            loaded[i,j]=true;
            pools[i,j]=Math.Clamp(row.InitSP*Math.Max(1,shared.Div),0,cap);
        }
        if(step&&mode==0&&!shared.SkillRecoveryBlocked&&
            !Player.GetModPlayer<global::ArknightsMod.Content.Items.Accessories.Developer.RecoverySuppressionPlayer>().Equipped)
        {
            float accumulated=fractions[i,j]+WeaponPlayer.GlobalSPRegenSpeedMultiplier*Math.Max(0,shared.SPRegenMultiplier);
            int add=(int)accumulated;
            fractions[i,j]=accumulated-add;
            pools[i,j]+=add;
        }
        pools[i,j]=Math.Clamp(pools[i,j],0,cap);
        shared.StockCount=pools[i,j]/threshold;
        shared.SkillCharge=pools[i,j]%threshold;
        shared.SP=shared.StockCount>=row.MaxStack?row.MaxSP:shared.SkillCharge/Math.Max(1,shared.Div);
    }
    internal void BeginSwing(Vector2 aim,int damage,float kb,IEntitySource src,bool instantaneous=false)
    {
        if(!IsAuthorized||(!instantaneous&&!CanSwing))return;
        Projectile.NewProjectile(src,Player.MountedCenter,aim,ModContent.ProjectileType<LiberatorSlash>(),
            Math.Max(1,damage),kb,Player.whoAmI,(int)Kind,mode,token);
    }
    internal bool Owns(int t,LiberatorKind k,int m)=>IsAuthorized&&token==t&&Kind==k&&mode==m;
    internal float Trait(LiberatorKind k,int m)
    {
        float s=locked/(float)LiberatorRules.MaxStance;
        float t=k==LiberatorKind.Mlynar&&m==3?Math.Max(1,2-kills*.10f):1;
        return (1+2*s*t) * (k==LiberatorKind.Leizi&&m==2?1+thunder*.10f:1);
    }
    internal void CountKill(){if(IsAuthorized)kills++;}
    internal void Thunder(){if(IsAuthorized&&Kind==LiberatorKind.Leizi&&mode==2)thunder=Math.Min(25,thunder+1);}
    private void End(bool normal)
    {
        var shared=Player.GetModPlayer<WeaponPlayer>();
        var k=source?.ModItem is LiberatorWeapon w?w.Kind:LiberatorKind.Tequila;
        bool carry=normal&&(k==LiberatorKind.Mlynar&&mode==2&&kills>0||
            k==LiberatorKind.Leizi&&mode==1&&shared.StockCount>0);
        charge[(int)k]=carry?locked:0;
        bool same=ReferenceEquals(Player.HeldItem,source);
        if(same){Player.itemTime=0;Player.itemAnimation=0;if(!Player.dead)closing=12;}
        if(mode!=0&&ReferenceEquals(Player.HeldItem,source)&&!Player.dead)
            LiberatorArt.Wisp(Player.Center,k,5,1.2f);
        source=null;mode=remaining=duration=opening=kills=thunder=0;doubleStock=false;
        if(same){shared.SkillActive=false;shared.SkillTimer=0;}
    }
}
