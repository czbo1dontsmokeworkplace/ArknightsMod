using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Pudding;

/// <summary>布丁的青色电荷、分段磁弧与逐跳节点反馈，叠加在链术士共用的完整雷弧结构上。</summary>
internal static class PuddingVisuals
{
    private const string Textures = "ArknightsMod/Content/Textures/";
    internal static readonly Color DeepCyan = new(22, 94, 151);
    internal static readonly Color Cyan = new(75, 200, 239);
    internal static readonly Color White = new(224, 251, 255);

    internal static void DrawFlyingCore(Projectile projectile)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(projectile.Center, 20, projectile.velocity.ToRotation(), Terraria.ID.ProjectileID.MagicMissile); }

    internal static void Flight(Vector2 start, Vector2 end, float intensity, int phase)
{ return; }

    internal static void BeginHop(Vector2 start, Vector2 end, float intensity, int seed, bool targetNode)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(end, Cyan, 2); }

    internal static void AdvanceHop(Vector2 start, Vector2 end, float intensity, int phase)
{ return; }

    internal static void Impact(Vector2 center, float intensity, int seed, bool firstHop)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Cyan, 5);
 if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item93 with { Volume = firstHop ? .28f : .17f, Pitch = firstHop ? .35f : .55f, MaxInstances = 4 }, center); }
}

/// <summary>每条磁弧只连接既定的两个节点；每个纹理片段都按实际尺寸归一化。</summary>


/// <summary>电荷和弹跳节点的收缩/扩散脉冲，由本模组粒子管理器更新。</summary>
