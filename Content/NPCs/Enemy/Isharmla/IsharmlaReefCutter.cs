using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaHazard
{
    private const int ReefTurnStart = 57;
    private const int ReefReturnStart = 76;
    private bool ReefCutterRest => Kind == TideShot.ReefCutter && Style == 0 &&
        Age - Delay >= ReefTurnStart && Age - Delay < ReefReturnStart;

    private Vector2 ReefPoint(int age)
    {
        Vector2 axis = Direction.SafeNormalize(Vector2.UnitX);
        Vector2 normal = axis.RotatedBy(MathHelper.PiOver2);
        if (Style == 1)
        {
            float q = MathHelper.Clamp(age / 103f, 0f, 1f);
            float travel = .38f * q + .62f * q * q;
            return Origin + axis * (travel * Length) + normal * (MathF.Sin(travel * MathHelper.Pi) * Width);
        }
        if (age < ReefReturnStart)
        {
            float u = IsharmlaRules.Smooth(age / (float)ReefTurnStart);
            return Origin + axis * (u * Length) + normal * (MathF.Sin(u * MathHelper.PiOver2) * Width);
        }
        float v = IsharmlaRules.Smooth((age - ReefReturnStart) / 53f);
        return Origin + axis * ((1 - v) * Length) +
            normal * ((MathF.Cos(v * MathHelper.PiOver2) + .65f * MathF.Sin(v * MathHelper.Pi)) * Width);
    }

    private void MoveReefCutter(int time)
    {
        if (time < 0) return;
        Projectile.Center = ReefPoint(time);
        if (Main.dedServ) return;
        if (time == ReefTurnStart && Style == 0 || time == 0)
        {
            IsharmlaPresentation.Cue(5, Projectile.Center);
            TidalParticles.Burst(Projectile.Center, 7);
        }
        if (time % 5 == 0)
        {
            Vector2 drift = ReefPoint(time) - ReefPoint(time - 1);
            TidalParticles.Emit(TideParticle.Foam, Projectile.Center, -drift * .09f, new Vector2(4),
                IsharmlaVisuals.Crest, 17);
        }
    }

    private void DrawReefCutter(float warning, float fade)
    {
        int time = Age - Delay;
        Vector2 at = Projectile.Center;
        if (time < 0 || ReefCutterRest)
        {
            bool turning = time >= 0;
            int future = turning ? ReefReturnStart + 20 : Style == 1 ? 22 : 17;
            float build = turning ? IsharmlaRules.Smooth((time - ReefTurnStart) / 15f) : warning;
            Color tell = turning ? new Color(246, 220, 184) : new Color(166, 233, 255);
            // A short lane gives the actual outgoing tangent, not a fake harmful path.
            IsharmlaPresentation.DrawChargeLane(at, ReefPoint(future), tell, .37f + .63f * build, 12f);
        }
        Vector2 forward = time < 0 ? Direction : ReefPoint(time + 3) - ReefPoint(time - 3);
        if (ReefCutterRest) forward = ReefPoint(ReefReturnStart + 20) - at;
        float angle = forward.SafeNormalize(Direction.SafeNormalize(Vector2.UnitX)).ToRotation();
        Color tint = Style == 1 ? new Color(165, 216, 255) : new Color(115, 233, 255);
        DrawTexturedShot(IsharmlaVisuals.Art("TideHarpoon"), angle, Armed ? .75f : .61f, fade,
            tint, Armed ? Color.White : Color.Lerp(tint, Color.LightGray, .65f), 9, time >= 0 && !ReefCutterRest);
    }
}
