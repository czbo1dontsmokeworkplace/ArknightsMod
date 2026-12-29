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
    // The halo is a timing and targeting helper. Release belongs to the staff,
    // and common_heal_hit_01 only appears on patients accepted by TryTreat.
    public override bool PreDraw(ref Color lightColor) => false;
}
