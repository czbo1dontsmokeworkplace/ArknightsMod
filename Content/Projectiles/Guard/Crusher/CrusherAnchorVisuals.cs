using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Items.Weapons.Guard.Crusher;
using ArknightsMod.Content.Projectiles.Charged;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Crusher;

internal static class CrusherAnchorVisuals
{
    private const CrusherKind Kind=CrusherKind.Ulpianus;
    internal static void Launch(Projectile q)
    {
        if(!CrusherVisuals.Visible(q.Center))return;
        SoundEngine.PlaySound(SoundID.DD2_MonkStaffSwing with{Volume=.7f,Pitch=-.45f,MaxInstances=3},q.Center);
        Vector2 axis=q.velocity.SafeNormalize(Vector2.UnitX);
        for(int i=0;i<10;i++){
            var d=Dust.NewDustPerfect(q.Center+Main.rand.NextVector2Circular(10,10),DustID.Water,
                -axis*Main.rand.NextFloat(2,5)+Main.rand.NextVector2Circular(2,2),70,default,1.1f);d.noGravity=true;
        }
    }
    internal static void Flight(Projectile q)
{ if (q.timeLeft % 6 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(q.Center, Color.LightBlue, 1); }
    internal static void DrawFlight(Projectile q,Vector2[] history,int samples,bool trailingChain=true)
{ Vector2 axis = q.velocity.SafeNormalize(Vector2.UnitX); float reach = CrusherRules.Reach(Kind) * 1.1f;
CrusherVisuals.DrawBlade(q.Center - axis * reach * .5f, q.Center + axis * reach * .5f, Kind, 1, false, 0); }
    internal static void DrawThrowTether(Projectile q)
    {
        if (!CrusherVisuals.Visible(q.Center)) return;
        Texture2D chain = TextureAssets.Chain.Value;
        Vector2 a = Main.player[q.owner].MountedCenter;
        Vector2 z = q.Center - q.velocity.SafeNormalize(Vector2.UnitX) * CrusherRules.Reach(Kind) * .55f;
        float length = Vector2.Distance(a, z);
        if (!float.IsFinite(length) || length > 1400) return;
        int count = Math.Clamp((int)(length / Math.Max(8, chain.Height * .75f * CrusherRules.SizeMultiplier)), 1, 120);
        Vector2 Point(float t) => Vector2.Lerp(a, z, t) + Vector2.UnitY * MathF.Sin(t * MathHelper.Pi) * Math.Min(65, length * .08f);
        for (int i = 0; i < count; i++)
        {
            Vector2 at = Point(i / (float)count), next = Point((i + 1f) / count);
            Main.EntitySpriteDraw(chain, (at + next) / 2 - Main.screenPosition, null, new Color(116, 170, 201),
                (next - at).ToRotation() - MathHelper.PiOver2, chain.Size() / 2, .9f * CrusherRules.SizeMultiplier, SpriteEffects.None);
        }
    }
    internal static void Impact(Projectile q)
{ if (!CrusherVisuals.Visible(q.Center)) return; global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(q.Center, Color.LightBlue, 6); SoundEngine.PlaySound(SoundID.DD2_MonkStaffGroundImpact with { Volume = .65f, Pitch = -.35f, MaxInstances = 3 }, q.Center); }
    internal static void DrawImpact(Projectile q)
{ return; }
}

// Networked cosmetic event: no additional damage, pull or hit immunity changes.
public sealed class CrusherAnchorFeedback:ModProjectile
{
    public override string Texture=>"Terraria/Images/MagicPixel";
    public override void SetDefaults(){Projectile.width=Projectile.height=2;Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.timeLeft=22;Projectile.netImportant=true;}
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>false;
    public override void AI(){if(Projectile.localAI[0]++==0)CrusherAnchorVisuals.Impact(Projectile);}
    public override bool PreDraw(ref Color lightColor){CrusherAnchorVisuals.DrawImpact(Projectile);return false;}
}
