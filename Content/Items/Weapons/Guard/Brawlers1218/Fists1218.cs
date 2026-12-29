using System;
using System.Collections.Generic;
using ArknightsMod.Content;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Brawlers1218;

internal enum FistMode : byte { Normal, BeeRush, TigerDouble, TigerSoul, MountainHook, MountainStance,
    MountainCrash, YueStack, YueClean, YueRite, YueLoop, YueAuto }
internal readonly record struct FistSequence(int Ticks, int A, int B = -1, int C = -1, int Cap = 1,
    float Arc = .21f, float Reach = 41f)
{
    internal int At(int i) => i == 0 ? A : i == 1 ? B : C;
}
internal static class FistScore
{
    internal const int Bee = 0, Tiger = 1, Mountain = 2, Yue = 3;
    // Normalized event points, not imported Unity durations. Combat plays on 60 Hz.
    internal static FistSequence Get(int actor, FistMode mode, int stocks = 1) => mode switch
    {
        FistMode.BeeRush => new(8,3,7), // 0.100/.233 out of .267, compressed
        FistMode.TigerDouble => new(12,5,8), // one original hit + Terraria second accent
        FistMode.TigerSoul => new(12,6),
        FistMode.MountainHook => new(15,3,Cap:2,Arc:.48f),
        FistMode.MountainStance => new(12,7,Cap:3,Arc:.48f,Reach:39f),
        FistMode.MountainCrash => new(16,4,7,Cap:4,Arc:.58f),
        FistMode.YueStack => new(12+2*(stocks-1),2,stocks>=2?6:-1,stocks==3?10:-1,Cap:2,Arc:.24f),
        FistMode.YueClean => new(17,5,10,Cap:4,Arc:.50f),
        FistMode.YueRite => new(15,4,Cap:3,Arc:.39f),
        FistMode.YueLoop => new(9,2,5),
        FistMode.YueAuto => new(13,4,8,Cap:3,Arc:.48f),
        _ => actor switch { Bee=>new(13,5,8), Tiger=>new(10,6), Mountain=>new(11,5,Arc:.30f),
            _=>new(10,2) }
    };
    internal static float Scale(FistMode mode,int hit) => mode switch
    {
        FistMode.TigerDouble => hit==0?1.18f:.84f,
        FistMode.TigerSoul => 1.22f,
        FistMode.MountainHook => 1.27f,
        FistMode.MountainStance => 1.05f,
        FistMode.MountainCrash => hit==0?1.14f:1.08f,
        FistMode.YueStack => 1.38f,
        FistMode.YueClean => hit==0?1.05f:1.29f,
        FistMode.YueRite => 1.30f,
        FistMode.YueLoop => hit==0?.87f:.74f,
        FistMode.YueAuto => hit==0?1.18f:.99f,
        _=>1f
    };
    internal static bool Chinese => Terraria.Localization.Language.ActiveCulture.Name.StartsWith("zh",StringComparison.OrdinalIgnoreCase);
    internal static string SkillText(int actor,int skill) => (actor,skill) switch {
        (0,0)=>"高机动",(0,1)=>"急速拳",(1,0)=>"碎甲拳",(1,1)=>"裂魂",
        (2,0)=>"左勾扫拳",(2,1)=>"横扫架势",(2,2)=>"震地碎岩击",(3,0)=>"冲盈",(3,1)=>"拂尘",_=>"我无"
    };
    internal static string SkillEnglish(int actor,int skill) => (actor,skill) switch {
        (0,0)=>"High Mobility",(0,1)=>"Rapid Fists",(1,0)=>"Armor Crusher",(1,1)=>"Soul Breaker",
        (2,0)=>"Sweeping Jab",(2,1)=>"Sweeping Stance",(2,2)=>"Earth-Shattering Smash",
        (3,0)=>"Abundance",(3,1)=>"Whisk Away",_=>"Anatta"
    };
}

public abstract class Fists1218 : ExpansionWeaponBase
{
    internal abstract int Actor {get;}
    internal int Options => Actor<2?2:3;
    public override string GetSkillActivateKeyHint()=>ArknightsKeybinds.SkillActivateKeyDisplay;
    public override void SetDefaults()
    {
        Item.width=Item.height=26;
        Item.DamageType=DamageClass.Melee;
        Item.crit=0; Item.ArmorPenetration=0; Item.knockBack=0;
        Item.useStyle=ItemUseStyleID.Shoot;Item.noMelee=true; Item.noUseGraphic=true;
        Item.autoReuse=true;Item.useTime=Item.useAnimation=FistScore.Get(Actor,FistMode.Normal).Ticks;
        Item.shoot=ModContent.ProjectileType<FistBeat1218>();Item.shootSpeed=1f;
        Item.rare=Actor==0?ItemRarityID.Green:Actor==1?ItemRarityID.Blue:ItemRarityID.Orange;
        Item.value=Item.sellPrice(silver:45);
    }
    public override bool AltFunctionUse(Player player)=>true;
    public override bool CanUseItem(Player player)
    {
        if(player.noItems || player.CCed || ArknightsKeybinds.SkillActivatePressed(player)) return false;
        var st=player.GetModPlayer<FistPlayer1218>();
        st.Observe(this);
        if(player.altFunctionUse!=2) return st.Ready;
        if(player.whoAmI==Main.myPlayer && st.Ready)st.Cycle(this);
        return false;
    }
    public override float UseSpeedMultiplier(Player player)
    {
        if(player.altFunctionUse==2)return 1f;
        var st=player.GetModPlayer<FistPlayer1218>();
        return FistScore.Get(Actor,FistMode.Normal).Ticks/(float)FistScore.Get(Actor,st.Preview(this)).Ticks;
    }
    public override bool Shoot(Player p, EntitySource_ItemUse_WithAmmo src, Vector2 position,
        Vector2 velocity,int type,int damage,float knockback)
    {
        if(p.whoAmI==Main.myPlayer)
            p.GetModPlayer<FistPlayer1218>().Punch(this,src,velocity,damage);
        return false;
    }
    public override void ModifyTooltips(List<TooltipLine> lines)
    {
        bool zh=FistScore.Chinese;
        var st=Main.LocalPlayer.GetModPlayer<FistPlayer1218>();
        int selected=st.Pick(Actor);
        string name=zh?FistScore.SkillText(Actor,selected):FistScore.SkillEnglish(Actor,selected);
        string status=st.Holding(Actor)?st.Readout(this):"";
        lines.Add(new TooltipLine(Mod,"FistQuick",zh?"超近身快拳；无击退、突进或破甲。":
            "Fast contact punches; no knockback, dash or armor bypass."));
        lines.Add(new TooltipLine(Mod,"FistSkill",zh?$"右键切换技能；技能键发动手动技能。当前：{name}{status}":
            $"Right click cycles skills. Use the bound skill key for manual skills. Selected: {name}{status}"));
    }
    public override void AddRecipes()
    {
        var r=CreateRecipe().AddRecipeGroup(RecipeGroupID.IronBar,Actor==FistScore.Bee?6:9).AddTile(TileID.Anvils);
        if(Actor==FistScore.Tiger)r.AddIngredient(ItemID.Sapphire,2);
        else if(Actor==FistScore.Mountain)r.AddIngredient(ItemID.Topaz,3);
        else if(Actor==FistScore.Yue)r.AddIngredient(ItemID.Amber,3);
        r.Register();
    }
}
public sealed class BeehunterSprintFists1218 : Fists1218
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 18;
    }

    internal override int Actor=>FistScore.Bee;
    public override string Texture=>"ArknightsMod/Content/Weapons1218/Equipment/Sprint";
}
public sealed class IndraFistBlades1218 : Fists1218
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 102;
    }

    internal override int Actor=>FistScore.Tiger;
    public override string Texture=>"ArknightsMod/Content/Weapons1218/Equipment/Claws";
}
public sealed class MountainGauntlets1218 : Fists1218
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 369;
    }

    internal override int Actor=>FistScore.Mountain;
    public override string Texture=>"ArknightsMod/Content/Weapons1218/Equipment/Heavy";
}
public sealed class ChongyueFistSeal1218 : Fists1218
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 112;
    }

    internal override int Actor=>FistScore.Yue;
    public override string Texture=>"ArknightsMod/Content/Weapons1218/Equipment/Seal";
}

public sealed class FistPlayer1218 : ModPlayer
{
    private readonly int[] selected=new int[4];
    private readonly bool[] firstHold=new bool[12];
    private readonly HashSet<int> sweepTargets=new();
    private int sweepSerial;
    private int actor=-1, previousItem, stocks, charge, time, durationTotal, beat, next, lastCharge, switchLock, dodgeLock, rite, healWindow, healed;
    private bool stance, awakened;
    private float healCarry;
    internal bool Ready=>next<=0 && switchLock<=0;
    internal int Pick(int id)=>selected[id];
    internal bool Holding(int id)=>Player.HeldItem.ModItem is Fists1218 f && f.Actor==id;
    internal bool IsBeat(int a)=>Holding(a)&&!Player.dead&&!Player.noItems&&!Player.CCed;
    private int Need(int id,int skill)=> (id,skill) switch {
        (0,1)=>20,(1,0)=>4,(1,1)=>50,(2,0)=>3,(2,1)=>5,(2,2)=>40,(3,0)=>3,(3,1)=>10,(3,2)=>8,_=>0};
    private int MaxStock(int id,int skill)=>(id,skill) switch { (3,0)=>3,(3,1)=>2,_=>1 };
    private static bool Offense(int id,int skill)=>(id,skill) is (1,0) or (2,0) or (3,0) or (3,2);
    private static int Initial(int id,int skill)=>(id,skill) switch { (1,1)=>25,(2,2)=>25,(3,1)=>9,_=>0 };
    private bool Local=>Player.whoAmI==Main.myPlayer;
    private void Clear(bool first)
    {
        stocks=charge=time=durationTotal=next=0;stance=awakened=false;rite=0;sweepTargets.Clear();healCarry=0;healed=healWindow=0;
        if(first && actor>=0)
            charge=Initial(actor,selected[actor])*(Offense(actor,selected[actor])?1:60);
    }
    internal void Observe(Fists1218 f)
    {
        if(actor==f.Actor&&previousItem==f.Type)return;
        // Priming is granted only on first hold for this character, never on item swap.
        actor=f.Actor;previousItem=f.Type;
        var mp=Player.GetModPlayer<WeaponPlayer>();
        if(mp.CurrentSkill?.Key.Item==f.Name)selected[actor]=Math.Clamp(mp.Skill,0,f.Options-1);
        ResetSelectionProgress();
    }
    internal void Cycle(Fists1218 f)
    {
        Observe(f);
        var mp=Player.GetModPlayer<WeaponPlayer>();
        int newSkill=(selected[f.Actor]+1)%f.Options;
        if(mp.CurrentSkill?.Key.Item==f.Name&&!mp.TrySelectSkill(f,newSkill))return;
        selected[f.Actor]=newSkill;
        ResetSelectionProgress();switchLock=12;
        int k=selected[f.Actor];
        CombatText.NewText(Player.Hitbox,new Color(220,202,147),
            FistScore.Chinese?FistScore.SkillText(f.Actor,k):FistScore.SkillEnglish(f.Actor,k));
    }
    private void ResetSelectionProgress()
    {
        int slot=actor*3+selected[actor];
        bool first=!firstHold[slot];
        firstHold[slot]=true;
        Clear(first);
    }
    private void SyncHud(Fists1218 f,WeaponPlayer mp,int k)
    {
        if(mp.CurrentSkill?.Key.Item!=f.Name)return;
        int need=Need(f.Actor,k), unit=Offense(f.Actor,k)?1:60;
        bool passive=need<=0;
        mp.Div=unit;mp.SkillChargeMax=Math.Max(1,need)*unit;mp.SkillCharge=passive?unit:charge;
        mp.SP=passive?1:stocks>=MaxStock(f.Actor,k)?need:charge/unit;
        mp.StockCount=passive?1:stocks;
        mp.SkillActive=time>0||stance||awakened;
        mp.SkillTimer=time>0?Math.Max(0,durationTotal-time):0;
    }
    public override void UpdateDead(){Clear(false);actor=-1;switchLock=0;}
    public override void PostUpdate()
    {
        if(next>0)next--;
        if(switchLock>0)switchLock--;
        if(dodgeLock>0)dodgeLock--;
        if(healWindow>0)healWindow--; else healed=0;
        if(Player.dead)return;
        if(Player.HeldItem.ModItem is not Fists1218 f)
        {
            if(actor>=0){Clear(false);actor=-1;}
            return;
        }
        Observe(f);
        if(time>0 && !global::ArknightsMod.Systems.Gameplay.MujicaFeverSystem.PauseSkill(Player) && --time==0 && Local)
            FistFx1218.Cast(Player,f.Actor,f.Actor==FistScore.Bee?FistMode.BeeRush:
                f.Actor==FistScore.Tiger?FistMode.TigerSoul:FistMode.MountainCrash,true,silent:true);
        if(!Local)return;
        var mp=Player.GetModPlayer<WeaponPlayer>();
        if(mp.CurrentSkill?.Key.Item==f.Name&&mp.Skill>=0&&mp.Skill<f.Options&&mp.Skill!=selected[f.Actor])
        {
            selected[f.Actor]=mp.Skill;ResetSelectionProgress();
        }
        int k=Pick(f.Actor);
        if(!mp.SkillRecoveryBlocked&&!Offense(f.Actor,k)&&time<=0&&!stance)
            AddCharge(f.Actor,k,WeaponPlayer.GlobalSPRegenSpeedMultiplier,60);
        SyncHud(f,mp,k);
        if(f.Actor==FistScore.Mountain && k==1 && stance && Main.GameUpdateCount%60==0)
            Player.GetModPlayer<IncomingHealingPlayer>().HealSilent(Math.Min(4,Math.Max(1,Player.statLifeMax2/100)));
        if(time>0 || stance || awakened)
            if(Main.GameUpdateCount%9==0) FistFx1218.Stance(Player,actor,k,awakened);
    }
    public override void ResetEffects()
    {
        if(stance && Holding(FistScore.Mountain)&&Pick(FistScore.Mountain)==1)Player.statDefense-=5;
    }
    private void AddCharge(int a,int skill,int n,int divisor)
    {
        int need=Need(a,skill)*divisor;
        if(need<=0||stocks>=MaxStock(a,skill))return;
        if((charge+=n)>=need){charge-=need;stocks++;}
    }
    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if(!Local || Player.dead || Player.noItems || Player.CCed || NecrosisPlayer.BlocksSkill(Player) || Main.playerInventory || Main.blockInput ||
            Player.HeldItem.ModItem is not Fists1218 f || !ArknightsKeybinds.SkillActivateJustPressed(Player))return;
        Observe(f);
        int k=Pick(f.Actor);
        if(f.Actor==FistScore.Mountain&&k==1&&stance&&Ready)
        {
            stance=false;FistFx1218.Cast(Player,f.Actor,FistMode.MountainStance,true);next=8;return;
        }
        if(!Ready||stocks<1||time>0||(f.Actor,k) is (0,0) or (1,0) or (2,0) ||
            f.Actor==FistScore.Yue&&k==2&&awakened)return;
        var aim=(Main.MouseWorld-Player.MountedCenter).SafeNormalize(new Vector2(Player.direction,0));
        if(f.Actor==FistScore.Yue)
        {
            int spend=k==0&&stocks==3?3:1;
            stocks-=spend;
            int dmg=Player.GetWeaponDamage(Player.HeldItem);
            Begin(f,Player.GetSource_ItemUse(Player.HeldItem),aim,dmg,
                k==0?FistMode.YueStack:k==1?FistMode.YueClean:FistMode.YueRite,spend);
            return;
        }
        stocks--;
        durationTotal=time=(int)((f.Actor==0?600:f.Actor==1?1500:k==2?1800:0)*WeaponPlayer.ActiveDurationMultiplier);
        if(f.Actor==FistScore.Mountain&&k==1)stance=true;
        FistFx1218.Cast(Player,f.Actor,f.Actor==0?FistMode.BeeRush:f.Actor==1?FistMode.TigerSoul:
            k==1?FistMode.MountainStance:FistMode.MountainCrash,false);
        next=6;
    }
    internal FistMode Preview(Fists1218 f)
    {
        if(actor!=f.Actor)return FistMode.Normal;
        int k=Pick(f.Actor);
        FistMode mode=FistMode.Normal;
        switch(f.Actor)
        {
            case 0 when k==1&&time>0:mode=FistMode.BeeRush;break;
            case 1 when k==0&&stocks>0:mode=FistMode.TigerDouble;break;
            case 1 when k==1&&time>0:mode=FistMode.TigerSoul;break;
            case 2 when k==0&&stocks>0:mode=FistMode.MountainHook;break;
            case 2 when k==1&&stance:mode=FistMode.MountainStance;break;
            case 2 when k==2&&time>0:mode=FistMode.MountainCrash;break;
            case 3 when k==2&&awakened:
                if(stocks>0){mode=FistMode.YueAuto;}else mode=FistMode.YueLoop;
                break;
        }
        return mode;
    }
    internal void Punch(Fists1218 f,IEntitySource src,Vector2 aim,int damage)
    {
        Observe(f);
        if(!Ready)return;
        FistMode mode=Preview(f);
        if(mode is FistMode.TigerDouble or FistMode.MountainHook or FistMode.YueAuto)stocks--;
        Begin(f,src,aim,damage,mode,1);
    }
    internal void MarkSweep(int serial,int npc)
    {
        if(sweepSerial!=serial){sweepSerial=serial;sweepTargets.Clear();}
        sweepTargets.Add(npc);
    }
    internal bool HasSweep(int serial,int npc)=>sweepSerial==serial&&sweepTargets.Contains(npc);
    private void Begin(Fists1218 f,IEntitySource src,Vector2 aim,int damage,FistMode mode,int count)
    {
        Vector2 axis=aim.SafeNormalize(new Vector2(Player.direction,0));
        if(!float.IsFinite(axis.X)||!float.IsFinite(axis.Y))axis=new Vector2(Player.direction,0);
        Player.ChangeDir(Math.Abs(axis.X)<.02f?Player.direction:Math.Sign(axis.X));
        next=FistScore.Get(f.Actor,mode,count).Ticks;
        Player.itemAnimationMax=Player.itemTime=Player.itemAnimation=next;
        beat=beat>=90000?1:beat+1;
        Projectile.NewProjectile(src,Player.MountedCenter,axis,ModContent.ProjectileType<FistBeat1218>(),Math.Max(1,damage),
            0,Player.whoAmI,f.Actor,(int)mode,beat*4+count);
    }
    internal void Land(int a,FistMode mode,int serial,NPC target,int actual)
    {
        if(!Local||!IsBeat(a))return;
        int k=Pick(a);
        // One charge or mastery credit per *whole authored beat*, not per hit slot / target.
        if(lastCharge!=serial)
        {
            lastCharge=serial;
            if(!Player.GetModPlayer<WeaponPlayer>().SkillRecoveryBlocked && Offense(a,k) && mode is (FistMode.Normal or FistMode.YueLoop))
                AddCharge(a,k,1,1);
            if(a==3&&k==2&&mode==FistMode.YueRite)
            {
                if(++rite==5){awakened=true;FistFx1218.Cast(Player,a,FistMode.YueAuto,false);}
            }
        }
        if(mode==FistMode.TigerSoul && target.type!=NPCID.TargetDummy && !target.SpawnedFromStatue && target.lifeMax>5 &&
            !target.dontTakeDamage && target.damage>0 && actual>0)
        {
            if(healWindow==0){healWindow=60;healed=0;}
            healCarry+=actual*.15f;
            int n=Math.Min((int)healCarry,Math.Max(0,6-healed));
            if(n>0)
            {
                healCarry-=n;healed+=n;
                Player.GetModPlayer<IncomingHealingPlayer>().HealSilent(n);
            }
            healCarry=Math.Min(healCarry,.99f); // no banking across the cap
        }
    }
    public override bool FreeDodge(Player.HurtInfo info)
    {
        if(!Local||!Holding(FistScore.Bee)||Pick(FistScore.Bee)!=0||dodgeLock>0)return false;
        int i=info.DamageSource.SourceNPCIndex;
        if(info.DamageSource.SourceProjectileLocalIndex>=0 || (uint)i>=Main.maxNPCs)return false;
        NPC npc=Main.npc[i];
        if(!npc.active||npc.friendly||Vector2.DistanceSquared(Player.Center,
            Vector2.Clamp(Player.Center,npc.Hitbox.TopLeft(),npc.Hitbox.BottomRight()))>52f*52f)return false;
        dodgeLock=50;
        if(Main.rand.Next(5)>=3)return false;
        FistFx1218.Cast(Player,FistScore.Bee,FistMode.Normal,false);
        return true;
    }
    internal string Readout(Fists1218 f)
    {
        int k=Pick(f.Actor);
        if((f.Actor,k)==(0,0))return FistScore.Chinese?"（被动）":" (passive)";
        if(stance||time>0||awakened)return FistScore.Chinese?"（已开启）":" (active)";
        int n=Offense(f.Actor,k)?charge:charge/60;
        return $" [{n}/{Need(f.Actor,k)} · {stocks}/{MaxStock(f.Actor,k)}]";
    }
}
