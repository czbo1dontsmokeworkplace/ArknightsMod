using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

public sealed partial class FinaleArt
{
    internal static void DrawCast(FinaleCast cast)
    {
        if (cast.Line) { DrawLine(cast); return; }
        Projectile p = cast.Projectile;
        Vector2 at = p.Center;
        if (cast.Kind == Stroke.Seal) { DrawSeal(cast, at); return; }
        if (cast.Kind == Stroke.Raven) { DrawRaven(cast, at); return; }
        if (cast.Kind == Stroke.Relay)
        {
            float progress = cast.Age / (float)Math.Max(1, cast.Age - cast.Elapsed);
            Vector2 point = cast.RelayPoint(0);
            for (int j = 1; j <= 24; j++)
            {
                float u = j / 24f;
                Vector2 next = cast.RelayPoint(u);
                float lit = Math.Clamp(1 - (progress - u) * 3, .06f, 1);
                StrokeLine(point, next, 4, Ink * (.8f * lit));
                StrokeLine(point, next, 1.6f, Paper * (.93f * lit));
                point = next;
            }
            Emblem(at, 17, 1);
            Sprite(spark.Value, at, Time, .5f, Color.White);
            CombatLight.Glint(at, .54f, 89, Paper, 1);
            return;
        }
        bool hunter = cast.Kind == Stroke.Hunter;
        float opacity = MathHelper.Clamp(((hunter ? 170 : 130) - cast.Age) / 10f, 0, 1);
        Vector2 last = at;
        for (int i = 0; i < p.oldPos.Length; i++)
        {
            if (p.oldPos[i] == Vector2.Zero) break;
            float scale = (1 - i / (float)p.oldPos.Length) * opacity;
            Vector2 next = p.oldPos[i] + p.Size * .5f;
            StrokeLine(last, next, (hunter ? 13 : 8) * scale, Ink * (scale * .93f));
            StrokeLine(last, next, (hunter ? 4 : 2.3f) * scale, Silver * scale);
            last = next;
        }
        if (hunter)
        {
            float track = 1 - Ease((cast.Age - 46) / 9f);
            float radius = 16 + track * 7;
            CombatLight.Spot(at, 75, 75, 0, Ember, (.47f + track * .46f) * opacity);
            if (track > 0)
                CombatLight.Arc(at, 0, radius, radius, cast.Age * .17f, 4.95f, 6, Ember, track * opacity);
            else Jewel(at - p.velocity * 1.47f, p.velocity.ToRotation(), 9, Ember, opacity);
        }
        float angle = p.velocity.ToRotation();
        if (hunter)
        {
            Sprite(flock.Value, at, angle + MathHelper.Pi, .124f, Color.White * opacity, Bird);
            CombatLight.Glint(at, angle, 34, Paper, opacity);
        }
        else
        {
            Vector2 dir = p.velocity.SafeNormalize(Vector2.UnitX);
            Sprite(splinters.Value, at - dir * 12, angle + cast.Age * .14f, .093f,
                Silver * opacity, new Rectangle(128, 128, 128, 128));
            Sprite(diamond.Value, at, angle, .147f, Color.White * opacity);
            CombatLight.Glint(at + dir * 9, angle, 21, Paper, opacity);
        }
    }

    private static void DrawSeal(FinaleCast shot, Vector2 at)
    {
        int t = shot.Elapsed;
        const int radius = FinaleCast.SealRadius;
        const int end = FinaleCast.SealActive;
        float u = Ease(shot.Age / (float)(shot.Age - t));
        if (t < end)
        {
            // The outer rim stays on the collision circle. The four inner
            // arcs meet it together, just as the cross ignites.
            float r = radius * (.24f + .76f * u);
            for (int i = 0; i < 4; i++)
            {
                float a = i * MathHelper.PiOver2;
                CombatLight.Arc(at, 0, radius, radius, a, MathHelper.PiOver2, 10, Paper, .9f);
                CombatLight.Arc(at, 0, r, r, a + u * 2, 1.41f, 9, Ember, .54f + u * .45f);
                float angle = a + MathHelper.PiOver4;
                Jewel(at + angle.ToRotationVector2() * radius, angle, 12 + 6 * u, Ember, 1);
            }
            CombatLight.Spot(at, 264, 264, 0, Ember, u * .76f);
            Sprite(crown.Value, at, 0, .51f + .37f * u, Paper * u);
            if (t >= 0)
                Sprite(burst.Value, at, 0, 2.28f, Paper * (1 - t / (float)end));
        }
        if (t >= 0) Fracture(at, t / 23f, 261, 1);
    }

    private static void DrawRaven(FinaleCast cast, Vector2 at)
    {
        Projectile p = cast.Projectile;
        bool right = p.velocity.X > 0;
        float heading = p.velocity.ToRotation() + (right ? 0 : MathHelper.Pi);
        float k = Math.Min(1, cast.Age / 30f) * Math.Clamp((158 - cast.Age) / 10f, 0, 1);
        Vector2 dir = p.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 normal = new(-dir.Y, dir.X);
        if (cast.Age <= 30)
        {
            Emblem(at, 54 - 32 * k, k);
            Vector2 point = at + dir * (111 - 41 * k * k);
            StrokeLine(at, point, 1.65f, Paper * k);
            for (int sign = -1; sign <= 1; sign += 2)
                StrokeLine(point, point - dir * 11 + normal * sign * 7, 2, Amber * k);
        }
        else
        {
            CombatLight.Beam(at, at - p.velocity * 7, 21, Ash, k * .39f);
            for (int i = 1; i < p.oldPos.Length; i += 2)
            {
                if (p.oldPos[i] == Vector2.Zero) break;
                float fade = k * (1 - i / (float)p.oldPos.Length);
                Vector2 feather = p.oldPos[i] + p.Size * .5f + normal * ((i % 4 == 1 ? -1 : 1) * (7 + i * 1.24f));
                Shard(feather, heading + i * .24f, .15f, i, fade);
                StrokeLine(feather, feather + dir * 17, 1.4f, Silver * fade);
            }
        }
        Sprite(flock.Value, at, heading, .214f, Color.White * k, Bird, right);
        Vector2 eye = at + new Vector2(right ? 15 : -15, -6).RotatedBy(heading);
        CombatLight.Spot(eye, 44, 28, heading, Ember, k);
        CombatLight.Glint(eye, heading, 24, Amber, k);
    }

    private static void Warning(FinaleCast shot, Vector2 a, Vector2 b, Vector2 axis, Vector2 normal)
    {
        Vector2 at = shot.Projectile.Center;
        float width = shot.Width;
        bool echo = shot.Kind == Stroke.Echo, column = shot.Kind == Stroke.Column;
        float u = shot.Age / (float)(shot.Age - shot.Elapsed);
        float wind = u * u;
        float angle = axis.ToRotation();
        Color hue = echo ? Ember : column ? Amber : Silver;
        // Both borders are fixed at the actual width during the wind-up.
        StrokeLine(a, b, width, Ink * (.16f + .22f * u));
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 edge = normal * (sign * width * .5f);
            StrokeLine(a + edge, b + edge, 3.4f, Ink * .81f);
            StrokeLine(a + edge, b + edge, 1.65f, Paper * (.51f + u * .49f));
            edge *= 1 - wind;
            StrokeLine(a + edge, b + edge, 1.9f, hue * u);
        }
        // Echo converges from both ends. Rays launch one way and
        // redaction writes downward, always leaving its vacant lanes.
        float run = echo ? Vector2.Distance(at, b) : Vector2.Distance(a, b);
        float step = column ? 132 : 97;
        float flow = (shot.Age * 2.1f + 158 * wind * u) % step;
        for (float d = flow; d < run; d += step)
        {
            for (int sign = 1; sign >= (echo ? -1 : 1); sign -= 2)
            {
                Vector2 point = echo ? at + axis * (sign * (run - d)) : a + axis * d;
                Vector2 tail = axis * (echo ? sign : -1) * (9 + 8 * u);
                if (!Visible(point)) continue;
                if (column)
                {
                    StrokeLine(point, point + tail + normal * 11, 2, hue * .91f);
                    StrokeLine(point, point + tail - normal * 11, 2, hue * .91f);
                }
                else
                {
                    StrokeLine(point, point + tail, 3.5f, Ink * .94f);
                    StrokeLine(point, point + tail, 1.8f, (echo ? Amber : Paper) * .95f);
                }
            }
        }
        if (column) Sprite(crown.Value, at, 0, .33f, Silver * u);
        else if (echo)
        {
            for (int side = -1; side <= 1; side += 2)
                Jewel(at + axis * (side * (66 - 53 * wind)), angle, 13, Ember, .61f + .39f * u);
        }
        else Emblem(at, 24 + 26 * (1 - wind), .83f);
        CombatLight.Glint(at, angle, 28 + 64 * wind, hue, column ? .38f : .84f);
    }

    private static bool Visible(Vector2 point)
    {
        Vector2 screen = point - Main.screenPosition;
        return screen.X >= -80 && screen.Y >= -80 &&
            screen.X <= Main.screenWidth + 80 && screen.Y <= Main.screenHeight + 80;
    }

    private static void DrawLine(FinaleCast shot)
    {
        Vector2 a = shot.Start, b = shot.End;
        Vector2 axis = shot.Projectile.velocity;
        Vector2 normal = new(-axis.Y, axis.X);
        Vector2 at = shot.Projectile.Center;
        float width = shot.Width;
        int t = shot.Elapsed;
        bool column = shot.Kind == Stroke.Column;
        if (t < 0) { Warning(shot, a, b, axis, normal); return; }
        float pulse = 1 - Rush(t / 11f);
        float f = 1 - Ease((t - shot.Sustain + 1) / 9f);
        Color hue = shot.Kind == Stroke.Echo ? Ember : column ? Amber : Ash;
        if (t < shot.Sustain)
        {
            StrokeLine(a, b, width + 4, Paper * .94f);
            StrokeLine(a, b, width, Ink);
            StrokeLine(a, b, width * .54f, new Color(52, 48, 67));
        }
        if (column && t < shot.Sustain)
        {
            // Leave the bright rim visible as the damaging column seals over.
            int pos = (int)MathF.Floor((Main.screenPosition.Y - at.Y) / 156);
            for (int j = pos - 1; j <= pos + Main.screenHeight / 156 + 2; j++)
            {
                if (Math.Abs(j) > 7) continue;
                Sprite(posts.Value, at + new Vector2(0, j * 156 + t * (2.1f + t * .095f) - 22), 0, .37f,
                    Color.White * f, new Rectangle(43, 17, 199, 476), j % 2 == 0);
            }
        }
        if (t < shot.Sustain)
        {
            float core = width * ((column ? .065f : .19f) + pulse * .38f);
            StrokeLine(a, b, core, Color.White);
            Vector2 mid = (a + b) * .5f;
            float light = (column ? .24f : .57f) + pulse * .42f;
            CombatLight.Beam(a, mid, width * (2.1f + pulse), hue, light);
            CombatLight.Beam(mid, b, width * (2.1f + pulse), hue, light);
        }
        float angle = axis.ToRotation();
        float extent = Vector2.Distance(a, b);
        for (int i = 0; i < 35; i++)
        {
            float k = (i * extent / 35 + t * (i % 2 == 0 ? 1 : -1) * (17 + t * .58f) + extent) % extent;
            float distance = width * (.33f + .44f * MathF.Abs(MathF.Sin(i * 7.2f + t * .09f)));
            Vector2 point = a + axis * k + normal * (i % 2 == 0 ? distance : -distance);
            if (!Visible(point)) continue;
            StrokeLine(point, point + axis * (9 + i % 6 * 4), i % 4 + 1, (i % 3 == 0 ? Ink : Paper) * f);
            if (i % 4 == 0) CombatLight.Glint(point, angle, 42, Paper, f);
            else if (i % 3 == 0) Shard(point, angle + t * .16f + i, .22f * f, i, f);
        }
        if (t >= shot.Sustain) return;
        if (t < 11)
        {
            Sprite(breach.Value, at, angle, .32f + (1 - pulse) * .54f, Paper * pulse);
            CombatLight.Glint(at, angle + MathHelper.PiOver2, 215, hue, pulse);
        }
        CombatLight.Glint(at, angle, 95, Paper, .84f);
    }
}
