using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Items.Weapons.BlastCasters;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.BlastCasters;

internal static class BlastCasterVisuals
{
    internal static bool Visible(Vector2 at)
    {
        if (Main.dedServ || Main.gameMenu || !float.IsFinite(at.X) || !float.IsFinite(at.Y)) return false;
        Vector2 half = new Vector2(Main.screenWidth, Main.screenHeight) / Main.GameViewMatrix.Zoom / 2f;
        Vector2 center = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) / 2f;
        return Math.Abs(at.X - center.X) < half.X + 140 && Math.Abs(at.Y - center.Y) < half.Y + 140;
    }
    private static void Fire(Vector2 at, Vector2 velocity, int count)
    {
        if (!Visible(at)) return;
        for (int i=0; i<count; i++)
        {
            Dust d=Dust.NewDustPerfect(at, Terraria.ID.DustID.Torch,velocity+Main.rand.NextVector2Circular(2,2),100,default,1.4f);
            d.noGravity=true;
        }
    }
    internal static void Muzzle(Vector2 at, Vector2 aim, BlastCasterKind kind, int tick) => Fire(at, aim*2, 3);
    internal static void FluxWake(Vector2 at, Vector2 velocity, BlastCasterKind kind) => Fire(at,velocity*.15f,2);
    internal static void Hit(Projectile p,NPC target,Vector2 at,BlastCasterKind kind) => Fire(at,-Vector2.UnitY,4);
    internal static void ImpactParticles(Vector2 at,Vector2 aim,BlastCasterKind kind) => Fire(at,aim,8);
    internal static void Skill(Vector2 at,BlastCasterKind kind) => Fire(at,-Vector2.UnitY,8);
    internal static void HeatBurst(Vector2 at,bool burst) => Fire(at,-Vector2.UnitY,burst?8:3);
    internal static void Scorch(Vector2 at) => Fire(at,-Vector2.UnitY,1);
    internal static void RelayIdle(Vector2 at,float rotation) => Fire(at, rotation.ToRotationVector2(),2);
    internal static void DrawRelay(Vector2 at, float rotation, float opacity)
    {
        Main.instance.LoadProjectile(Terraria.ID.ProjectileID.Grenade);
        var t=Terraria.GameContent.TextureAssets.Projectile[Terraria.ID.ProjectileID.Grenade].Value;
        Main.EntitySpriteDraw(t,at-Main.screenPosition,null,Color.White*opacity,rotation,t.Size()/2,1,SpriteEffects.None);
    }
}

public sealed class BlastCasterImpactClock : GlobalNPC
{
    public override bool InstancePerEntity => true;
    internal ulong NextFlash;
}
