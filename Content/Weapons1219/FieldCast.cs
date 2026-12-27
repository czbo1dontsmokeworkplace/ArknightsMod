using ArknightsMod.Content.Projectiles;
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


internal static class FieldCast
{
    internal static void Begin(Player player, IEntitySource source, Vector2 deltaToAim, int power, float knockback, int Family, int Mode, int Rank)
    {
        int beat=Family switch
        {
            0=>Mode==2?24:Mode==1?(int)MathF.Round(15/(1+Ranks.Stat(0,1,Rank,"atk"))):15,
            1=>8,2=>9,3=>10,4=>16,5=>0,_=>Mode==2?6:12
        };
        void Shot()=>Release(player,source,deltaToAim,power,knockback,Family,Mode,Rank);
        var use=player.GetModPlayer<OperatorUse>();
        use.Schedule(beat,Shot);
        if(Family==5 && Mode==2){use.Schedule(6,Shot);use.Schedule(17,Shot);}
    }

    private static void Release(Player player,IEntitySource source,Vector2 deltaToAim,int power,float knockback,int Family,int Mode,int Rank)
    {
        Vector2 dir=deltaToAim.SafeNormalize(Vector2.UnitX*player.direction);
        Vector2 at=player.MountedCenter+dir*(Family switch {4=>30,5=>18,6=>32,0=>12,_=>3});
        if(!Main.dedServ)
        {
            OperatorDust.Scatter(at, 15, 3);
            var sound=Family switch {0=>SoundID.Item92,4=>SoundID.Item11,5=>SoundID.Item95,6=>SoundID.Item8,_=>SoundID.Item1};
            SoundEngine.PlaySound(sound with {Volume=.52f},at);
        }
        if(player.whoAmI!=Main.myPlayer)return;
        Vector2 aim=player.MountedCenter+deltaToAim;
        bool flying=player.GetModPlayer<SkyFlight>().Flying;
        int count=(Family,Mode) switch
        {
            (4,2)=>flying?3:2,(6,1)=>2,(6,2)=>(int)Ranks.Stat(6,2,Rank,"max_target"),
            (6,3)=>flying?4:3,_=>1
        };
        Span<int> selected=stackalloc int[5];
        for(int i=0;i<count;i++)
        {
            Vector2 target=aim;
            if(count>1)
            {
                float best=310*310;
                int next=-1;
                foreach(var n in Main.ActiveNPCs)
                {
                    if(!n.noGravity && (Family==4 && i>=2 || Family==6 && Mode==3 && i>=3))continue;
                    if(!FieldDraw.Hostile(n) || selected[..i].Contains(n.whoAmI) || !n.WithinRange(at,940))continue;
                    float d=n.DistanceSQ(aim);
                    // Reserve flying targets for the additional aerial slot.
                    if(n.noGravity && (Family==4 && i<2 || Family==6 && Mode==3 && i<3))d+=1000;
                    if(d>=best)continue;
                    best=d; next=n.whoAmI; target=n.Center;
                }
                if(next<0 && i>0)break;
                selected[i]=next;
            }
            Vector2 delta=target-at;
            if(delta.LengthSquared()<1)delta=dir*2;
            float speed=Family switch {0=>14,1=>16,2=>18,3=>19,4=>24,5=>17,_=>15};
            int steps=Math.Clamp((int)MathF.Ceiling(delta.Length()/speed),1,66);
            Vector2 velocity=Family==0 ? delta/steps-new Vector2(0,.26f*(steps-1)):delta.SafeNormalize(dir)*speed;
            int damage=Family==0 && Mode==2?(int)(power*Ranks.Stat(0,2,Rank,"atk_scale")):power;
            int payload=Rank+100*(Family==0?steps:count>1?selected[i]+1:0);
            Projectile.NewProjectile(source,at,velocity,ModContent.ProjectileType<FieldShot>(),
                damage,knockback,player.whoAmI,Family,Mode,payload);
        }
    }
}
