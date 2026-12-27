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
    public override bool PreDraw(ref Microsoft.Xna.Framework.Color lightColor) => global::ArknightsMod.Content.Projectiles.ClassicWeaponSprite.Draw(Projectile, Terraria.ID.ProjectileID.MagicMissile, lightColor);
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
    public override bool PreDraw(ref Microsoft.Xna.Framework.Color lightColor) => global::ArknightsMod.Content.Projectiles.ClassicWeaponSprite.Draw(Projectile, Terraria.ID.ProjectileID.Grenade, lightColor);
}
