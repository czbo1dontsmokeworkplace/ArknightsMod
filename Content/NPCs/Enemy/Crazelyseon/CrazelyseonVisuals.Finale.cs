using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class CrazelyseonVisuals
{
    private static readonly Color LockViolet = new(200, 95, 255);
    private static readonly Color CutIce = new(51, 158, 255);

    // Pure scenery, separate from the hostile projectile pool. Dark, soft
    // streaks orbit outside the player and leave the warning rails readable.
    private static void DrawOuterStars(SpriteBatch batch, Crazelyseon boss)
    {
        float fade = Crazelyseon.Smooth(boss.VisualTick / 32f) *
            Crazelyseon.Smooth((Crazelyseon.FinaleLength - boss.Tick) / 64f);
        if (fade <= 0) return;
        float time = Main.GameUpdateCount % 360000 / 60f;
        Vector2 center = Main.LocalPlayer.Center;
        for (int i = 0; i < 196; i++)
        {
            float dir = (i & 1) == 0 ? 1 : -1;
            float spin = i * 2.39996f + time * dir * (.26f + i % 9 * .057f);
            Vector2 radial = spin.ToRotationVector2();
            Vector2 pos = center + radial * (585 + i * 71 % 638 + 65 * MathF.Sin(i + time * 1.47f));
            if (!InView(pos, 70)) continue;
            Color tint = (dir > 0 ? Violet : ArcBlue) with { A = 0 };
            DrawBloom(batch, pos, new Vector2(58 + i % 57, 7), spin + MathHelper.PiOver2,
                tint * (fade * .38f));
        }
    }

    private static void DrawTimeShear(SpriteBatch batch, CrazelyseonHazard cut)
    {
        float focus = FinaleBlade.Focus(cut, Main.LocalPlayer.Center);
        if (focus <= 0) return;
        Vector2 viewport = new(Main.screenWidth, Main.screenHeight);
        DrawQuad(batch, Main.screenPosition + viewport * .5f, viewport * 2, 0,
            new Color(7, 6, 23) * ((.23f + .23f * Crazelyseon.Smooth((cut.FlightTime + 11) / 6)) * focus));
    }

    private static void DrawFinaleBlade(SpriteBatch batch, CrazelyseonHazard h, float time)
    {
        bool clock = h.Kind == HazardKind.FinaleClock;
        int duration = clock ? FinaleBlade.Sweep : FinaleBlade.Hold;
        float fade = Crazelyseon.Smooth((h.SampleTime + 1) / 8f) *
            Crazelyseon.Smooth(1 - Math.Max(0, h.FlightTime - duration) / (clock ? 12f : 15f));
        float charge = Crazelyseon.Smooth(h.SampleTime / h.Parameter);
        float live = h.FlightAge < 0 ? 0 : clock ? fade : 1;
        Color edge = clock ? BurstTone(Iris, h.FlightTime) : h.FlightAge < 0 ? LockViolet :
            BurstTone(CutIce, h.FlightTime - FinaleBlade.Crossing, 8f);
        Vector2 center = h.Projectile.Center;
        float run = h.FlightTime;
        // The ink holds still just before release. The rail positions and the
        // actual cut always follow the unsnapped projectile clock.
        float paint = h.Projectile.identity * .73f + (run < -5 ? run + 5 : MathF.Max(0, run - 4)) / 48f;
        float breakUp = MathHelper.Clamp((run - FinaleBlade.Hold * .5f) / 16, 0, 1);
        if (clock)
        {
            // Keep the inner rim at 90% of the refuge radius and leave room
            // for the twelve outer wisps to fade before reaching the quad.
            const float span = FinaleBlade.ClockInner * 1.6f;
            Layer(batch, center, new Vector2(span * 2), 0, Material.Mandorla, time, Ice,
                .54f * fade, FinaleBlade.ClockInner * .90f / span, time * h.Turn, 12, live);
        }
        for (int i = 0; i < FinaleBlade.Count(h); i++)
        {
            FinaleBlade.Segment(h, i, out Vector2 start, out Vector2 end, out float width);
            Vector2 delta = end - start;
            float angle = delta.ToRotation();
            float height = width * 2.25f;
            Layer(batch, start + delta * .5f, new Vector2(delta.Length(), height), angle,
                clock ? Material.Fracture : Material.Cut, clock ? time : paint, edge, fade, width / height, charge,
                clock ? Crazelyseon.Smooth(1 - run / 14f) : breakUp, live);
            if (clock)
            {
                // The three smaller teeth lead the hand in its actual direction of travel.
                for (int tooth = 0; tooth < 4; tooth++)
                {
                    float arc = h.Turn * (.055f + tooth * .115f + (h.FlightAge < 0 ? h.SampleTime % 10 * .0115f : 0));
                    Vector2 radial = (end - center).RotatedBy(arc);
                    float spin = angle + h.Turn * MathHelper.PiOver2 + arc;
                    Layer(batch, center + radial * .34f, new Vector2(58 - tooth * 8, 33 - tooth * 4),
                        spin, Material.Shard, time, edge, fade * (1 - tooth * .2f), live: live);
                }
                Layer(batch, start, new Vector2(77), angle, Material.Knot, time, edge, fade, live: live);
                if (run >= 0 && run < 12)
                    Rupture(batch, start + delta.SafeNormalize(Vector2.UnitX) * 28, angle, 184, .63f,
                        run / 12, edge, .76f, i);
            }
            else if (h.FlightAge < 0)
            {
                Vector2 marker = delta * (.46f - charge * .40f);
                float iris = fade * Crazelyseon.Smooth(-h.FlightTime / 5f);
                for (int side = -1; side <= 1; side += 2)
                    Layer(batch, center + marker * side, new Vector2(52 + 39 * charge, 113),
                        angle, Material.Rift, time, edge, iris * .78f, live: charge);
            }
        }
        if (!clock && run >= FinaleBlade.Crossing)
        {
            bool twin = FinaleBlade.Count(h) == 2;
            float age = (run - FinaleBlade.Crossing) / 18f;
            float angle = twin ? MathHelper.PiOver2 : h.Axis.ToRotation();
            Rupture(batch, center, angle, twin ? 594 : 474, twin ? .83f : .53f, age, CutIce,
                twin ? 1 : .86f, h.Parameter, twin);
            DrawSplinters(batch, center, angle, age, twin ? 46 : 27, twin ? 264 : 189, h.Parameter);
        }
    }

    // Wind back, accelerate through the lock, briefly hang just past it
    // (clear of the player), and follow through with an overshoot.
    private static float CutDistance(float run)
    {
        const float pull = FinaleBlade.Reach + 54f;
        if (run < 0) return -FinaleBlade.Reach - 54f * Crazelyseon.Smooth((run + 10f) / 9f);
        if (run < FinaleBlade.Crossing)
        {
            float t = run / FinaleBlade.Crossing;
            return -pull * (1f - t * t * t);
        }
        float age = run - FinaleBlade.Crossing;
        return 69f * Crazelyseon.Smooth(age / .44f)
             + (pull - 69f) * Crazelyseon.Smooth((age - 1.21f) / 2.25f)
             - 54f * Crazelyseon.Smooth((age - 3.46f) / 3.54f);
    }

    private static void DrawCutQueue(SpriteBatch batch, Crazelyseon boss, CrazelyseonHazard cut, Texture2D sprite)
    {
        for (int i = 1; i < boss.CutCount - boss.CutNumber; i++)
        {
            float rise = Crazelyseon.Smooth((cut.SampleTime - 4 * i) / 9f);
            float opacity = rise * Crazelyseon.Smooth((14 - cut.FlightTime) / 14f);
            Vector2 from = cut.Projectile.Center - cut.Axis * 406;
            Vector2 to = cut.Projectile.Center - cut.Axis.RotatedBy(boss.CutHand * i * 1.13f) * 440;
            DrawShadeBody(batch, Vector2.Lerp(from, to, rise), sprite, opacity * .73f);
        }
    }

    private static void DrawCutEchoes(SpriteBatch batch, CrazelyseonHazard h, Texture2D sprite)
    {
        for (int i = 0; i < FinaleBlade.Count(h); i++)
        {
            Vector2 axis = i == 0 ? h.Axis : FinaleBlade.Mirror(h.Axis);
            for (int j = 0; j < 4; j++)
            {
                float stamp = j switch { 0 => .6f, 1 => 1.94f, 2 => 2.61f, _ => 5.3f };
                float age = h.FlightTime - stamp;
                if (age is < 0 or > 8) continue;
                Vector2 point = h.Projectile.Center + axis * CutDistance(stamp);
                DrawShadeBody(batch, point, sprite, .34f * Crazelyseon.Smooth(1 - age / 8f));
            }
        }
    }

    private static void DrawCutLight(SpriteBatch batch, CrazelyseonHazard h)
    {
        float run = h.FlightTime;
        if (run < 0) return;
        float age = run - FinaleBlade.Crossing;
        Vector2 at = h.Projectile.Center;
        int count = FinaleBlade.Count(h);
        for (int i = 0; i < count; i++)
        {
            Vector2 axis = i == 0 ? h.Axis : FinaleBlade.Mirror(h.Axis);
            float angle = axis.ToRotation();
            float streak = Crazelyseon.Smooth(1 - run / 8f);
            Vector2 head = at + axis * CutDistance(run);
            DrawBloom(batch, head, new Vector2(304, 42), angle, (BurstTone(CutIce, age) with { A = 0 }) * streak);
            DrawBloom(batch, head, new Vector2(165, 8), angle, new Color(255, 255, 255, 0) * streak);
        }
        if (age < 0 || age >= 11) return;
        float intensity = age < 1.6f ? 1 : MathF.Pow((11 - age) / 9.4f, 2);
        float span = count > 1 ? 480 : 311;
        float tilt = count > 1 ? -.14f : h.Axis.ToRotation() - .15f;
        DrawBloom(batch, at, new Vector2(span * .48f, 99), tilt, (BurstTone(CutIce, age) with { A = 0 }) * (.78f * intensity));
        DrawBloom(batch, at, new Vector2(span, 11), tilt, new Color(255, 146, 112, 0) * intensity);
        DrawBloom(batch, at, new Vector2(span * .51f, 7), tilt + 1.72f, new Color(241, 255, 255, 0) * intensity);
    }

    internal static void EmitBladeImpact(CrazelyseonHazard h)
    {
        if (h.FlightAge == FinaleBlade.Crossing && h.Kind == HazardKind.FinaleCut)
        {
            bool twin = FinaleBlade.Count(h) == 2;
            StrikeDust(h.Projectile.Center, twin ? Vector2.UnitY : h.Axis, twin ? 28 : 17, BurstRed, twin ? 4.5f : 2.6f);
            return;
        }
        if (h.FlightAge != 0) return;
        for (int i = 0; i < FinaleBlade.Count(h); i++)
        {
            FinaleBlade.Segment(h, i, out Vector2 from, out Vector2 to, out _);
            Vector2 axis = (to - from).SafeNormalize(Vector2.UnitX);
            int count = h.Kind == HazardKind.FinaleClock ? 8 : 14;
            for (int j = 0; j < count; j++)
            {
                Vector2 point = Vector2.Lerp(from, to, (j + Main.rand.NextFloat()) / count);
                Vector2 v = axis.RotatedByRandom(.46f) * Main.rand.NextFloat(5f, 18f);
                AddMote(point, v, Main.rand.NextFloat(3, 7), 16 + j % 9,
                    h.Kind == HazardKind.FinaleCut ? CutIce : Iris, j % 4 == 0);
            }
        }
    }
}
