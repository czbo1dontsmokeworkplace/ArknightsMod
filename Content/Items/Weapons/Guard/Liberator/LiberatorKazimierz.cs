using System;
using ArknightsMod.Systems.Gameplay.OperatorTags;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Liberator;

// Team synergy is off in ordinary solo play. Only native tagged Kazimierz allies can
// contribute; each contact chooses one closest caster. Direct true strikes do not
// create an item/projectile callback, so the enhancement cannot recurse.
public sealed class LiberatorKazimierzPlayer : ModPlayer
{
    public override void OnHitNPCWithItem(Item item,NPC target,NPC.HitInfo hit,int damageDone)
        => Trigger(target,damageDone);
    public override void OnHitNPCWithProj(Projectile projectile,NPC target,NPC.HitInfo hit,int damageDone)
    {
        if(projectile.GetGlobalProjectile<LiberatorFactionOrigin>().Verified)Trigger(target,damageDone);
    }
    private void Trigger(NPC npc,int damageDone)
    {
        if(Player.whoAmI!=Main.myPlayer||Main.netMode==NetmodeID.SinglePlayer||Player.team==0||
            damageDone<=0||npc.life<=0||!OperatorTagHelper.PlayerHasFaction(Player,OperatorFaction.Kazimierz))return;
        Player best=null;float d=380*380;
        foreach(Projectile p in Main.ActiveProjectiles)
        {
            if(p.owner==Player.whoAmI||p.ModProjectile is not LiberatorHeld {Kind:LiberatorKind.Mlynar,RemoteMode:3})continue;
            var m=Main.player[p.owner];if(m.team!=Player.team||!m.active||m.dead||
                m.HeldItem.ModItem is not MlynarWanderersSword)continue;
            float distance=Vector2.DistanceSquared(m.MountedCenter,npc.Center);
            if(distance<d){d=distance;best=m;}
        }
        if(best==null)return;
        var info=new NPC.HitInfo {
            Damage=Math.Max(1,(int)(best.GetWeaponDamage(best.HeldItem)*.12f)),DamageType=DamageClass.Generic,
            HitDirection=Math.Sign(npc.Center.X-Player.Center.X),Knockback=0,Crit=false };
        npc.StrikeNPC(info);
        NetMessage.SendStrikeNPC(npc,info);
    }
}
public sealed class LiberatorFactionOrigin : GlobalProjectile
{
    public override bool InstancePerEntity=>true;
    internal bool Verified {get; private set;}
    public override void OnSpawn(Projectile p,IEntitySource source)
    {
        // Confirm the original shot source; late-swapping a faction weapon cannot tag
        // an unrelated projectile that is already in flight.
        Verified=source is EntitySource_ItemUse s&&s.Player.whoAmI==p.owner&&
            OperatorTagHelper.PlayerHasFaction(s.Player,OperatorFaction.Kazimierz);
    }
}
