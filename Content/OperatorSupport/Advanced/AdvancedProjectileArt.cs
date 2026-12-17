using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using ArknightsMod.Content.Projectiles.Guard.Entelechia;
using ArknightsMod.Content.Projectiles.Sniper.Typhon;
using ArknightsMod.Content.Projectiles.Caster.Ebenholz;
using ArknightsMod.Content.Items.Weapons.Guard.Chen;
using ArknightsMod.Content.Projectiles.Defender;
using ArknightsMod.Content.Projectiles.Guard.Blaze;
using ArknightsMod.Content.Projectiles.Guard.Gavial;
using ArknightsMod.Content.Projectiles.Guard.Crusher;
using ArknightsMod.Content.Projectiles.Sniper.Fiammetta;
using ArknightsMod.Content.Projectiles.Vanguard.Spears;
using ArknightsMod.Content.Projectiles.Guard.Saki;
using ArknightsMod.Content.Projectiles.Medic.Closure;
using ArknightsMod.Content.Projectiles.Sniper.Wisadel;
using ArknightsMod.Content.Projectiles.Specialist.TexasAlter;
using ArknightsMod.Content.Projectiles.Supporter.Tragodia.SP3;
using Drama = ArknightsMod.Content.Projectiles.Supporter.Tragodia.EffectImage;
using Terraria.ModLoader;
using static ArknightsMod.Content.OperatorSupport.AdvancedOperatorDispatcher;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedEffects
{
    // Suppress only the corresponding duplicate native sprites. Their AI, contact,
    // ammunition, damage, and targeting continue in the original weapon context.
    internal bool DrawReplacement(Projectile p)
    {
        if (atlas == null) return false;
        Vector2 at = p.Center - Main.screenPosition;
        switch (p.ModProjectile)
        {
            case SP3ExtraVisual or SP3Wave or Drama.LightParticle:
                // The handheld skill uses three 800 px beams. The field variant uses
                // one bounded coil and a travelling wave at the original impact instead.
                return true;
            case ClosureTargetMarkProjectile:
                Reticle(at,14+2*Sin(Clock*4),.76f,MathHelper.PiOver4);
                return true;
            case EntelechiaScythe_Projectile or CommandCenterPet or TyphonDraw or sw_Proj_1 or sw_Proj_2:
                // These held sprites are already animated parts of the front skeleton.
                return true;
            case EbenholzOrbit:
                return true;
            case DefenderHoldout shield:
                if (shield.Guarding)
                {
                    at -= Vector2.UnitY * (21*scale);
                    Paint(Stamp.Bubble, at, 42, 65, p.rotation, MainColor, .42f);
                    Paint(Stamp.Arc, at, 44, 69, p.rotation, Accent, .83f);
                }
                return true;
            case FiammettaCannonHoldout or VanguardSpearHoldout or Wisdel_Probe:
                // The front rig already includes the weapon and its moving parts.
                return true;
            case CrusherHeldBlade blade:
                if (blade.IsCharging)
                {
                    float range = 37 + 32 * blade.ChargeProgress;
                    Paint(Stamp.Ripple,at,range,range,Clock,MainColor,.72f);
                }
                // Keep the native charged trail and the three authored sweep layers.
                return false;
            case BlazeChainsawHoldout or GavialChainsawHoldout:
                // Keep a moving hot edge at the real weapon contact.
                if (recoil > 0) Paint(Stamp.Spark,source-Main.screenPosition,17,17,Clock*3,Accent,.56f);
                return true;
            case ClosureShieldProjectile or ClosureSkillSquareEffect or ClosurePartialSquareProjectile:
                return true;
            case WisdelExplode burst:
                if (burst.timer is > 0 and < 41)
                {
                    float k = burst.timer / 41f;
                    var art = ModContent.Request<Texture2D>("ArknightsMod/Content/Projectiles/Sniper/Wisadel/WisdelExplode", AssetRequestMode.ImmediateLoad).Value;
                    var width = 136f + 135f * Out(Math.Min(1, k * 3));
                    Main.spriteBatch.Draw(art, at - Vector2.UnitY * 19, null, Color.White * (.88f * (1-k)),
                        0, art.Size() * .5f, width / art.Width, SpriteEffects.None, 0);
                }
                return true;
            case WisdelHitNormal or WisdelShotBigCircle or ClosureHitBurstProjectile or ClosureMuzzleFlashProjectile
                or SakiSlashHit or SakiSlashHit2 or SakiSwordWhite or SakiSwordBlack or Drama.Light:
                return true;
            case BlueberryDarkChocolateProjectile:
                return true; // The wrist and both blades belong to the animated rig.
            case { Name: "Skill_3_Attack_Proj" } when id == Chen:
                if (p.velocity.LengthSquared()>1f)
                {
                    Vector2 v=p.velocity.SafeNormalize(Vector2.UnitX);
                    Line(at-v*37,at+v*22,2.1f,MainColor,.93f);
                    Line(at-v*16,at+v*26,.91f,Accent,.91f);
                }
                return true;
            case SakiNoteIdle or SakiNote2Bright or SakiNote2Dark or SakiNote1 or SakiNoteCommon:
                Color c = p.ModProjectile is SakiNote2Dark ? Accent : MainColor;
                float angle = p.velocity.ToRotation();
                var previous = at;
                float length = 0;
                for (int i = 1; i < p.oldPos.Length; i++)
                {
                    if (p.oldPos[i] == Vector2.Zero) break;
                    var next = p.oldPos[i] + p.Size*.5f - Main.screenPosition;
                    length += Vector2.Distance(next, previous);
                    if (length > 87f) break;
                    float f = 1-length/87f;
                    Line(previous,next,3*f,c,.63f*f);
                    previous = next;
                }
                Glow(at,26,c,.58f);
                Paint(Stamp.Crystal,at,17,17,angle,Color.White,.95f,true,p.whoAmI%4);
                Paint(Stamp.Star,at,8,12,angle,Color.White,.9f);
                return true;
            default: return false;
        }
    }

}
