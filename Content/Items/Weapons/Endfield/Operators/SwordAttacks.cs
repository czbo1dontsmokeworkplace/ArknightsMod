using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Endfield.Yvonne;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

public abstract class OperatorSwing : OperatorAttack
{
    // A short pull-back, an immediate cut, then a long braking arc. The
    // weapon's original animation length still controls the combo cadence.
    private float Release => Frames * (Kind == Kit.Chen ? .10f : Kind == Kit.Kay ? .16f : .13f);
    private float Finish => Frames * .82f;
    private float Bias => (Kind == Kit.Chen ? .46f : Kind == Kit.Kay ? -.18f : .14f)
        - (Heavy ? .1f : 0) + .09f * Signed(1);
    internal float Progress(float frame)
    {
        float t = Math.Clamp((frame - Release) / (Finish - Release), 0f, 1f);
        float left = 1 - t;
        return 1 - left * left * (1 - Bias * t);
    }

    // Keep the aim and full extension fixed. Vary the backswing and the
    // trailing wrist angle independently, fading both out at contact.
    internal float Arc(float frame, float u, float start, float end)
    {
        float sign = MathF.Sign(end - start);
        float strength = Math.Min(1, MathF.Abs(end - start) / 2);
        float wind = 1 - EaseOut(frame / Release);
        float settle = EaseOut((frame - Finish) / (Frames - Finish));
        float from = Signed(2) * .16f + sign * wind * .32f;
        float to = Signed(3) * .21f - sign * settle * (Heavy ? .25f : .14f);
        float side = 2 * u - 1;
        return MathHelper.Lerp(start, end, u) + strength * side * side * (side < 0 ? from : to);
    }

    // timeLeft is decremented between AI and draw. Render the sampled pose.
    internal int DrawFrame => Math.Max(0, Age - 1);
    internal float Sweep => Progress(Age);
    internal float DrawSweep => Progress(DrawFrame);
    internal abstract Vector2 Tip(float frame);
    internal virtual bool Swinging => Action == Move.Normal;
    private Vector2[] samples;
    private int sampleCount;
    private float sweepWidth;
    internal void Swing(float factor, float thickness, bool both = false)
    {
        Projectile.Center = Hand;
        Vector2 tip = Tip(Age);
        Pose(tip.ToRotation(), both);
        float span = Sweep - Progress(Age - 1);
        sampleCount = 0;
        if (span > 0)
        {
            Hit(0, Hand, Hand + tip, thickness, factor);
            // Dense samples on the fast first frames keep thin targets from
            // falling through the swing. Reuse the same arc for every NPC.
            samples ??= new Vector2[48];
            sweepWidth = thickness * 2;
            sampleCount = Math.Clamp((int)MathF.Ceiling(span * 80) + 1, 3, samples.Length);
            for (int i = 0; i < sampleCount; i++)
                samples[i] = Hand + Tip(Age - i / (sampleCount - 1f));
        }
        if (Age == (int)Release + 1)
            Sound(Kind == Kit.Chen ? EndfieldSound.RimeSwing : EndfieldSound.ForgeSwing, .47f,
                (Kind == Kit.Chen ? .25f : Kind == Kit.Kay ? -.30f : -.06f) + (Step % 3 - 1) * .09f + Signed(4)*.052f);
    }

    public override bool? Colliding(Rectangle box, Rectangle target)
    {
        if (base.Colliding(box, target) == true) return true;
        if (!Swinging) return false;
        for (int i = 0; i < sampleCount; i++)
        {
            float d = 0;
            if (Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(), Hand,
                samples[i], sweepWidth, ref d)) return true;
        }
        return false;
    }
}

public sealed partial class RiverCut : OperatorSwing
{
    internal override Kit Kind => Kit.Chen;
    internal override bool Swinging => Action is Move.Normal or Move.Skill;
    internal override Vector2 Tip(float frame)
    {
        float u = Progress(frame);
        float pull = MathF.Sin(MathF.PI * u);
        float arc = Action == Move.Skill ? Arc(frame, u, 1.14f, -1.76f) : Step switch
        {
            0 => Arc(frame, u, -1.93f, 1.22f), 1 => Arc(frame, u, 1.53f, -1.73f),
            2 => Arc(frame, u, .25f, -.25f), 3 => Arc(frame, u, -2.24f, 2.21f),
            _ => Arc(frame, u, 1.92f, -1.92f)
        };
        float len = Action == Move.Skill ? 137 : Step == 2 ? 145 : Heavy ? 123 : 104;
        return Axis.RotatedBy(arc * Face) * (len * (.67f + .33f * pull));
    }

    internal static float CutAngle(int i) => i switch { 0 => -.64f, 1 => .74f, 2 => .09f, 3 => -1.24f,
        4 => 1.1f, 5 => -.25f, _ => -1.56f };
    internal override void UpdateAction()
    {
        if (Swinging)
        {
            Swing(Action == Move.Skill ? 2.9f : Heavy ? 1.8f : Step == 2 ? 1.19f : 1, 14);
            if (Action == Move.Skill && Sweep > .36f && Sweep < .94f)
                Hit(0, Hand + Axis * 65 + Vector2.UnitY * 24, Hand + Axis * 80 - Vector2.UnitY * 132, 54, 2.9f);
            if (Action == Move.Skill && Sweep >= .36f && Progress(Age-1) < .36f) Sound(EndfieldSound.TideWave, .43f, .24f);
            Light(Hand + Tip(Age) * .8f, new(.06f, .32f, .3f));
            return;
        }
        bool ult = Action == Move.Ultimate;
        if (ult && Age < 49) Track(540);
        Projectile.Center = Point;
        if (ult) Pose(Axis.ToRotation() - Face * 1.65f);
        if (Age == 0) Sound(ult ? EndfieldSound.RimeBloom : EndfieldSound.RimeSwing, .65f);
        if (!ult)
        {
            if (Age is >= 4 and <= 8)
                Hit(0, Origin, Point + Axis * 95 - Vector2.UnitY * 45, 55, 2.25f);
            return;
        }
        int elapsed = Age - 6;
        if (elapsed < 0) return;
        int cut = Math.Min(6, elapsed / 7);
        int time = elapsed - cut * 7;
        if (time == 0) Sound(cut == 6 ? EndfieldSound.RimeBurst : EndfieldSound.RimeSwing,
            cut == 6 ? .85f : .48f, cut == 6 ? -.13f : cut * .08f);
        if (time < 3)
        {
            Vector2 blade = CutAngle(cut).ToRotationVector2() * (cut == 6 ? 190 : 134);
            blade.X *= Face;
            Hit(cut, Point - blade, Point + blade, cut == 6 ? 92 : 50, cut == 6 ? 5.4f : 1.6f);
            Light(Point, new(.2f, .91f, .77f));
        }
    }

    internal override void Modify(NPC n, ref NPC.HitModifiers modifiers)
    {
        if (Mine) modifiers.SourceDamage *= 1f + State.Stacks * .08f;
    }
    internal override void Impact(NPC n, bool first)
    {
        if (Action != Move.Normal && first) State.Stack();
        if (Action is Move.Skill or Move.Chain) n.AddBuff(ModContent.BuffType<AirLift>(), 25);
        if (Action == Move.Skill || Heavy) n.AddBuff(ModContent.BuffType<WindBreak>(), 215);
        if ((Action == Move.Skill || Heavy || n.HasBuff<WindBreak>() || EndfieldCombat.DefenseBroken(n)) &&
            Action is Move.Normal or Move.Skill && State.Combo.CanPulse && n.active &&
            FollowUp(Move.Chain, n.Center, n, 22)) State.Combo.Pulse(116);
    }
    public override void DrawEndfieldFx() => DrawRiver();
    partial void DrawRiver();
}

public sealed partial class OriginiumSequence : OperatorSwing
{
    internal override Kit Kind => Kit.Endmin;
    internal override Vector2 Tip(float frame)
    {
        float u = Progress(frame), surge = MathF.Sin(MathF.PI * u);
        float a = Step switch
        {
            0 => Arc(frame,u,-2.15f,2.15f), 1 => Arc(frame,u,1.3f,-2.15f),
            2 => Arc(frame,u,-2.33f,2.39f), 3 => Arc(frame,u,.37f,-.15f),
            _ => Arc(frame,u,-1.89f,.99f)
        };
        Vector2 v = a.ToRotationVector2();
        v.Y *= Face * (Step is 0 or 2 ? .42f : 1);
        return v.RotatedBy(Axis.ToRotation()) * (82 + surge * (Step == 3 ? 88 : Heavy ? 76 : 52));
    }

    internal override void UpdateAction()
    {
        if (Action == Move.Normal)
        {
            Swing(Heavy ? 2.16f : Step == 2 ? 1.34f : 1f, 19, Heavy);
            Light(Hand + Tip(Age) * .7f, new(.49f, .33f, .02f));
            return;
        }
        bool ult = Action == Move.Ultimate;
        bool chain = Action == Move.Chain;
        if (Action == Move.Echo)
        {
            Projectile.Center = Point;
            if (Age == 1) Sound(EndfieldSound.PistolShatter, .52f, -.45f);
            if (Age is >= 2 and <= 4) Hit(0, Point, 110, 2.62f);
            return;
        }
        if (chain)
        {
            Projectile.Center = Point;
            if (Age == 0) Sound(EndfieldSound.RelayCast, .55f, -.3f);
            if (Age is >= 6 and <= 8) Hit(0, Origin, Point, 63, 1.56f);
            return;
        }
        Projectile.Center = Origin;
        Pose(Axis.ToRotation() - Face * (Age < (ult ? 24 : 9) ? 1.75f : -.6f), true);
        int start = ult ? 24 : Math.Max(4, Frames / 3);
        if (Age == 1) Sound(ult ? EndfieldSound.ForgeAwaken : EndfieldSound.ForgeSwing, .64f, -.32f);
        if (Age == start) Sound(ult ? EndfieldSound.RelayDrop : EndfieldSound.ForgeBurst, .78f, -.27f);
        int elapsed = Age - start;
        if (elapsed < 0 || elapsed > (ult ? 21 : 6)) return;
        if (!ult) Hit(0, Origin, Origin + Axis * 175, 64, 3.5f);
        else
        {
            // A single advancing fan, with a second damage event only for shattered crystals.
            float distance = 24 + Math.Min(elapsed, 18) * 19;
            Hit(0, Origin + Axis * distance, 56 + distance * .34f, 12f);
        }
        Light(Origin + Axis * (45 + elapsed * 13), new(.88f,.5f,.04f));
    }

    public override bool? Colliding(Rectangle box, Rectangle other)
    {
        if (Action != Move.Ultimate) return base.Colliding(box, other);
        Vector2 to = Vector2.Clamp(Origin, other.TopLeft(), other.BottomRight()) - Origin;
        float f = Vector2.Dot(to, Axis);
        return f >= -16 && f <= Math.Min((Age - 23) * 23 + 54, 392) &&
            MathF.Abs(to.X * Axis.Y - to.Y * Axis.X) <= 44 + f * .72f;
    }
    internal override void Modify(NPC n, ref NPC.HitModifiers modifiers)
    {
        if (n.HasBuff<PrismLock>()) modifiers.SourceDamage *= 1.2f;
    }
    internal override void Impact(NPC n, bool first)
    {
        if (Action == Move.Chain)
        {
            n.AddBuff(ModContent.BuffType<PrismLock>(), 195);
            return;
        }
        if (Action is Move.Echo || !n.active) return;
        if ((Action is Move.Skill or Move.Ultimate || Heavy) && n.HasBuff<PrismLock>() &&
            FollowUp(Move.Echo, n.Center, n, 23))
            n.RequestBuffRemoval(ModContent.BuffType<PrismLock>());
        if ((Action is Move.Skill or Move.Normal) && State.Combo.CanPulse && !n.HasBuff<PrismLock>() &&
            FollowUp(Move.Chain, n.Center, n, 28)) State.Combo.Pulse(130);
    }

    public override void DrawEndfieldFx() => DrawPrism();
    partial void DrawPrism();
}
