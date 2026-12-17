using System;
using Microsoft.Xna.Framework;
using Terraria;
using ArknightsMod.Content.Items.Weapons.Caster.Ebenholz;
using ArknightsMod.Content.Items.Weapons.Guard.Oblivionis;
using ArknightsMod.Content.Projectiles.Caster.Ebenholz;
using ArknightsMod.Content.Projectiles.Guard.Saki;
using ArknightsMod.Content.Projectiles.Medic.Closure;
using ArknightsMod.Content.Projectiles.Sniper.Rosmontis;
using ArknightsMod.Content.Projectiles.Sniper.Wisadel;
using ArknightsMod.Content.Projectiles.Specialist.TexasAlter;
using ArknightsMod.Players;
using static ArknightsMod.Content.OperatorSupport.AdvancedOperatorDispatcher;
using ArknightsMod.Content.Projectiles.Supporter.Tragodia.NormalAttack;
using Wave = ArknightsMod.Content.Items.Weapons.Supporter.Tragodia.Tragodia.TragodiaWaveSpawner;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class FieldOperator
{
    private AdvancedPerformance presentation;
    internal AdvancedPerformance Presentation => presentation;
}

internal sealed partial class AdvancedPerformance(int id, Projectile body, OperatorWeaponRuntime runtime)
{
    internal float Scale => AdvancedDeployment.Height / (size * Data(id).Height);
    private readonly AdvancedEffects fx = new(id);
    private readonly float size = id switch
    {
        Wisadel => .180f, Rosmontis => .171f, Tragodia => .193f, Closure => .194f,
        Ebenholz => .18f, Oblivionis => .21f, Entelechia => .16f, Chen => .199f,
        Typhon => .172f, Necrass => .174f, Bagpipe => .17f, Mudrock => .18f, Ulpianus => .18f,
        Nian => .196f, _ => .187f
    };
    private AdvancedRig rig;
    private AdvancedRig.Clip active;
    private int age, mode, facing = 1, gravity = 1, series, cooldown, duration, left;
    private bool downward, landed, empowered;

    private float start, stride, move, lift, lean;
    private Vector2 aim = Vector2.UnitX;

    internal bool DrawReplacement(Projectile shot) => Waiting(shot) || fx.DrawReplacement(shot);

    internal void Spawn(Projectile shot)
    {
        if(QueueRelease(shot))return;
        switch(shot.ModProjectile)
        {
            case TragodiaNormalAttack:
                fx.Impact(shot.Center,mode==3); break;
            case global::ArknightsMod.Content.Projectiles.Sniper.Fiammetta.FiammettaExplosion:
                fx.Impact(shot.Center,shot.ai[0]==3);break;
            case WisdelExplode: fx.Impact(shot.Center,true);break;
            case WisdelHitNormal: fx.Impact(shot.Center,false);break;
            case RosmontisProjectileExplosionInGround or RosmontisProjectileExplosionInAir:
                fx.Impact(shot.Center,shot.ai[0]>=2);break;
            case ClosureLaserImpactProjectile or ClosureHitBurstProjectile:
                fx.Impact(shot.Center,false); break;
            case ClosureMarkLaserProjectile:
                if(!InAction)BeginAction(3,3,10,true);
                break;
            case Wave:
                fx.Cue(shot.Center);
                if(!InAction) BeginAction(Mode(runtime.Performer,id),7,20,true);
                break;
            case SakiSwordWhite or SakiSwordBlack:
                if(!InAction)BeginAction(Mode(runtime.Performer,id),5,12,true);
                break;
            case BlueberryDarkChocolateProjectile:
                if(!InAction)BeginAction(0,4,12,true);
                break;
        }
    }

    internal void Hit(Projectile shot, NPC npc)
    {
        if (id is Wisadel or Closure or Fiammetta) return;
        Vector2 contact=Vector2.Clamp(shot.Center,npc.position,npc.position+npc.Size);
        fx.Impact(contact,mode>=3 || id==TexasAlter);
    }

    private static int Mode(Player p, int id)
    {
        if (p == null) return 0;
        if (id == Wisadel) return p.wisdel().mode == 1 ? 3 : 2;
        if (p.HeldItem.ModItem is OblivionisSword sword) return sword.skills;
        if (id == Ebenholz) return p.GetModPlayer<EbenholzStaffPlayer>().Mode;
        if (id == TexasAlter) return 0;
        var skills = p.GetModPlayer<WeaponPlayer>();
        return skills.SkillActive ? skills.Skill + 1 : 0;
    }

    private void Play(string name, int ticks)
    {
        if (InAction) return;
        var next = rig.Find(name);
        if (next == null) return;
        active = next;
        start = 0;
        duration = left = ticks;
    }

    internal void Update(Projectile p, OperatorWeaponRuntime runtime, int direction, int grav, bool flying)
    {
        rig ??= AdvancedRig.Get(id);
        age++;
        facing = InAction ? strikeFacing : direction;
        gravity = grav;
        if (left > 0) left--;
        if (cooldown > 0) cooldown--;
        var fighter = runtime.Performer;
        if (fighter != null)
        {
            aim = (runtime.PerformanceAim - p.Center).SafeNormalize(new Vector2(facing, 0));
            downward = aim.Y * gravity > .38f;
        }
        if (p.ai[2] == 0 && !landed)
        {
            landed = true;
            Play(id == TexasAlter ? "Start_3" : "Start", 28);
            // Transit already drops the actor. Continue from the landing portion of the clip.
            start = id switch
            {
                Wisadel => 11, Rosmontis => 7, Closure => 8, TexasAlter => 12,
                Reed or Bagpipe or Chen or Nian or Ulpianus or Carnelian or Blaze or Mudrock => 13,
                _ => 5
            };
            fx.Land();
        }
        int current = Mode(fighter, id);
        if (current != mode && fighter != null)
        {
            int old = mode;
            mode = current;
            if (mode != 0 && (id != Wisadel || mode == 3)) fx.Activate();
            if (id == Oblivionis && mode is 2 or 3) Play(mode == 2 ? "Skill_2_Trans_A" : "Skill_2_Trans_B", 14);
            else if (id == Lin && mode==2) Play("Skill_3_Begin",13);
            else if (id == Fiammetta && mode==3) Play("Skill_Begin",15);
            else if (id == Mudrock && mode==3) Play("Skill_2_Begin",14);
            else if (mode == 0 && old >= 2) Play(old == 2 ? "Skill_2_End" : "Skill_3_End", 17);
            else if (mode >= 2) Play(mode == 2 ? "Skill_2_Begin" : "Skill_3_Begin", 15);
            else if (mode == 1 && id == Ebenholz) Play("Skill_1_Begin", 9);
        }

        AdvanceAction(runtime,fighter);
        move = MathHelper.Lerp(move, Math.Clamp(MathF.Abs(p.velocity.X) / 4f, 0f, 1f), .18f);
        stride += .08f + move * .24f;
        lean = MathHelper.Lerp(lean, Math.Clamp(p.velocity.X * .013f, -.115f, .115f), .19f);
        lift = flying ? 5 + 3 * MathF.Sin(age * .09f) : move * 3.5f * MathF.Abs(MathF.Sin(stride));
        fx.Tick(p.Center, mode, gravity, facing, Scale, flying || move > .55f);
    }

    internal void Prepare(int cell)
    {
        if (rig == null) return;
        var clip = InAction || left > 0 ? active : rig.Find(Rest()) ?? rig.Find("Idle");
        float frame = InAction ? AttackFrame() : left > 0 ? MathHelper.Lerp(start, clip.Frames.Length - 1, 1f - left / (float)duration) : age * .5f;
        if(InAction && id==Typhon && strikeMode==3 && Main.GameUpdateCount<strikeAt)
        {
            clip=rig.Find("Skill_3_Begin") ?? clip;
            frame=Math.Min(clip.Frames.Length-1,(Main.GameUpdateCount-windupStart)*.82f);
        }
        rig.Prepare(cell, clip, frame, new Vector2(size * facing, size * gravity) * Scale, lean * gravity);
    }

    internal void Draw(Projectile p, Color light, float opacity)
    {
        if (rig == null) return;
        var foot = Foot - Main.screenPosition;
        fx.Behind(foot, opacity);
        Color tint = Color.Lerp(new Color(light.R, light.G, light.B), Color.White, .74f);
        rig.Draw(foot, tint * opacity);
        fx.Front(foot, opacity);
    }
}
