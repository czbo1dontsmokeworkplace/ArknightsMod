using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Players;
using ArknightsMod.Systems.Gameplay.Skill;

namespace ArknightsMod.Content.Projectiles.Guard.BladeRoutes;

// The ranged Lord release clock survives weapon swapping and attack-speed changes.
public sealed class LordShotClock : ModPlayer
{
    private ulong nextShot;
    internal int Sequence { get; private set; }
    internal bool TryRelease(ulong tick)
    {
        if(tick<nextShot)return false;
        nextShot=tick+BladeRouteRules.LordShotInterval;Sequence++;return true;
    }
}

internal static class BladeRouteCombat
{
    internal static bool Swinging(Player player)
    {
        foreach(var p in Main.ActiveProjectiles)
            if(p.owner==player.whoAmI && (p.ModProjectile is OperatorBladeSwing
                || p.ModProjectile is LordThornsSwing lord && lord.Progress < 1)) return true;
        return false;
    }
    internal static void Swing(Player player,IEntitySource source,int kind,int damage,float knockback)
    {
        if(player.whoAmI!=Main.myPlayer)return;
        Vector2 direction=new(player.direction,0);
        float duration=Math.Max(1,player.itemAnimationMax),scale=player.GetAdjustedItemScale(player.HeldItem);
        var skills=player.GetModPlayer<WeaponPlayer>();
        if(kind==7)
        {
            damage=(int)(damage*1.12f);
            if(skills.SkillActive){if(skills.Skill==0)damage=(int)(damage*2.9f);else if(skills.Skill==2){damage*=3;scale*=1.35f;}}
        }
        Projectile.NewProjectile(source,player.MountedCenter,direction,ModContent.ProjectileType<OperatorBladeSwing>(),damage,knockback,player.whoAmI,kind,duration,scale);
        Projectile.NewProjectile(source,player.MountedCenter,direction,ModContent.ProjectileType<OperatorBladeAura>(),damage,knockback,player.whoAmI,kind,duration,scale);
    }
    internal sealed class FrostleafAttack(Player owner)
    {
        internal readonly Item Weapon = owner.HeldItem;
        internal readonly bool IsSkillOne = owner.GetModPlayer<WeaponPlayer>().Skill == 0;
        internal readonly bool Empowered = owner.GetModPlayer<WeaponPlayer>().SkillActive;
        internal bool Resolved;
    }

    internal static void FrostleafHit(Player player, NPC target, FrostleafAttack attack = null)
    {
        var skills = player.GetModPlayer<WeaponPlayer>();
        if (attack != null && skills.Skill == 0)
        {
            // 斧头和本次挥砍生成的冰波共用这条记录，冰波晚命中也不会吃掉下一招的强化。
            if (player.whoAmI != Main.myPlayer || !ReferenceEquals(player.HeldItem, attack.Weapon)
                || !attack.IsSkillOne || attack.Resolved || attack.Empowered != skills.SkillActive)
                return;

            if (!attack.Empowered)
            {
                if (skills.CurrentSkill?.ChargeType == SkillChargeType.Attack && !skills.SkillRecoveryBlocked)
                {
                    attack.Resolved = true;
                    skills.OffensiveRecovery();
                }
                return;
            }
            attack.Resolved = true;
        }
        if(!skills.SkillActive)return;
        if(skills.Skill==0){target.AddBuff(BuffID.Frozen,180);skills.SkillActive=false;}
        else if(skills.Skill==1){target.AddBuff(BuffID.Slow,180);if(Main.rand.NextFloat()<.4f)target.AddBuff(BuffID.Frozen,120);}
    }
}
