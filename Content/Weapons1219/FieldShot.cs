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


public sealed class FieldShot : ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_"+ProjectileID.WoodenArrowFriendly;
    int F=>(int)Projectile.ai[0];
    int Mode=>(int)Projectile.ai[1];
    int Rank=>(int)Projectile.ai[2]%100;
    int Payload=>(int)Projectile.ai[2]/100;
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type]=8;
        ProjectileID.Sets.TrailingMode[Type]=0;
    }
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=12;
        Projectile.friendly=true; Projectile.timeLeft=72;Projectile.ignoreWater=true;
        Projectile.DamageType=DamageClass.Ranged;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
    }
    public override void OnSpawn(IEntitySource source)
    {
        if(F is >=1 and <=3)Projectile.DamageType=DamageClass.Summon;
        if(F==0){Projectile.friendly=false;Projectile.tileCollide=false;}
        else if(F==6)Projectile.tileCollide=false;
    }
    public override bool? CanHitNPC(NPC target)=>F!=0 && Payload>0 && target.whoAmI!=Payload-1?false:null;
    public override void AI()
    {
        int age=(int)Projectile.localAI[0]++;
        if(F==0)
        {
            if(age>=Payload){Projectile.Kill();return;}
            if(age>0)Projectile.velocity.Y+=.52f;
        }
        else if(Payload>0 && Main.npc.IndexInRange(Payload-1) && FieldDraw.Hostile(Main.npc[Payload-1]))
        {
            Vector2 delta=Main.npc[Payload-1].Center-Projectile.Center;
            Projectile.velocity=delta.SafeNormalize(Vector2.UnitX)*Math.Min(delta.Length(),Projectile.velocity.Length());
        }
        Projectile.rotation=Projectile.velocity.ToRotation();
        if(!Main.dedServ)Lighting.AddLight(Projectile.Center,FieldDraw.Hue(F).ToVector3()*.32f);
    }
    public override void ModifyHitNPC(NPC n,ref NPC.HitModifiers modifiers)
    {
        if(F!=6)return;
        modifiers.SourceDamage*=n.knockBackResist>=.5f?1.45f:1.3f;
        if(Mode==2)modifiers.ArmorPenetration+=Math.Max(0,n.defense);
    }
    public override void OnHitNPC(NPC n,NPC.HitInfo hit,int damageDone)
    {
        n.GetGlobalNPC<FieldControl>().Flash(F,Projectile.rotation);
        if(F==4 && Mode==2 && n.noGravity)n.AddBuff(ModContent.BuffType<AirDrag>(),FieldDraw.Ticks(Ranks.Stat(4,2,Rank,"sluggish")));
        if(F==6 && Mode==3)
        {
            n.GetGlobalNPC<FieldControl>().Drag=-Ranks.Stat(6,3,Rank,"move_speed");
            n.AddBuff(ModContent.BuffType<AirDrag>(),60);
        }
    }
    public override void OnKill(int timeLeft)
    {
        FieldDraw.Burst(Projectile.Center,F,F==5?45:30,F==5?3:1);
        if(Projectile.owner!=Main.myPlayer || F!=0)return;
        if(Mode==2)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(),Projectile.Center,Vector2.Zero,
                ModContent.ProjectileType<DawnBeacon>(),Projectile.damage,0,Projectile.owner,Rank);
        else FieldPulse.Spawn(Projectile,Projectile.Center,0,0,Rank,Projectile.damage);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        var c=FieldDraw.Hue(F);
        Vector2 at=Projectile.Center,last=at;
        float angle=Projectile.rotation, width=F switch {0=>16,2=>6,4=>11,5=>20,6=>15,_=>8};
        for(int i=0;i<Projectile.oldPos.Length;i++)
        {
            if(Projectile.oldPos[i]==Vector2.Zero)break;
            var q=Projectile.oldPos[i]+Projectile.Size*.5f;
            float u=1-i/(float)Projectile.oldPos.Length;
            CombatLight.Beam(q,last,width*u,c,u*.83f);
            CombatLight.Beam(q,last,width*.28f*u,Color.White,u*.8f);
            if(F==4 || F==6)
            {
                Vector2 side=(angle+MathHelper.PiOver2).ToRotationVector2()*MathF.Sin(i*.7f)*9;
                CombatLight.Spot(q+side,19,3,angle,c,u);
                CombatLight.Spot(q-side,19,3,angle,c,u);
            }
            last=q;
        }
        CombatLight.Spot(at,width*2,width*1.4f,angle,c,.88f);
        CombatLight.Glint(at,angle,F==5?16:23,c,.92f);
        if(F is 1 or 2 or 3)
        {
            int id=F==2?ItemID.ThrowingKnife:F==1?ItemID.Shuriken:ItemID.MechanicalLens;
            Main.instance.LoadItem(id);
            var tx=TextureAssets.Item[id].Value;
            Main.EntitySpriteDraw(tx,at-Main.screenPosition,null,Color.White,
                F==2?angle+MathHelper.PiOver4:Projectile.timeLeft*.42f,tx.Size()*.5f,
                (F==2?21:15f)/Math.Max(tx.Width,tx.Height),SpriteEffects.None);
        }
        if(F is 0 or 6)CombatLight.Arc(at,angle,12,8,Projectile.timeLeft*.33f,5,4,c,.84f);
        return false;
    }
}

public sealed class DawnBeacon : ModProjectile
{
    public override string Texture=>"Terraria/Images/Item_"+ItemID.MagnetSphere;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=18;
        Projectile.tileCollide=false; Projectile.ignoreWater=true;
        Projectile.DamageType=DamageClass.Ranged;
    }
    public override bool? CanDamage()=>false;
    public override void OnSpawn(IEntitySource source)=>
        Projectile.timeLeft=FieldDraw.Ticks(Ranks.Stat(0,2,(int)Projectile.ai[0],"projectile_delay_time"));
    public override void AI()
    {
        if((int)Projectile.localAI[0]++%FieldDraw.Ticks(1.5f)==0)
            FieldPulse.Spawn(Projectile,Projectile.Center,0,2,(int)Projectile.ai[0],Projectile.damage);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        var c=FieldDraw.Hue(0);
        var at=Projectile.Center;
        float phase=Projectile.localAI[0]*.07f;
        CombatLight.Spot(at,97,97,0,c,.45f);
        CombatLight.Glint(at,-.11f,43,c,1);
        for(int i=0;i<3;i++)
            CombatLight.Arc(at,phase+i*2.0944f,32,11,-phase,5.6f,5,c,.93f);
        foreach(var n in Main.ActiveNPCs)
        {
            if(!FieldDraw.Hostile(n)||!FieldDraw.Touches(n,at,114))continue;
            Vector2 last=at;
            for(int i=1;i<=6;i++)
            {
                var q=Vector2.Lerp(at,n.Center,i/6f);
                if(i<6)q.Y+=MathF.Sin(i*2.35f+phase*2)*8;
                CombatLight.Beam(last,q,7,c,.7f);
                CombatLight.Beam(last,q,2,Color.White,.87f);
                last=q;
            }
        }
        return false;
    }
}
