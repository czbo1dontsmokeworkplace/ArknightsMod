using System;
using System.Collections.Generic;
using System.IO;
using Terraria.ModLoader.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ReLogic.Content;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Players;

namespace ArknightsMod.Content.Weapons1218.Arcana;

internal enum Rite { Curse, Cold, Thread, Neural, Dart }
public abstract class ArcanaWeapon : ExpansionWeaponBase
{
    internal abstract Rite Route { get; }
    protected abstract int RecipeBase { get; }
    public override string Texture => $"ArknightsMod/Content/Weapons1218/Equipment/{Route}";
    public override void SetDefaults()
    {
        Item.width=40;Item.height=36;
        Item.DamageType=Route==Rite.Neural?DamageClass.Melee:Route==Rite.Dart?DamageClass.Summon:DamageClass.Magic;
        Item.mana=Route switch{Rite.Curse=>8,Rite.Cold=>10,Rite.Thread=>12,_=>0};
        Item.useTime=Item.useAnimation=Route switch{Rite.Curse=>29,Rite.Cold=>31,Rite.Thread=>38,Rite.Neural=>34,_=>22};
        Item.useStyle=ItemUseStyleID.Shoot;Item.shoot=ModContent.ProjectileType<ArcanaBolt>();Item.shootSpeed=1;
        Item.noMelee=true;Item.noUseGraphic=true;Item.autoReuse=true;Item.value=Item.sellPrice(gold:7);
        Item.rare=Route is Rite.Neural or Rite.Dart?ItemRarityID.Yellow:ItemRarityID.LightPurple;
        Item.knockBack=Route==Rite.Neural?5f:2f;
    }
    public override bool CanUseItem(Player p)=>!ArknightsKeybinds.SkillActivatePressed(p) && base.CanUseItem(p);
    public override float UseSpeedMultiplier(Player p)=>Route switch
    {
        Rite.Dart when ArcanaPlayer.Active(p,this,0)=>1.8f,
        Rite.Cold when ArcanaPlayer.Active(p,this,2)=>1.43f,
        Rite.Thread when ArcanaPlayer.Active(p,this,1)=>1.39f,
        _=>1f
    };
    public override bool Shoot(Player p,EntitySource_ItemUse_WithAmmo source,Vector2 position,Vector2 v,int type,int damage,float kb)
    {
        if(p.whoAmI!=Main.myPlayer)return false;
        Vector2 a=(Main.MouseWorld-p.MountedCenter).SafeNormalize(new Vector2(p.direction,0));
        bool boosted=ArcanaPlayer.Active(p,this,0);
        if(boosted && Route is Rite.Curse or Rite.Thread)damage=(int)(damage*(Route==Rite.Curse?1.47f:1.35f));
        if(Route==Rite.Neural)
        {
            ArcanaFx.Spawn(p,source,ModContent.ProjectileType<ArcanaCut>(),p.MountedCenter,a,damage,kb,
                boosted?1:0,Math.Clamp(p.itemAnimationMax,12,60));
        }
        else
        {
            int mode=Route==Rite.Thread&&ArcanaPlayer.Active(p,this,1)?2:boosted?1:0;
            if(Route==Rite.Cold)
            {
                var wp=p.GetModPlayer<WeaponPlayer>();
                if(wp.Skill==0 && wp.CurrentSkill?.Key.Item==Name && wp.StockCount>0&&!wp.SkillRecoveryBlocked)
                {wp.DelStockCount();mode=1;}
                if(ArcanaPlayer.Active(p,this,2))mode=3;
            }
            if(ArcanaFx.Spawn(p,source,ModContent.ProjectileType<ArcanaWindup>(),p.MountedCenter,a,damage,kb,
                (int)Route,mode)<0)return false;
        }
        return false;
    }
    public override void AddRecipes()
    {
        int material=Route switch{Rite.Curse=>ItemID.SoulofNight,Rite.Cold=>ItemID.FrostCore,
            Rite.Thread=>ItemID.SoulofLight,Rite.Neural=>ItemID.Ectoplasm,_=>ItemID.ChlorophyteBar};
        CreateRecipe().AddIngredient(RecipeBase).AddIngredient(material,Route==Rite.Cold?1:6)
            .AddTile(TileID.MythrilAnvil).Register();
    }
}

public sealed class VodfoxCursedDoll : ArcanaWeapon
{
    internal override Rite Route=>Rite.Curse;
    protected override int RecipeBase=>ItemID.ShadowFlameHexDoll;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 251;
    }
}
public sealed class GnosisCryoStaff : ArcanaWeapon
{
    internal override Rite Route=>Rite.Cold;
    protected override int RecipeBase=>ItemID.FrostStaff;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 580;
    }
}
public sealed class TecnoPuppetController : ArcanaWeapon
{
    internal override Rite Route=>Rite.Thread;
    protected override int RecipeBase=>ItemID.CrystalSerpent;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 230;
    }
}
public sealed class GracebNeuralAxe : ArcanaWeapon
{
    internal override Rite Route=>Rite.Neural;
    protected override int RecipeBase=>ItemID.PossessedHatchet;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 641;
    }
}
public sealed class HaakDartPistol : ArcanaWeapon
{
    internal override Rite Route=>Rite.Dart;
    protected override int RecipeBase=>ItemID.DartPistol;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 389;
    }
    public override void HoldItem(Player p)
    {
        base.HoldItem(p);
        var skills=p.GetModPlayer<WeaponPlayer>();
        if(skills.Skill==2 && skills.CurrentSkill?.Key.Item==Name && skills.Div>0)
            skills.SkillChargeMax=35*skills.Div/2; // Half the original 35s, including the fractional half-second.
    }
}

public sealed class ArcanaPlayer : ModPlayer
{
    private bool pressed;
    internal static bool Active(Player p,ArcanaWeapon w,int index)
    {
        var s=p.GetModPlayer<WeaponPlayer>();
        return s.Skill==index&&s.CurrentSkill?.Key.Item==w.Name&&s.SkillActive;
    }
    internal static bool Active(Player p,Rite route,int index) =>
        p.HeldItem.ModItem is ArcanaWeapon w&&w.Route==route&&Active(p,w,index);
    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        bool input=ArknightsKeybinds.SkillActivatePressed(Player);
        if(!input){pressed=false;return;}
        if(pressed || Player.whoAmI!=Main.myPlayer)return;
        pressed=true;
        if(Player.HeldItem.ModItem is not ArcanaWeapon w || Player.dead || Player.CCed || Player.noItems)return;
        var wp=Player.GetModPlayer<WeaponPlayer>();
        int skill=wp.Skill;
        if(wp.CurrentSkill?.Key.Item!=w.Name || wp.SkillActive || wp.StockCount<=0 || wp.SkillRecoveryBlocked)return;
        if(w.Route==Rite.Cold && skill==0)return; // attack-recovery doublecast replaces next left attack
        var source=Player.GetSource_ItemUse(Player.HeldItem);
        Vector2 cursor=ArcanaFx.ClampAim(Player,Main.MouseWorld,650);
        int damage=Player.GetWeaponDamage(Player.HeldItem);
        int duration=Math.Clamp((int)(60*wp.CurrentSkill.CurrentLevelData.ActiveTime*WeaponPlayer.ActiveDurationMultiplier),1,5400);
        int slot=0;
        if(w.Route==Rite.Curse && skill==1)
        {
            slot=ArcanaFx.Spawn(Player,source,ModContent.ProjectileType<ArcanaEffigy>(),cursor,Vector2.Zero,0,0,(int)Rite.Curse,0,duration);
            if(slot>=0)
                foreach(var q in Main.ActiveProjectiles)
                    if(q.whoAmI!=slot && q.owner==Player.whoAmI && q.ModProjectile is ArcanaEffigy && (int)q.ai[0]==(int)Rite.Curse)q.Kill();
        }
        if(w.Route==Rite.Cold && skill is 1 or 2)
        {
            bool charged=skill==1 && wp.StockCount>=2;
            slot=ArcanaFx.Spawn(Player,source,ModContent.ProjectileType<ArcanaRitual>(),cursor,Vector2.Zero,damage,0,(int)Rite.Cold,skill==2?3:charged?2:1,duration);
            if(slot>=0&&charged)wp.DelStockCount();
        }
        if(w.Route==Rite.Thread)
            slot=ArcanaFx.Spawn(Player,source,ModContent.ProjectileType<ArcanaRitual>(),Player.MountedCenter,Vector2.Zero,0,0,(int)Rite.Thread,skill+1,duration);
        if(w.Route==Rite.Neural && skill==1)
            slot=ArcanaFx.Spawn(Player,source,ModContent.ProjectileType<ArcanaRitual>(),Player.MountedCenter,Vector2.Zero,damage,3,(int)Rite.Neural,1,35);
        if(w.Route==Rite.Dart && skill is 1 or 2)
        {
            Projectile summon=null;float distance=82*82;
            foreach(var q in Main.ActiveProjectiles)
            {
                if(q.owner!=Player.whoAmI||!ArcanaFx.Pet(q))continue;
                float d=Vector2.DistanceSquared(q.Center,cursor);
                if(d<distance && Vector2.DistanceSquared(q.Center,Player.Center)<800*800){distance=d;summon=q;}
            }
            NPC enemy=null;float npcDist=92*92;
            if(summon==null)
                foreach(var n in Main.ActiveNPCs)
                {
                    float d=Vector2.DistanceSquared(n.Center,cursor);
                    if(!ArcanaFx.Injectable(n)||d>=npcDist)continue;
                    npcDist=d;enemy=n;
                }
            if(summon==null && enemy==null)return;
            // Send a real short injection projectile to the selected entity. Each injection applies once.
            float id=summon!=null?~summon.identity:enemy.whoAmI;
            slot=ArcanaFx.Spawn(Player,source,ModContent.ProjectileType<ArcanaInjection>(),Player.MountedCenter,Vector2.Zero,0,0,id,skill==2?2:1,duration);
        }
        if(slot<0)return;
        wp.DelStockCount();wp.SkillTimer=0;wp.SkillActive=true;
    }
}

internal static class ArcanaFx
{
    internal const string Assets="ArknightsMod/Content/Weapons1218/Arcana/Assets/";
    private static readonly Color Violet=new(172,96,220),Ice=new(160,225,255),
        Rose=new(218,111,154),Copper=new(255,177,102),Syrup=new(131,233,175);
    internal static Color Hue(Rite r)=>r switch{Rite.Curse=>Violet,Rite.Cold=>Ice,Rite.Thread=>Rose,Rite.Neural=>Copper,_=>Syrup};
    internal static bool Server=>Main.netMode!=NetmodeID.MultiplayerClient;
    internal static bool Valid(NPC n)=>n.CanBeChasedBy()&&!n.immortal;
    internal static bool Pet(Projectile p)=>p.damage>0&&(p.minion||p.sentry||p.ModProjectile is ArcanaEffigy && p.ai[0]==(int)Rite.Thread);
    internal static bool Injectable(NPC n)=>n.active&&n.townNPC&&n.friendly&&!n.immortal&&!n.dontTakeDamage&&n.life>0;
    internal static Vector2 ClampAim(Player p,Vector2 cursor,float length)
    {
        Vector2 delta=cursor-p.MountedCenter;
        if(!float.IsFinite(delta.X)||!float.IsFinite(delta.Y))return p.MountedCenter;
        return p.MountedCenter+delta.SafeNormalize(Vector2.UnitX)*Math.Min(delta.Length(),length);
    }
    internal static int Spawn(Player p,IEntitySource src,int type,Vector2 at,Vector2 vel,int dmg,float kb,float a=0,float b=0,float c=0)
    {
        int i=Projectile.NewProjectile(src,at,vel,type,dmg,kb,p.whoAmI,a,b,c);
        return Main.projectile.IndexInRange(i)?i:-1;
    }
    internal static Vector2 Ground(Vector2 cursor)
    {
        for(int up=0;up<=80;up+=4)
        {
            Vector2 drop=cursor-Vector2.UnitY*up;
            if(Collision.SolidCollision(drop-new Vector2(8,20),16,20))continue;
            for(int j=0;j<=144;j+=4)
                if(Collision.SolidCollision(drop+new Vector2(-6,j),12,4))
                    return drop+Vector2.UnitY*(j-17);
            return drop;
        }
        return cursor;
    }
    internal static NPC Find(Vector2 p,float range,bool visible,int skip=-1,bool preferWarm=false)
    {
        NPC best=null;float closest=float.MaxValue;
        foreach(var n in Main.ActiveNPCs)
        {
            float d=Vector2.DistanceSquared(p,n.Center);
            if(n.whoAmI==skip||!Valid(n)||d>=range*range||
                (visible&&!Collision.CanHitLine(p,1,1,n.Center,1,1)))continue;
            if(preferWarm&&n.GetGlobalNPC<ArcanaNPC>().Frozen>0)d+=range*range*.7f;
            if(d<closest){best=n;closest=d;}
        }
        return best;
    }
    internal static void Sound(string name,Vector2 at,float volume=.63f)
    {
        if(Main.dedServ||!ModLoader.GetMod("ArknightsMod").FileExists("Sounds/Weapons1218/"+name+".wav"))return;
        SoundEngine.PlaySound(new SoundStyle("ArknightsMod/Sounds/Weapons1218/"+name){Volume=volume,MaxInstances=4,PitchVariance=.025f},at);
    }
    internal static void Draw(string name,Vector2 pos,Vector2 size,Color tint,float angle=0,SpriteEffects flip=SpriteEffects.None)
    {
        var t=ModContent.Request<Texture2D>(Assets+name,AssetRequestMode.ImmediateLoad).Value;
        Main.EntitySpriteDraw(t,pos-Main.screenPosition,null,tint,angle,t.Size()*.5f,size/t.Size(),flip);
    }
    internal static void Line(Vector2 a,Vector2 b,Color color,float width)
    {
        Vector2 v=b-a;
        float length=v.Length();
        if(!float.IsFinite(length)||length<=.01f||length>640f)return;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value,a-Main.screenPosition,new Rectangle(0,0,1,1),color,v.ToRotation(),
            new Vector2(0,.5f),new Vector2(length,width),SpriteEffects.None);
    }
}

public sealed class ArcanaNPC : GlobalNPC
{
    public override bool InstancePerEntity=>true;
    internal int Chill,Frozen,Neural,NeuralDecay,NeuralWindow,DartMode,DartTicks,Curse,TagOwner=-1,TagTime;
    public override void SetDefaults(NPC n){Chill=Frozen=Neural=NeuralDecay=NeuralWindow=DartMode=DartTicks=Curse=TagTime=0;TagOwner=-1;}
    internal void AddCold(NPC n,int stacks,int freeze=138)
    {
        if(Frozen>0){Frozen=Math.Max(Frozen,Math.Min(50,freeze));return;}
        if(stacks>1 || Chill>0){Chill=0;Frozen=freeze;}
        else Chill=135;
    }
    public override void PostAI(NPC n)
    {
        if(Chill>0)Chill--;
        if(Frozen>0)Frozen--;
        if(NeuralWindow>0)NeuralWindow--;
        if(Curse>0)Curse--;
        if(DartTicks>0)DartTicks--;
        if(TagTime>0)TagTime--;
        if(NeuralDecay>0 && --NeuralDecay==0)Neural=0;
        if(!n.boss && n.realLife<0 && n.knockBackResist>0)
        {
            if(Frozen>0)n.velocity*=.16f;
            else if(Chill>0)n.velocity*=.86f;
            if(NeuralWindow>=75)n.velocity*=.21f;
        }
    }
    public override void ModifyIncomingHit(NPC n,ref NPC.HitModifiers m)
    {
        if(Curse>0)m.Defense*=.72f;
        if(Frozen>0)m.FinalDamage*=1.08f;
        if(DartTicks>0 && DartMode==1){m.Defense*=2.6f;m.FinalDamage*=.66f;}
    }
    public override void ModifyHitPlayer(NPC n,Player target,ref Player.HurtModifiers m)
    {
        if(Curse>0)m.SourceDamage*=.72f;
        if(DartTicks>0 && DartMode==2)m.SourceDamage*=4f;
    }
    public override void ModifyHitNPC(NPC n,NPC target,ref NPC.HitModifiers m)
    {
        if(Curse>0)m.SourceDamage*=.72f;
        if(DartTicks>0 && DartMode==2)m.SourceDamage*=4f;
    }
    public override void TownNPCAttackStrength(NPC n,ref int damage,ref float knockback)
    {
        if(DartTicks>0&&DartMode==2)damage=Math.Min(damage,int.MaxValue/4)*4;
    }
    public override void SendExtraAI(NPC n,BitWriter bitWriter,BinaryWriter w)
    {
        w.Write((ushort)DartTicks);w.Write((byte)DartMode);w.Write((short)TagOwner);w.Write((ushort)TagTime);
        w.Write((ushort)Chill);w.Write((ushort)Frozen);w.Write((byte)Neural);w.Write((ushort)NeuralDecay);w.Write((ushort)NeuralWindow);
    }
    public override void ReceiveExtraAI(NPC n,BitReader bitReader,BinaryReader r)
    {
        DartTicks=r.ReadUInt16();DartMode=r.ReadByte();TagOwner=r.ReadInt16();TagTime=r.ReadUInt16();
        Chill=r.ReadUInt16();Frozen=r.ReadUInt16();Neural=r.ReadByte();NeuralDecay=r.ReadUInt16();NeuralWindow=r.ReadUInt16();
    }
    public override void DrawEffects(NPC n,ref Color drawColor)
    {
        if(Frozen>0)drawColor=Color.Lerp(drawColor,new Color(168,221,255),.45f);
        if(Curse>0)drawColor=Color.Lerp(drawColor,new Color(172,106,201),.35f);
    }
    public override void PostDraw(NPC n,SpriteBatch batch,Vector2 screenPos,Color drawColor)
    {
        float time=Main.GlobalTimeWrappedHourly;
        if(Frozen>0)
        {
            Vector2 size=n.Size*.88f+new Vector2(10,13);
            ArcanaFx.Draw("Special_gnosis_03",n.Center+new Vector2(0,3),size,new Color(158,224,255)*.68f);
            ArcanaFx.Draw("xuehua_03",n.Top-Vector2.UnitY*12,new Vector2(24),Color.White*.9f,time*.45f);
        }
        else if(Chill>0)
            ArcanaFx.Draw("xuehua_03",n.Top-Vector2.UnitY*8,new Vector2(15),new Color(162,215,255)*.67f,time*.58f);
        if(Curse>0)
            ArcanaFx.Draw("weak_01",n.Top+new Vector2(-10,-11),new Vector2(23),new Color(213,137,242)*.67f);
        if(Neural>0 || NeuralWindow>0)
        {
            float intensity=NeuralWindow>0?.86f:.30f+Math.Min(Neural,100)/180f;
            ArcanaFx.Draw(NeuralWindow>0?"graceb_fissure":"star_02",n.Top+new Vector2(12,-13),
                new Vector2(NeuralWindow>0?30:16),ArcanaFx.Hue(Rite.Neural)*intensity,time*.39f);
        }
        if(TagTime>0 || DartTicks>0)
            ArcanaFx.Draw(DartMode==1&&DartTicks>0?"haak_06":"haak_07",n.Top-Vector2.UnitY*22,new Vector2(20),
                ArcanaFx.Hue(Rite.Dart)*(.69f+.1f*MathF.Sin(time*5)));
    }
}

public sealed class ArcanaSummon : GlobalProjectile
{
    public override bool InstancePerEntity=>true;
    internal int Adrenal;
    private int hostileSource=-1;
    public override void OnSpawn(Projectile p,IEntitySource source)
    {
        if(source is EntitySource_Parent parent)
        {
            if(parent.Entity is Projectile q && q.owner==p.owner)Adrenal=q.GetGlobalProjectile<ArcanaSummon>().Adrenal;
            if(parent.Entity is NPC n)hostileSource=n.whoAmI;
        }
    }
    public override void PostAI(Projectile p)
    {if(Adrenal>0)Adrenal--;}
    public override void SendExtraAI(Projectile p,BitWriter bitWriter,BinaryWriter w)=>w.Write((ushort)Adrenal);
    public override void ReceiveExtraAI(Projectile p,BitReader bitReader,BinaryReader r)=>Adrenal=r.ReadUInt16();
    public override void ModifyHitNPC(Projectile p,NPC target,ref NPC.HitModifiers m)
    {
        if(Adrenal>0)m.SourceDamage*=1.65f;
        var tag=target.GetGlobalNPC<ArcanaNPC>();
        if(tag.TagOwner==p.owner&&tag.TagTime>0&&(p.minion||p.sentry||ProjectileID.Sets.MinionShot[p.type]||ProjectileID.Sets.SentryShot[p.type]))
            m.FlatBonusDamage+=5*ProjectileID.Sets.SummonTagDamageMultiplier[p.type];

    }
    public override void ModifyHitPlayer(Projectile p,Player target,ref Player.HurtModifiers m)
    {
        if(!p.hostile||hostileSource<0||hostileSource>=Main.maxNPCs)return;
        NPC n=Main.npc[hostileSource];if(!n.active)return;
        var state=n.GetGlobalNPC<ArcanaNPC>();
        if(state.Curse>0)m.SourceDamage*=.72f;

    }
}

