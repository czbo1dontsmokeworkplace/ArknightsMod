using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Endfield.Perlica;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

public sealed partial class PicnicStrike : OperatorSwing
{
    internal override Kit Kind => Kit.Kay;
    private int slam => Math.Max(5, Frames * 3 / 5);
    internal int Smash => slam;
    internal Vector2 Landing => Origin + Axis * Math.Min(118, Vector2.Distance(Origin, Point));
    internal override Vector2 Tip(float frame)
    {
        float u = Progress(frame);
        float angle = Step switch
        {
            0 => Arc(frame,u,-1.63f,1.37f), 1 => Arc(frame,u,2.05f,-1.73f),
            2 => Arc(frame,u,-2.6f,2.28f), 3 => Arc(frame,u,.4f,-.42f),
            _ => Arc(frame,u,-2.51f,.74f)
        };
        return Axis.RotatedBy(angle * Face) * (78 + (Heavy ? 69 : 44) * MathF.Sin(MathF.PI * u));
    }
    internal Vector2 WeaponAt(float frame)
    {
        if (Action == Move.Skill)
        {
            float t = Math.Clamp(frame / slam, 0, 1);
            return Vector2.Lerp(Origin, Landing, t*t) - Vector2.UnitY * (4*t*(1-t)*(107+Signed(12)*9));
        }
        if (frame <= 51)
        {
            float turn = frame * MathHelper.TwoPi / 17f;
            float a = turn + .28f * MathF.Sin(turn) - 1.65f;
            return Hand + new Vector2(MathF.Cos(a) * 127 * Face, MathF.Sin(a) * 64);
        }
        float v = Math.Clamp((frame - 51) / 16f, 0, 1);
        Vector2 launch = Hand + new Vector2(-10*Face, -64);
        return Vector2.Lerp(launch, Point, EaseOut(v)) - Vector2.UnitY * (4*v*(1-v)*(73+Signed(13)*9));
    }

    internal void Recall(OperatorState state)
    {
        if (Action != Move.Tool || !Mine || !Projectile.active) return;
        state.Stack();
        Projectile.Kill();
    }

    private void Pickup()
    {
        bool snack = Action == Move.Snack;
        float t = Math.Clamp(Age / 26f, 0, 1);
        Projectile.Center = Vector2.Lerp(Origin, Point, t) - Vector2.UnitY *
            (MathF.Sin(t * MathF.PI) * (snack ? 66 : 51) + 4 * MathF.Sin(Age * .13f));
        Light(Projectile.Center, new(.32f, .22f, .04f));
        if (Age < 22 || !Mine || !Owner.WithinRange(Projectile.Center, snack ? 76 : 41)) return;
        Sound(EndfieldSound.ShoreHit, .28f, .63f);
        if (!snack) { Recall(State); return; }
        EndfieldCombat.Recover(Owner, 12);
        int life = Math.Min(8, Owner.statLifeMax2 - Owner.statLife);
        if (life > 0) Owner.Heal(life);
        Projectile.Kill();
    }

    internal override void UpdateAction()
    {
        switch (Action)
        {
            case Move.Tool:
            case Move.Snack:
                Pickup();
                return;
            case Move.Normal:
                Swing(Heavy ? 2f : Step == 3 ? 1.36f : 1.12f, 23, true);
                Light(Hand + Tip(Age), new(.5f,.28f,.04f));
                return;
            case Move.Skill:
                Projectile.Center = WeaponAt(Age);
                Pose((Projectile.Center - Hand).ToRotation(), true);
                if (Age == 1) Sound(EndfieldSound.ForgeAwaken, .5f, .44f);
                if (Age == slam) Sound(EndfieldSound.ForgeBurst, .78f, -.08f);
                if (Age >= slam && Age < slam + 4) Hit(0, Landing, 130 + Step * 16, 3.3f + Step * 1.15f);
                break;
            case Move.Chain:
                float progress = Math.Min(1f, Age / 11f);
                Projectile.Center = Vector2.Lerp(Origin, Point, EaseOut(progress))
                    - Vector2.UnitY * ((53 + 11*Signed(14)) * MathF.Sin(MathF.PI * progress));
                if (Age == 0) Sound(EndfieldSound.ShoreThrow, .53f, -.4f);
                if (Age is >= 11 and <= 13) Hit(0, Point, 94, 1.53f);
                if (Age is >= 17 and <= 19) Hit(1, Point, 114, 1.35f);
                if (Age == 17)
                {
                    Sound(EndfieldSound.ShoreHit, .69f, -.29f);
                    Vector2 drift = new(Face * (Step == 1 ? -70 : Step == 0 ? 46 : 90), 26);
                    FollowUp(Move.Tool, WandererTargeting.ClampPoint(Point, Point + drift, 106),
                        null, 720, Step, Point);
                }
                break;
            case Move.Ultimate:
                Projectile.Center = WeaponAt(Age);
                Pose((Projectile.Center - Hand).ToRotation(), true);
                if (Age < 51)
                {
                    if (Age % 17 == 1) Sound(EndfieldSound.ForgeSwing, .73f, -.52f);
                    Hit(Age / 17, Hand, Projectile.Center, 63, 2.6f);
                }
                if (Age == 52) Sound(EndfieldSound.ShoreThrow, .7f, -.63f);
                if (Age == 67)
                {
                    Sound(EndfieldSound.RelayDrop, .84f, -.36f);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 end = Point + new Vector2(i * 61f, 12);
                        FollowUp(Move.Snack, WandererTargeting.ClampPoint(Point, end, 75), null, 345, i + 1, Point);
                    }
                }
                if (Age is >= 67 and <= 70) Hit(4, Point, 210, 8.9f);
                break;
        }
        Light(Projectile.Center, new(.68f,.39f,.07f));
    }

    internal override void Impact(NPC n, bool first)
    {
        if (Action == Move.Skill && Step >= 3) n.AddBuff(BuffID.OnFire3, 280);
        if (Action == Move.Chain)
        {
            if (first) EndfieldCombat.Recover(Owner, 22);
            return;
        }
        if (Action == Move.Ultimate && Age >= 67 && n.active) n.AddBuff(ModContent.BuffType<VerdantMark>(), 300);
        if (Heavy || Action == Move.Skill) n.AddBuff(ModContent.BuffType<VerdantMark>(), 270);
        if (Action is not (Move.Skill or Move.Normal) || !State.Combo.CanPulse ||
            !(Heavy || Action == Move.Skill || n.HasBuff<VerdantMark>())) return;
        int mask = 0;
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == Owner.whoAmI && q.ModProjectile is PicnicStrike tool && tool.Action is Move.Tool or Move.Chain)
                mask |= 1 << tool.Step;
        for (int offset = 0; offset < 3; offset++)
        {
            int i = (State.NextTool + offset) % 3;
            if ((mask & (1 << i)) != 0) continue;
            if (FollowUp(Move.Chain, n.Center, n, 30, i))
            {
                State.NextTool = (i + 1) % 3;
                State.Combo.Pulse(110);
            }
            break;
        }
    }
    public override void DrawEndfieldFx() => DrawPicnic();
    partial void DrawPicnic();
}
