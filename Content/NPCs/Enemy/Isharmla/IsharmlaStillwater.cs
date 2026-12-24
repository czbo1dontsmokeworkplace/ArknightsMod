using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    private void LayStillwater(int beat, bool fierce)
    {
        if (!Authority || beat is not (48 or 68)) return;
        int side = beat == 48 ? PhraseSide : -PhraseSide;
        // Freeze both sockets around the phrase's sampled aim. If the shore clips a socket
        // inward, omit it instead of squeezing the advertised opening.
        Vector2 wanted = PhraseAnchor + new Vector2(side * 520, side * 175);
        Vector2 socket = IsharmlaRules.BoundedAim(wanted);
        if (Math.Abs(socket.X - PhraseAnchor.X) < 508) return;
        SpawnShot(TideShot.Stillwater, socket, new Vector2(side, 0), fierce ? TideDamage.Volley : TideDamage.Spray,
            delay: 0, duration: IsharmlaHazard.StillwaterLife, style: fierce ? 1 : 0);
    }
}

public sealed partial class IsharmlaHazard
{
    internal const int StillwaterLife = 171, StillwaterFirst = 39, StillwaterPeriod = 52, StillwaterPulses = 3;
    internal const int StillwaterDropStyle = 7, StillwaterDropLife = 53;
    private const int StillwaterCueTime = 17;
    private const float StillwaterLip = 45;
    private static readonly Color StillwaterTeal = new(97, 221, 249), StillwaterIce = new(227, 249, 255);
    private static int StillwaterSpokes(int style) => style == 1 ? 12 : 10;

    private static Vector2 StillwaterSpoke(int index, int pulse, int style, int side)
    {
        int count = StillwaterSpokes(style);
        return ((index + .26f + (pulse % 2) * .50f) * MathHelper.TwoPi / count * side).ToRotationVector2();
    }

    private void StillwaterAI(Isharmla boss)
    {
        if (Age >= StillwaterLife || boss.Stage is not (TideStage.Cantor or TideStage.LastSong) || boss.Transition > 0)
        {
            Projectile.Kill();
            return;
        }
        int elapsed = Age - StillwaterFirst;
        if (elapsed >= 0 && elapsed % StillwaterPeriod == 0 && elapsed / StillwaterPeriod < StillwaterPulses)
        {
            int pulse = elapsed / StillwaterPeriod, side = Direction.X < 0 ? -1 : 1;
            int count = StillwaterSpokes(Style);
            for (int j = 0; j < count; j++)
            {
                Vector2 axis = StillwaterSpoke(j, pulse, Style, side);
                // Short-range, strictly radial. Reach + hit radius stays outside the
                // shared central lane even though every pocket emits in all directions.
                boss.SpawnShot(TideShot.FoamArc, Origin + axis * StillwaterLip,
                    axis * (Style == 1 ? 7.65f : 6.7f), Projectile.damage, 4, duration: StillwaterDropLife, style: StillwaterDropStyle);
            }
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item85 with { Volume = .32f, Pitch = .16f, MaxInstances = 2 }, Origin);
                IsharmlaWaterDebris.Burst(Origin, 8);
            }
        }
        if (!Main.dedServ && Age % 6 == 0 && Age < StillwaterLife - 16)
        {
            float spin = Age * .12f + (Direction.X < 0 ? MathHelper.Pi : 0);
            Vector2 edge = spin.ToRotationVector2();
            IsharmlaWaterDebris.NativeTrail(Origin + edge * 32, edge.RotatedBy(.95f) * 5,
                Age % 12 == 0, false, .94f, .86f);
        }
    }

    private void DrawStillwater() => DrawStillwaterAt(Origin, Age, Style, Direction.X < 0 ? -1 : 1);

    internal static void DrawStillwaterAt(Vector2 center, int age, int style, int side)
    {
        float life = IsharmlaRules.Smooth(age / 17f) * (1 - IsharmlaRules.Smooth((age - 145) / 26f));
        if (life <= .001f) return;
        int pulse = Math.Max(0, (age - StillwaterFirst + StillwaterPeriod - 1) / StillwaterPeriod);
        int toward = StillwaterFirst + pulse * StillwaterPeriod - age;
        float charge = pulse < StillwaterPulses && toward >= 0
            ? IsharmlaRules.Smooth(1 - toward / (float)StillwaterCueTime) : 0f;
        int since = age - StillwaterFirst;
        float kick = since is >= 0 and < StillwaterPeriod * StillwaterPulses
            ? 1 - IsharmlaRules.Smooth((since % StillwaterPeriod) / 12f) : 0f;
        float radius = 36f + MathF.Sin(age * .10f) * 1.9f + charge * 4.5f - kick * 4f;
        IsharmlaVisuals.Orb(center, new Vector2(radius * 1.21f), new Color(6, 25, 72) * (.78f * life));
        IsharmlaVisuals.DrawField(center, new Vector2(radius * 2), age * .016f * side,
            Color.Lerp(StillwaterTeal, StillwaterIce, charge * .39f) * (.91f * life), "Lens");
        IsharmlaVisuals.Ring(center, radius, new Color(14, 46, 105) * (.82f * life), 4);
        IsharmlaVisuals.Ring(center, radius - 1.6f, StillwaterTeal * (life * (.54f + charge * .35f)), 2);
        if (kick > .001f)
            IsharmlaVisuals.Ring(center, radius + (1 - kick) * 26f, StillwaterTeal * (.53f * life * kick), 1.7f);
        if (charge <= .001f) return;
        for (int i = 0; i < StillwaterSpokes(style); i++)
        {
            Vector2 at = center + StillwaterSpoke(i, pulse, style, side) * StillwaterLip;
            IsharmlaVisuals.Orb(at, new Vector2(4 + charge * 2.3f), StillwaterTeal * (life * charge * .76f));
            IsharmlaVisuals.Orb(at, new Vector2(1.7f + charge * .7f), StillwaterIce * (life * charge));
        }
    }
}
