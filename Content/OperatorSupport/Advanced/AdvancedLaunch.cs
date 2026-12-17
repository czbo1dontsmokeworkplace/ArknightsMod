using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Projectiles.Caster.Ebenholz;
using ArknightsMod.Content.Projectiles.Caster.Necrass;
using ArknightsMod.Content.Projectiles.Guard.Saki;
using ArknightsMod.Content.Projectiles.Medic.Closure;
using ArknightsMod.Content.Projectiles.Medic.ReedFlameShadow;
using ArknightsMod.Content.Projectiles.Phalanx;
using ArknightsMod.Content.Projectiles.Sniper.Artillery;
using ArknightsMod.Content.Projectiles.Sniper.Fiammetta;
using ArknightsMod.Content.Projectiles.Sniper.Rosmontis;
using ArknightsMod.Content.Projectiles.Sniper.Typhon;
using ArknightsMod.Content.Projectiles.Sniper.Wisadel;
using static ArknightsMod.Content.OperatorSupport.AdvancedOperatorDispatcher;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private readonly record struct Launch(int Identity, ulong Due, Vector2 Goal, int Direction, AdvancedRig.Clip Clip, bool Heavy);
    private readonly Dictionary<int,Launch> queued = new();
    private bool Waiting(Projectile p) => queued.TryGetValue(p.whoAmI,out var shot) && p.identity == shot.Identity;

    private bool QueueRelease(Projectile p)
    {
        var item = runtime.Performer;
        if (item == null) return false;
        int stance=Mode(item,id);
        int lead,tail;
        bool hold=true;
        switch(p.ModProjectile)
        {
            case RosmontisProjectileBase blade:
                // The device already has a native materialisation delay and falls from above.
                lead=(blade.ReadyTicks+p.MaxUpdates-1)/p.MaxUpdates; tail=19; hold=false; break;
            case WisdelShotLarge: lead=13;tail=22;break;
            case WisdelShotNormal: lead=5;tail=10;break;
            case EbenholzCube:
                lead=stance==1?3:6;tail=stance==1?7:12;break;
            case EbenholzRemnant:
                stance=2;lead=6;tail=14;hold=false;break;
            case ClosureScanShotProjectile: lead=6;tail=9;break;
            case FiammettaScorchingShell: stance=2;lead=7;tail=16;break;
            case FiammettaGrenade or FiammettaMortarShell:
                lead=16;tail=22;break;
            case ReedFlameShadowFlame:lead=6;tail=12;break;
            case NecrassGammaBlast when Vector2.DistanceSquared(p.Center,body.Center)<130*130:
                lead=7;tail=13;break;
            case TyphonAstralShot:lead=3;tail=16;break;
            case TyphonStar:lead=Math.Max(4,p.timeLeft-1);tail=25;hold=false;break;
            case PhalanxWave:lead=4;tail=15;hold=false;break;
            case SakiNoteCommon or SakiNote1 or SakiNote2Dark or SakiNote2Bright:
                if(Vector2.DistanceSquared(p.Center,body.Center)>160*160)return false;
                lead=4;tail=10;break;
            default:return false;
        }
        Vector2 goal = runtime.PerformanceAim;
        int dir = Math.Abs(goal.X-body.Center.X)>5 ? Math.Sign(goal.X-body.Center.X) : facing;
        if(p.ModProjectile is FiammettaMortarShell or FiammettaScorchingShell)
        {
            goal = new Vector2(p.ai[0],p.ai[1]);
            if (Math.Abs(goal.X-body.Center.X)>4) dir=Math.Sign(goal.X-body.Center.X);
        }
        // Keep simultaneous projectiles in a volley on the same authored event.
        bool volley = p.ModProjectile is not RosmontisProjectileBase && InAction && strikeMode==stance &&
            Main.GameUpdateCount < strikeAt + 3 && dir==strikeFacing;
        if (!volley)
        {
            facing=dir;
            downward=(goal-body.Center).SafeNormalize(Vector2.UnitX).Y*gravity>.45f;
            empowered=p.ModProjectile is WisdelShotLarge or EbenholzRemnant;
            BeginAction(stance,lead,tail,!hold);
            empowered=false;
        }
        if(!hold || !InAction) return true;
        var due = Math.Max(strikeAt,(ulong)Main.GameUpdateCount);
        if(p.ModProjectile is EbenholzCube && p.ai[2]>0)
        {
            // Stored notes use the same release point, keeping their native stagger.
            due+=(ulong)p.ai[2];
            p.ai[2]=0;
        }
        queued[p.whoAmI] = new(p.identity,due,goal,strikeFacing,active,stance>=3 || p.ModProjectile is WisdelShotLarge);
        return true;
    }

    // Wait before the native update, including its collision, trail cache and extraUpdates.
    // Secondary effects (explosions, marks, return trips) always keep their native origin.
    internal bool AwaitRelease(Projectile p)
    {
        if(!queued.TryGetValue(p.whoAmI,out var launch))return false;
        if(launch.Identity!=p.identity){queued.Remove(p.whoAmI);return false;}
        if(Main.GameUpdateCount<launch.Due)return true;
        queued.Remove(p.whoAmI);
        var at=Socket(launch.Clip,Contact(launch.Clip),launch.Direction);
        Vector2 initial = p.velocity;
        float speed=initial.Length();
        // Do not let a scaled pose shoot through a wall or beyond a point-blank target.
        if(!Collision.CanHitLine(body.Center,1,1,at,1,1))at=body.Center;
        float reach = (launch.Goal.X-body.Center.X)*launch.Direction;
        if(reach>0 && (at.X-body.Center.X)*launch.Direction>reach)
            at.X=body.Center.X+Math.Max(0,reach-3)*launch.Direction;
        Vector2 axis=(launch.Goal-at).SafeNormalize(new Vector2(launch.Direction,0));
        if(p.ModProjectile is FiammettaGrenade)
            p.velocity=ArtilleryBallistics.Lob(at,launch.Goal,p.ai[0],20);
        else if(p.ModProjectile is FiammettaMortarShell)
            p.velocity=new Vector2(launch.Direction*8f,-.16f*gravity);
        else if(p.ModProjectile is FiammettaScorchingShell)
            p.velocity=new Vector2(launch.Direction*.84f,-.54f*gravity)*speed;
        else if(speed>.01f)
        {
            float spread = 0;
            if(p.ModProjectile is ReedFlameShadowFlame or SakiNoteCommon or SakiNote1 or SakiNote2Bright or SakiNote2Dark)
                spread = Math.Clamp(MathHelper.WrapAngle(initial.ToRotation()-(launch.Goal-p.Center).ToRotation()),-.28f,.28f);
            p.velocity=axis.RotatedBy(spread)*speed;
        }
        p.Center=at;
        if(p.oldPos?.Length>0)Array.Fill(p.oldPos,p.position);
        if (!Main.dedServ && WeaponLightEvents.DeferredMuzzle(p))
            ModContent.GetInstance<WeaponLightEvents>().EmitMuzzle(p);
        fx.Fire(at,p.velocity.SafeNormalize(axis),launch.Heavy);
        return false;
    }
}
