using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

internal static class IsharmlaAbyss
{
    internal const int HumanPhrases = 8;
    internal static bool OnStage(Vector2 at) => at.X >= 176 && at.X < Main.maxTilesX * 16 - 176 &&
        at.Y >= 250 && at.Y < Main.maxTilesY * 16 - 360;
    internal static Vector2 ScoreCenter(Vector2 preferred) => new(
        MathHelper.Clamp(preferred.X, 620, Main.maxTilesX * 16 - 620),
        MathHelper.Clamp(preferred.Y, 1080, Main.maxTilesY * 16 - 1080));
}

public sealed partial class IsharmlaDragon
{
    private void AbyssalAssault(Isharmla boss, bool final)
    {
        var pattern = (TideMotion)Pattern;
        int beat = LocalTimer;
        Vector2 center = IsharmlaAbyss.ScoreCenter(Aim);
        float heading = AttackSide * (.0069f * beat + .63f * (Pattern - (int)TideMotion.ReefTurn));
        Vector2 posture = new(1040 * MathF.Cos(heading), 575 * MathF.Sin(heading) - 240);
        // No incidental contact: the authored hazards are the threat while the dragon banks.
        Navigate(center + posture, pattern == TideMotion.RiftRelay ? 25 : 22, .036f);
        if (beat is 28 or 172) IsharmlaPresentation.Cue(pattern == TideMotion.RiftRelay ? 6 : 5, Muzzle);
        if (!Authority) return;

        int damage = final ? TideDamage.Blast : TideDamage.Volley;
        int direction = AttackSide;
        switch (pattern)
        {
            case TideMotion.ReefTurn:
                // The shell performs a hook and returns to the same bank with a new tell.
                // Its lower placement leaves an open upper route.
                if (beat is 44 or 208)
                {
                    int side = beat == 44 ? direction : -direction;
                    Vector2 axis = new(-side, 0);
                    for (int i = 0; i < 5; i++)
                        DropAbyss(boss, TideShot.ReefCutter, center + new Vector2(side * 440, 118 + i * 104),
                            axis, damage, 37 + i * 3, duration: 130, length: 760, width: side * -(78 + (i % 2) * 32));
                }
                break;
            case TideMotion.RiftRelay:
                // Diagonal portal relay. Both ends warn, while the central horizontal lane stays clear.
                if (beat is 41 or 173)
                {
                    int side = beat == 41 ? direction : -direction;
                    Vector2 axis = new(-side, 0);
                    for (int band = -1; band <= 1; band += 2)
                    for (int i = 0; i < 2; i++)
                    {
                        float y = band * 300, offset = band * i * 145;
                        Vector2 to = center + new Vector2(side * 410, y + offset);
                        Vector2 from = center + new Vector2(-side * 410, -y + offset);
                        if (!IsharmlaAbyss.OnStage(from) || !IsharmlaAbyss.OnStage(to)) continue;
                        boss.SpawnShot(TideShot.PortalLance, from, axis * (11 + i * 1.5f), damage,
                            delay: 49 + i * 9, duration: 105, target: to);
                    }
                }
                break;
            case TideMotion.Counterflow:
                // Bank of asynchronous rising and sinking currents. The center remains a transfer lane.
                if (beat is 48 or 225)
                {
                    int side = beat == 48 ? direction : -direction;
                    for (int i = 0; i < 5; i++)
                    {
                        int v = i % 2 == 0 ? 1 : -1;
                        Vector2 at = center + new Vector2(side * (225 + i * 115), -v * 570);
                        // These flow straight one way with different acceleration from the returning ReefTurn.
                        DropAbyss(boss, TideShot.ReefCutter, at, new Vector2(0, v), damage, 43 + i * 5,
                            duration: 106, length: 1130, width: -v * side * 70, style: 1);
                    }
                }
                break;
            case TideMotion.PearlCarillon:
                // Form a tangent shell of inert seed lights, then follow with sparse, time-limited homing.
                if (beat == 40)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        float angle = (i + .5f) * MathHelper.TwoPi / 10f;
                        Vector2 radial = angle.ToRotationVector2();
                        Vector2 origin = center + radial * new Vector2(555, 415);
                        if (Math.Abs(radial.X) > .88f) continue;
                        Vector2 tangent = radial.RotatedBy(direction * MathHelper.PiOver2);
                        DropAbyss(boss, TideShot.TideSeed, origin, tangent * 7.1f, damage, 46, duration: 139, style: i % 2);
                    }
                }
                if (beat == 263)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector2 at = center + new Vector2(430 * side, -550);
                        Vector2 toward = (center + new Vector2(side * 180, 70) - at).SafeNormalize(Vector2.UnitY);
                        DropAbyss(boss, TideShot.HomingRay, at, toward * 9, damage, 37, duration: 104, style: boss.NPC.target);
                    }
                }
                break;
        }
    }

    private static void DropAbyss(Isharmla boss, TideShot kind, Vector2 at, Vector2 axis,
        int damage, int delay, int duration, float length = 900, float width = 36, int style = 0)
    {
        if (IsharmlaAbyss.OnStage(at))
            boss.SpawnShot(kind, at, axis, damage, delay, length, width, duration, style);
    }
}

public sealed partial class Isharmla
{
    private void ResonantSteps(Player player, bool fierce)
    {
        Hover(Intercept(player, 7) + new Vector2(PhraseSide * 470, -305 + MathF.Sin(Cast * .022f) * 120), .13f, 25);
        if (Cast is not (40 or 145)) return;
        int side = Cast == 40 ? PhraseSide : -PhraseSide;
        Vector2 focus = IsharmlaAbyss.ScoreCenter(PhraseAnchor);
        IsharmlaPresentation.Cue(1, NPC.Center);
        if (!Authority) return;
        for (int step = 0; step < 4; step++)
        {
            Vector2 start = focus + new Vector2(side * (430 - 34 * step), (step - 1.5f) * 165);
            if (!IsharmlaAbyss.OnStage(start)) continue;
            SpawnShot(TideShot.ChorusWave, start, new Vector2(-side * 9.5f, 0), fierce ? TideDamage.Volley : TideDamage.Spray,
                35 + step * 8, width: 60, duration: 79, style: step % 2);
        }
    }

    private void TurnoverAria(Player player, bool fierce)
    {
        float phase = Cast / (float)IsharmlaRules.HumanPhraseLength(fierce);
        Hover(Intercept(player, 6) + new Vector2(PhraseSide * MathHelper.Lerp(620, -520, phase), -360), .14f, 25);
        if (Cast is not (40 or 134)) return;
        int side = Cast == 40 ? PhraseSide : -PhraseSide;
        Vector2 focus = IsharmlaAbyss.ScoreCenter(PhraseAnchor);
        IsharmlaPresentation.Cue(0, NPC.Center);
        if (!Authority) return;
        // Call-and-response: high notes from one side, then a low moving ribbon from the other.
        Vector2 at = focus + new Vector2(side * 430, -290);
        if (IsharmlaAbyss.OnStage(at))
            SingVolley(at, new Vector2(-side, .12f).SafeNormalize(Vector2.UnitX), 5, .60f, 7, 37);
        Vector2 answer = focus + new Vector2(-side * 430, 280);
        if (IsharmlaAbyss.OnStage(answer))
            SpawnShot(TideShot.ChorusWave, answer, new Vector2(side * 9f, -.8f), fierce ? TideDamage.Volley : TideDamage.Spray,
                delay: 64, width: 75, duration: 83);
    }

    private void ConductAbyssalScore(IsharmlaDragon dragon, int time)
    {
        var pattern = (TideMotion)dragon.Pattern;
        Gesture = Math.Max(IsharmlaRules.Envelope(time, 20, 83, 22), IsharmlaRules.Envelope(time, 151, 218, 18));
        Vector2 center = IsharmlaAbyss.ScoreCenter(dragon.Aim);
        int side = dragon.AttackSide;
        switch (pattern)
        {
            case TideMotion.ReefTurn when time is 119 or 281:
                if (time == 281) side *= -1;
                AnswerAbyss(center + new Vector2(side * 215, 545), -Vector2.UnitY, 5, .54f, 7, 39, 74);
                break;
            case TideMotion.RiftRelay when time is 117 or 247:
                if (time == 247) side *= -1;
                AnswerAbyss(center + new Vector2(side * 420, -545), Vector2.UnitY, 5, .56f, 8, 35, 70);
                break;
            case TideMotion.Counterflow when time == 132:
                AnswerAbyss(center + new Vector2(side * 438, -475),
                    new Vector2(-side * .6f, 1).SafeNormalize(Vector2.UnitY), 5, .66f, 7, 42, 97);
                break;
            case TideMotion.PearlCarillon when time == 182:
                AnswerAbyss(center + new Vector2(-side * 430, 395),
                    new Vector2(side * .8f, -.25f).SafeNormalize(Vector2.UnitX), 6, .81f, 8, 38, 114);
                break;
        }
    }

    private void AnswerAbyss(Vector2 at, Vector2 axis, int count, float spread, float speed, int delay, int duration)
    {
        if (!IsharmlaAbyss.OnStage(at)) return;
        IsharmlaPresentation.Cue(1, at);
        if (!Authority) return;
        for (int i = 0; i < count; i++)
        {
            float tilt = MathHelper.Lerp(-spread * .5f, spread * .5f, i / (float)(count - 1));
            SpawnShot(TideShot.Canticle, at, axis.RotatedBy(tilt) * speed,
                Stage == TideStage.LastTide ? TideDamage.Volley : TideDamage.Spray, delay, duration: duration);
        }
    }
}
