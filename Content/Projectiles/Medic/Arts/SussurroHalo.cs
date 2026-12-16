using System;
using ArknightsMod.Content.Items.Weapons.Medic;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Medic.Arts;

public sealed class SussurroHalo : ModProjectile
{
    public override string Texture=>"Terraria/Images/MagicPixel";
    private int Age=>60-Projectile.timeLeft;
    public override void SetDefaults(){
        Projectile.width=Projectile.height=2;Projectile.ignoreWater=true;Projectile.tileCollide=false;
        Projectile.timeLeft=60;Projectile.netImportant=true;
    }
    public override void AI(){
        Player caster=Main.player[Projectile.owner];
        if(!caster.active||caster.dead){Projectile.Kill();return;}
        if(Age==0)MedicArtsAudio.Play(Projectile.Center,2,MedicSoundCue.Cast);
        if(Age!=30)return;
        MedicArtsAudio.Play(Projectile.Center,2,MedicSoundCue.FieldPulse);
        if(Main.netMode==NetmodeID.MultiplayerClient)return;
        float power=Math.Clamp(Projectile.ai[0],1,3);
        foreach(Player patient in Main.ActivePlayers)
            if(patient.DistanceSQ(Projectile.Center)<=88*88)
                MedicTreatment.TryTreat(caster,patient,2,power,Math.Clamp((int)Projectile.ai[1],20,1800));
        if(OperatorMedicalSupport.TryGetFieldOwner(caster,out Player summoner) &&
            OperatorMedicSettings.Get(summoner,OperatorWeaponRuntime.ProfileIdFor(caster)).HealTown)
            foreach(NPC n in Main.ActiveNPCs)
                if(OperatorMedicalSupport.IsTownPatient(n)&&n.DistanceSQ(Projectile.Center)<=88*88)
                    MedicTreatment.TryTreatTown(caster,n,2,power);
    }
    public override bool PreDraw(ref Color lightColor){
        Player caster=Main.player[Projectile.owner];
        float t=Age/30f;
        float power=Math.Clamp(Math.Min(t*3,2-t),0,1);
        var center=caster.MountedCenter-Vector2.UnitY*caster.gravDir*46;
        for(int i=0;i<8;i++) OperatorStroke.Ring(center,(i+1)*power,Color.GreenYellow,power);
        for(int i=0;i<3;i++){
            var prev=center;
            for(int j=1;j<=10;j++){
                Vector2 next=center+(t*3+i*MathHelper.TwoPi/3+j*.07f).ToRotationVector2()*(j*3.6f);
                OperatorStroke.Line(prev,next,Color.GreenYellow,4-j*.32f,power);
                prev=next;
            }
        }
        for(int i=0;i<9;i++){
            Vector2 pos=center+new Vector2(MathF.Sin(i*21)*29,40-((Age+i*7)%60));
            Vector2 v=(i+t*2).ToRotationVector2()*3;
            for(int j=0;j<3;j++){
                var next=v.RotatedBy(MathHelper.TwoPi/3);
                OperatorStroke.Line(pos+v,pos+next,Color.Gold,1.7f,power);
                v=next;
            }
        }
        if(Age>=30){
            float u=t-1;
            for(int i=0;i<4;i++)OperatorStroke.Ring(Projectile.Center,88*(1-MathF.Pow(1-u,3))-i*2,Color.SpringGreen,1-u);
            OperatorStroke.Ring(Projectile.Center,88,Color.LimeGreen,power);
            for(int i=0;i<12;i++){
                var pt=Projectile.Center+(i*MathHelper.TwoPi/12).ToRotationVector2()*(38+u*40);
                OperatorStroke.Line(pt,pt-Vector2.UnitY*22,Color.GreenYellow,2,power);
            }
        }
        return false;
    }
}
