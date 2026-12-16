using System;
using Microsoft.Xna.Framework;
using Terraria;
using static ArknightsMod.Content.OperatorSupport.AdvancedOperatorDispatcher;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private ulong windupStart, strikeAt, recoverAt;
    private int strikeFacing, strikeMode, lastSwing, lastAnimation;
    private bool striking, emitOnStrike;
    private bool InAction => striking && Main.GameUpdateCount < recoverAt;

    // A compressed windup still contains the authored anticipation. The event pose
    // occurs on the exact simulation tick on which its projectile becomes live.
    private void BeginAction(int actionMode, int lead, int tail, bool emit)
    {
        rig ??= AdvancedRig.Get(id);
        int savedMode = mode;
        mode = strikeMode = actionMode;
        series++;
        var next = rig.Find(Attack());
        mode = savedMode;
        if (next == null) return;
        active = next;
        left = 0;
        striking = true;
        emitOnStrike = emit;
        strikeFacing = facing;
        windupStart = Main.GameUpdateCount;
        strikeAt = windupStart + (ulong)lead;
        recoverAt = strikeAt + (ulong)tail;
        cooldown = lead + Math.Max(4, tail / 2);
    }

    private static float Contact(AdvancedRig.Clip clip) =>
        clip.Strike > 0 ? Math.Min(clip.Strike,clip.Frames.Length-1) : (clip.Frames.Length-1)*.38f;

    private float AttackFrame()
    {
        ulong now = Main.GameUpdateCount;
        float hit = Contact(active);
        if (now < strikeAt) return hit * (now-windupStart) / (strikeAt-windupStart);
        float t = Math.Clamp((now-strikeAt)/(float)(recoverAt-strikeAt), 0, 1);
        return MathHelper.Lerp(hit,active.Frames.Length-1,t);
    }

    private Vector2 Foot => body.Center + Vector2.UnitY * ((body.height*.5f-lift-1)*gravity);
    private Vector2 Socket(AdvancedRig.Clip clip, float frame, int dir)
    {
        // Authored muzzle bones are in Spine space. Constrain only missing and
        // offstage markers, e.g. IK handles of the unused back rig.
        var point = clip?.Anchor(frame) ?? Vector2.Zero;
        if (id == Wisadel && (point.X < 45 || point.Y > -85)) point = new(212,-179);
        if (id == Reed && point.Y > -70) point = new(253,-166);
        if (id == Oblivionis) point.X += 41;
        if (id == Fiammetta) point.X += 13;
        if (id == Bagpipe) point = new(386,-154);
        if (id == Mudrock && strikeMode==3) point = new(203,-93);
        if (id == Necrass && strikeMode is 2 or 3) point = new(125,-202);
        if (point.Y > -38 || point.Y < -520 || Math.Abs(point.X) > 520)
            point = id switch {
                Bagpipe => new(332,-166), Mudrock => new(220,-112), Nian => new(182,-174),
                Lin or Carnelian => new(40,-208), Chen => new(205,-168),
                _ => new(150,-181)
            };
        if (id is Entelechia or TexasAlter or Nian or Mudrock or Blaze or Gavial or Ulpianus or Chen)
            point.X = Math.Clamp(point.X,96,272);
        return Foot + (point * new Vector2(dir,gravity) * (size*Scale)).RotatedBy(lean*gravity);
    }

    internal Vector2 RaisedBow(int direction)
    {
        rig ??= AdvancedRig.Get(id);
        var clip=rig.Find("Skill_3_Loop");
        return Socket(clip,Contact(clip),direction);
    }

    private void AdvanceAction(OperatorWeaponRuntime runtime, Player fighter)
    {
        if (!InAction) striking = false;
        if (fighter == null) return;
        if (id is TexasAlter or Entelechia or Chen or Gavial or Bagpipe or Ulpianus or Nian or Blaze or Mudrock)
        {
            int animation = fighter.itemAnimation;
            bool swing = animation > lastAnimation || runtime.IsUsing && age-lastSwing >= 26;
            if (id == Mudrock && mode == 3 && global::ArknightsMod.Content.Projectiles.Defender.DefenderSkillRules.Meditating(fighter))
                swing=false;
            lastAnimation = animation;
            if (swing && !InAction && age-lastSwing >= 9)
            {
                int selected = fighter.GetModPlayer<global::ArknightsMod.Players.WeaponPlayer>().Skill + 1;
                int action = mode != 0 ? mode : id switch {
                    Entelechia or Blaze or Ulpianus when selected==1 => 1,
                    Bagpipe when selected==2 => 2,
                    _ => 0
                };
                int lead = id switch { Mudrock or Ulpianus => 12, Nian => 4, Chen => 6, _ => 7 };
                int tail = id switch { Chen when action==3 => 45, Mudrock or Ulpianus => 19, _ => 12 };
                if (Math.Abs(aim.X) > .12f) facing = Math.Sign(aim.X);
                BeginAction(action,lead,tail,true);
                lastSwing = age;
            }
        }
        if (!InAction) return;
        if (emitOnStrike && Main.GameUpdateCount >= strikeAt)
        {
            emitOnStrike=false;
            Vector2 at=Socket(active,Contact(active),strikeFacing);
            var axis = new Vector2(Math.Abs(aim.X)*strikeFacing,aim.Y);
            if(id==Typhon && strikeMode==3)
                axis=global::ArknightsMod.Content.Items.Weapons.Sniper.Typhon.TyphonBow.MortarDirection(fighter,runtime.PerformanceAim);
            fx.Fire(at,axis,strikeMode>=3);
        }
    }
}
