using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Endfield.Yvonne;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

public sealed partial class GravityLens : OperatorAttack
{
    internal override Kit Kind => Kit.Gilberta;
    internal int Contact => Action switch
    {
        Move.Skill => 72, Move.Ultimate => 19, Move.Chain => 13, _ => Heavy ? 15 : 9
    };
    internal override int Life => Action switch { Move.Skill => 97, Move.Ultimate => Frames, _ => Contact + 21 };

    internal override void UpdateAction()
    {
        int time = Age - Contact;
        if (Age == 0) Sound(Action switch
        {
            Move.Skill => EndfieldSound.TideEye, Move.Ultimate => EndfieldSound.ShoreRain,
            Move.Chain => EndfieldSound.RimeBloom, _ => EndfieldSound.ShoreThrow
        }, Action == Move.Normal ? .37f : .64f, Heavy ? -.21f : Step * .065f);
        if (Action == Move.Normal && time <= 0) Track(895);
        Projectile.Center = Point;
        if (Action != Move.Chain && Age < (Action == Move.Normal ? Contact : 16))
            Pose(Axis.ToRotation() - Face * (.95f - Age * .055f));
        if (time == 0) Sound(Action == Move.Normal ? EndfieldSound.ShoreHit : EndfieldSound.TideWave,
            Heavy || Action != Move.Normal ? .68f : .32f, Heavy ? -.36f : .2f);
        switch (Action)
        {
            case Move.Normal:
                if (time is >= 0 and < 3) Hit(0, Point, Heavy ? 104 : 66, Heavy ? 2.15f : 1 + Step * .14f);
                break;
            case Move.Chain:
                if (time is >= 0 and < 4) Hit(0, Point, 165, 2.38f);
                break;
            case Move.Skill:
                if (Age >= 8 && time < 0)
                {
                    if (Age % 11 is 8 or 9) Hit(Age / 11, Point, 143, .6f);
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        foreach (NPC n in Main.ActiveNPCs)
                        {
                            if (!OperatorStatus.Movable(n) || !n.CanBeChasedBy() || !n.WithinRange(Point, 245) ||
                                !ArtsAreaHit.Clear(Point, n)) continue;
                            Vector2 pull = (Point - n.Center) * .14f;
                            if (pull.LengthSquared() > 121f) pull = pull.SafeNormalize(Vector2.Zero) * 11f;
                            n.velocity = Vector2.Lerp(n.velocity, pull, .36f);
                            if (Age % 15 == 0) n.netUpdate = true;
                        }
                }
                if (time is >= 0 and < 4) Hit(10, Point, 175, 2.66f);
                break;
            case Move.Ultimate:
                if (time >= 0 && time % 27 < 3)
                    Hit(time / 27, Point, 222, time < 3 ? 5.2f : .66f);
                break;
        }
        Light(Point, new Vector3(.55f, .14f, .29f) * (Action == Move.Normal ? .58f : 1));
    }

    internal override void Impact(NPC n, bool first)
    {
        if (Action == Move.Ultimate) n.AddBuff(ModContent.BuffType<LowGravity>(), Math.Max(1, Frames - Age));
        if (Action == Move.Chain)
        {
            n.AddBuff(ModContent.BuffType<AirLift>(), 27);
            return;
        }
        if (Heavy || Action == Move.Ultimate || Action == Move.Skill && Age >= Contact)
            n.AddBuff(ModContent.BuffType<VerdantMark>(), 290);
        if (State.Combo.CanPulse && (Heavy || n.HasBuff<VerdantMark>() || n.HasBuff<Perlica.WandererIonization>()) &&
            FollowUp(Move.Chain, n.Center, n, 34)) State.Combo.Pulse(159);
    }
    public override void DrawEndfieldFx() => DrawGravity();
    partial void DrawGravity();
}
