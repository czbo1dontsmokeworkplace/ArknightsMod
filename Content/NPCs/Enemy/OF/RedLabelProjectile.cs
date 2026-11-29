using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.OF;

/// <summary>红标敌人的射击弹幕：沿用原版敌对子弹的飞行、伤害判定和物块碰撞。</summary>
public abstract class RedLabelProjectile : ModProjectile
{
    public override void SetDefaults()
    {
        Projectile.CloneDefaults(ProjectileID.BulletDeadeye);
        AIType = ProjectileID.BulletDeadeye;
    }

    public override void PostAI()
    {
        // 原图尖端朝上；补转 90 度后，让尖端始终指向飞行方向。
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
    }
}

/// <summary>渗透者使用第一张红色箭矢贴图。</summary>
public sealed class RedLabelPenetrationProjectile : RedLabelProjectile
{
    public override string Texture
        => "ArknightsMod/Content/NPCs/Enemy/OF/Red_Label_Penetration/hbjjs-proj";
}

/// <summary>根除者使用第二张黄色箭矢贴图。</summary>
public sealed class RedLabelEraseeProjectile : RedLabelProjectile
{
    public override string Texture
        => "ArknightsMod/Content/NPCs/Enemy/OF/Red_label_Erase/jjs-proj";
}
