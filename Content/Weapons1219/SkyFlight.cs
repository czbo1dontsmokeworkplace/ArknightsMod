using System;
using ArknightsMod.Players;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Items.Material;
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

public sealed class Airborne : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_"+BuffID.Featherfall;
    public override void SetStaticDefaults() => Main.buffNoSave[Type]=true;
}

// Flight grants thrust without writing to armor, wingsLogic, wingTimeMax or rocket boots.
public sealed class SkyFlight : ModPlayer
{
    private const int Duration=30*60;
    private Item source;
    private int slot,sourceType;
    internal int Remaining {get;private set;}
    internal int Cooldown {get;private set;}
    private bool pressed;
    private bool extended;
    private bool restoreOnExit;
    private int takeoff;
    private float reserve;
    private int buff=>ModContent.BuffType<Airborne>();
    internal bool Flying=>Remaining>0 && !Player.dead && Player.active && source!=null &&
        Player.selectedItem==slot && Player.HeldItem.type==sourceType && ReferenceEquals(Player.HeldItem,source) && !source.IsAir &&
        source.ModItem is FieldWeapon {Air:true} && Player.HasBuff(buff);

    internal void Toggle(FieldWeapon item)
    {
        if(pressed)return;
        pressed=true;
        if(Cooldown>0 || Player.HeldItem.ModItem!=item)return;
        Cooldown=60;
        if(Remaining>0){End();return;}
        source=Player.HeldItem;slot=Player.selectedItem;sourceType=source.type;
        Remaining=Duration;
        Player.AddBuff(buff,Duration+1);
        if(!Player.HasBuff(buff)){End();return;}
        takeoff=Player.velocity.Y==0 && !Player.mount.Active ? 12 : 0;
        reserve=Player.wingTime;
        restoreOnExit=false;
        FieldDraw.Burst(Player.Bottom,item.Family,44,1);
        SoundEngine.PlaySound(SoundID.Item32 with {Volume=.52f},Player.Center);
    }
    private void Restore()
    {
        if(!extended)return;
        Player.wingTime=Math.Clamp(reserve,0,Math.Max(0,Player.wingTimeMax));
        extended=false;
    }
    private void End()
    {
        Restore();
        // A frame of stationary hover is treated as landing by vanilla movement.
        // Keep the last real wing reserve through that transition as well.
        restoreOnExit=source!=null && Player.wingTimeMax>0;
        source=null;Remaining=takeoff=0;
        if(Player.HasBuff(buff))Player.ClearBuff(buff);
    }
    public override void UpdateDead()
    {
        if(Remaining>0)End();
        restoreOnExit=false;
        pressed=false;
        if(Cooldown>0)Cooldown--;
    }
    public override void PreUpdate()
    {
        if(Player.whoAmI!=Main.myPlayer)return;
        if(Cooldown>0)--Cooldown;
        if(!Main.mouseRight)pressed=false;
        if(Remaining>0 && (--Remaining==0 || !Flying))End();
    }
    public override void PostUpdateEquips()
    {
        if(Player.HeldItem.ModItem is ContrailLauncher && !Flying)
            Player.statDefense+=Math.Max(0,(int)MathF.Round((int)Player.statDefense*.12f));
        if(Remaining<=0)return;
        if(!Flying){End();return;}
        if(Player.mount.Active)return;
        Player.moveSpeed+=.55f;
        Player.jumpSpeedBoost+=3.6f;
        Player.noFallDmg=true;
        if(Player.wingTimeMax>0)
        {
            reserve=Player.wingTime;
            extended=true;
            Player.wingTime=Player.wingTimeMax;
        }
    }
    public override void PostUpdateRunSpeeds()
    {
        if(!Flying || Player.mount.Active)return;
        Player.maxRunSpeed*=1.42f;
        Player.accRunSpeed=Math.Max(Player.accRunSpeed*1.4f,Player.maxRunSpeed);
        Player.runAcceleration*=1.85f;
        Player.runSlowdown*=1.45f;
    }
    public override void PreUpdateMovement()
    {
        if(!Flying || Player.mount.Active || Player.CCed || Player.grappling[0]>=0 || Player.pulley)return;
        float sign=Player.gravDir;
        float speed=Player.velocity.Y*sign;
        if(Player.controlJump || Player.controlUp)
        {
            takeoff=0;
            speed=Math.Max(-11.6f,speed-.96f);
        }
        else if(Player.controlDown)
        {
            takeoff=0;
            speed=Math.Min(10f,speed+.74f);
        }
        else if(takeoff>0)
        {
            speed=-6.4f*MathF.Sin((takeoff-.5f)*MathHelper.Pi/12);
            takeoff--;
        }
        else speed=-.00001f; // nonzero avoids vanilla's grounded wing refill while hovering
        Player.velocity.Y=sign*speed;
        Player.fallStart=(int)(Player.position.Y/16);
    }
    public override void PostUpdate()
    {
        // Only lend wing time during the movement pass. End of tick always leaves
        // the original reserve, even if a hotbar change interrupted that pass.
        Restore();
        if(restoreOnExit)
        {
            Player.wingTime=Math.Clamp(Math.Min(reserve,Player.wingTime),0,Math.Max(0,Player.wingTimeMax));
            restoreOnExit=false;
        }
        if(Remaining<=0)return;
        if(!Flying){End();return;}
        if(Player.HeldItem.ModItem is not FieldWeapon item)return;
        if(Main.GameUpdateCount%3==0 && !Main.dedServ)
        {
            int side=Main.GameUpdateCount%2==0?1:-1;
            var dust=Dust.NewDustPerfect(Player.Center+new Vector2(11*side,11*Player.gravDir),
                DustID.TintableDustLighted,new Vector2(side*.62f,2.4f*Player.gravDir),65,FieldDraw.Hue(item.Family),.85f);
            dust.noGravity=true;
        }
        if(Main.GameUpdateCount%6==0)
        {
            // Local interception only. Never pin bosses or worm segments.
            int catches=0;
            foreach(var n in Main.ActiveNPCs)
            {
                if(!FieldDraw.Hostile(n) || n.boss || n.realLife>=0 || !n.noGravity)continue;
                if(n.WithinRange(Player.Center,78)&&catches<2){n.AddBuff(ModContent.BuffType<Snared>(),8);catches++;}
                else if(item.Family==6 && item.Mode(Player)==3 && n.WithinRange(Player.Center,390))
                {
                    n.GetGlobalNPC<FieldControl>().Drag=-Ranks.Stat(6,3,FieldWeapon.Rank(Player.GetModPlayer<WeaponPlayer>()),"move_speed");
                    n.AddBuff(ModContent.BuffType<AirDrag>(),12);
                }
            }
        }
    }
    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if(!Flying || Player.HeldItem.ModItem is not AngelinaGravityStaff item || item.Mode(Player)!=3)return;
        int n=modifiers.DamageSource.SourceNPCIndex;
        if(Main.npc.IndexInRange(n)&&Main.npc[n].noGravity)
            modifiers.FinalDamage*=1-Ranks.Stat(6,3,FieldWeapon.Rank(Player.GetModPlayer<WeaponPlayer>()),"damage_resistance");
    }
    public override bool FreeDodge(Player.HurtInfo info)
    {
        if(Player.HeldItem.ModItem is not FieldWeapon w || !w.Air || info.PvP)return false;
        int mode=w.Mode(Player);
        var wp=Player.GetModPlayer<WeaponPlayer>();
        if(w.Family==5 && wp.CurrentSkill?.Key.Item==w.Name && wp.Skill==1 && !wp.SkillActive &&
            !wp.SkillRecoveryBlocked && wp.StockCount>0)
        {
            wp.DelStockCount();wp.SkillTimer=0;wp.SkillActive=true;
            int index=info.DamageSource.SourceNPCIndex;
            Vector2 to=Main.npc.IndexInRange(index)?Main.npc[index].Center:Main.MouseWorld;
            w.Counter(Player,to);
        }
        else if(!(w.Family==4 && mode==1 && Main.rand.NextFloat()<Ranks.Stat(4,1,
            FieldWeapon.Rank(Player.GetModPlayer<WeaponPlayer>()),"prob")))return false;
        Player.immune=true;Player.immuneTime=24;
        FieldDraw.Burst(Player.Center,w.Family,42,1);
        return true;
    }
}

public sealed class FieldGauge : ModSystem
{
    public override void PostDrawInterface(SpriteBatch sb)
    {
        if(Main.gameMenu || Main.dedServ || Main.playerInventory)return;
        var p=Main.LocalPlayer;
        if(p.dead || p.HeldItem.ModItem is not FieldWeapon item)return;
        var fly=p.GetModPlayer<SkyFlight>();
        var st=p.GetModPlayer<FieldState>();
        Vector2 pos=Vector2.Transform(p.Top-Main.screenPosition,Main.GameViewMatrix.TransformationMatrix)/Main.UIScale;
        int x=(int)pos.X-34,y=(int)pos.Y-24;
        Color color=FieldDraw.Hue(item.Family);
        void Box(int a,int b,int width,int height,Color c)
        {
            if(width>0)sb.Draw(TextureAssets.MagicPixel.Value,new Rectangle(x+a,y+b,width,height),c);
        }
        if(item.Trapper)
        {
            int capacity=FieldState.Cap(item.Family);
            for(int j=0;j<capacity;j++)
            {
                int step=70/capacity;
                Box(j*step,0,step-1,6,new Color(18,23,34,208));
                if(j<st.Count(item.Family))Box(j*step+1,1,step-3,4,color);
            }
        }
        else if(fly.Flying)
        {
            Box(-1,-1,70,8,new Color(12,22,42,222));
            int width=(int)Math.Ceiling(68*fly.Remaining/1800f);
            Box(0,0,width,6,fly.Remaining<300?Color.OrangeRed:color);
            Box(0,0,width,2,Color.White*.58f);
            if(fly.Cooldown>0)Box(0,9,68*fly.Cooldown/60,2,Color.White);
            if(item.Family==6 && item.Mode(p)==3)Box(0,13,68*st.Rounds/33,2,Color.Gold);
        }
    }
}
