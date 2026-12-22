using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Endfield.Perlica;
using ArknightsMod.Content.Items.Weapons.Endfield.Yvonne;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

public sealed partial class HuntArrow : OperatorAttack
{
    internal override Kit Kind => Kit.Typhoeus;
    internal bool Aerial => Action is Move.Air or Move.Echo;
    internal bool Enhanced => Aerial && (Step & 8) != 0;
    private bool calledRain;
    internal bool Final => Aerial && (Step & 7) == 4;
    internal int DrawTime => Action == Move.Ultimate ? 17 : Heavy ? 9 : 5;
    internal int Arrival => DrawTime + Math.Clamp((int)(Vector2.Distance(Origin, Point) / 42), 3, 24);
    internal override int Life => Action is Move.Chain or Move.Rain ? Frames : Arrival + (Action == Move.Ultimate ? 36 : 14);

    internal static NPC Second(Player p, Vector2 at, NPC main)
    {
        if (main == null) return null;
        NPC best = null;
        float nearest = 340;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy() || WandererTargeting.Root(n) == WandererTargeting.Root(main) ||
                !n.WithinRange(p.Center, 960) || !ArtsAreaHit.Clear(p.Center, n)) continue;
            float d = n.Distance(at);
            if (d >= nearest) continue;
            best = n;
            nearest = d;
        }
        return best;
    }

    internal Vector2 Flight(float frame)
    {
        float t = MathHelper.Clamp((frame - DrawTime) / (Arrival - DrawTime), 0, 1);
        Vector2 bow = Origin + Axis * Math.Min(42, Vector2.Distance(Origin, Point) * .45f);
        return Vector2.Lerp(bow, Point, t) - Vector2.UnitY *
            (MathF.Sin(t * MathF.PI) * (Action == Move.Echo ? 63 : Aerial ? 26 : 10));
    }

    internal override void UpdateAction()
    {
        if (Action == Move.Chain)
        {
            Projectile.Center = Point;
            if (Age == 0) Sound(EndfieldSound.RimeBloom, .63f, -.22f);
            if (Age >= 15 && (Age - 15) % 22 < 3)
                Hit(Age / 22, Point, 166, Age < 19 ? 1.94f : .53f);
            Light(Point, new(.32f,.13f,.5f));
            return;
        }
        if (Action == Move.Rain)
        {
            Projectile.Center = Point;
            if (Age == 6) Sound(EndfieldSound.ShoreRain, .52f, -.2f);
            if (Age is >= 12 and <= 14) Hit(0, Point, Step == 4 ? 185 : 121, Step == 4 ? 3.72f : 1.3f);
            return;
        }
        bool ult = Action == Move.Ultimate;
        if (Age <= DrawTime) Track(1030);
        if (Action != Move.Echo && Age <= DrawTime + 3) Pose(Axis.ToRotation(), true);
        Projectile.Center = Flight(Age);
        if (Age == 0 && Action != Move.Echo) Sound(ult ? EndfieldSound.RimeBloom : EndfieldSound.PistolIce,
            ult ? .68f : .22f, -.39f);
        if (Age == DrawTime && Action != Move.Echo)
            Sound(ult ? EndfieldSound.RelayDrop : EndfieldSound.TideShot, ult ? .8f : .53f, Enhanced ? .27f : -.15f);
        if (Age > DrawTime && Age <= Arrival + 1)
            Hit(0, Flight(Age - 1), Projectile.Center, ult ? 36 : 15,
                ult ? 6 : Action == Move.Skill ? 1.85f : Enhanced ? 1.65f : Aerial ? 1.31f : Heavy ? 1.79f : 1);
        if (Age == Arrival)
        {
            if (ult || Enhanced || Heavy) Sound(ult ? EndfieldSound.RimeBurst : EndfieldSound.ShoreHit, .57f, -.11f);
        }
        if ((Enhanced || ult) && Age >= Arrival + 2 && Age <= Arrival + 4)
            Hit(1, Point, ult ? 216 : 71, ult ? 7.6f : Final ? 1.42f : .85f);
        Light(Projectile.Center, new(.33f, .09f, .61f));
    }

    public override bool? CanHitNPC(NPC n)
    {
        if (Aerial && Age <= Arrival + 1 && !IsTarget(n)) return false;
        return base.CanHitNPC(n);
    }
    internal override void Modify(NPC n, ref NPC.HitModifiers m)
    {
        if (Enhanced && Age > Arrival && n.HasBuff<BrambleSnare>()) m.SourceDamage *= 1.25f;
    }
    internal override void Impact(NPC n, bool first)
    {
        if (Action == Move.Chain)
        {
            n.AddBuff(ModContent.BuffType<BrambleSnare>(), 48);
            return;
        }
        if (Action is Move.Rain or Move.Echo || Age > Arrival + 1) return;
        // A missed shot cannot rain on empty ground. The secondary arrow and
        // the explosion share the main shot's allowance.
        if (Action == Move.Air && (Step & 16) != 0 && !calledRain)
            calledRain = FollowUp(Move.Rain, n.Center, null, 35, (Step & 32) != 0 ? 4 : 0);
        bool nature = n.HasBuff<VerdantMark>();
        if (Aerial && nature) n.RequestBuffRemoval(ModContent.BuffType<VerdantMark>());
        else if (Action != Move.Ultimate) n.AddBuff(ModContent.BuffType<VerdantMark>(), 270);
        if (!first || Action == Move.Ultimate) return;
        var s = State;
        // One insight award per shot, even if both arrows hit a crowd.
        if (Aerial && nature) s.Gain(5);
        if (Heavy || Aerial && (nature || Enhanced)) s.Insight = Math.Min(8, s.Insight + 1);
        if (s.Insight >= 8 && FollowUp(Move.Chain, n.Center, n, 191))
        {
            s.Insight = 0;
            s.Quiver = 4;
            s.LiftOff(false);
        }
    }
    public override void DrawEndfieldFx() => DrawHunt();
    partial void DrawHunt();
}
