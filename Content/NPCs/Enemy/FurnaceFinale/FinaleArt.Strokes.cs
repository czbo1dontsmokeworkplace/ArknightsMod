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
        if (cast.Kind == Stroke.Seal)
        {
            float u = Math.Clamp((cast.Elapsed + 59) / 59f, 0, 1);
            float fade = Math.Clamp(1 - Math.Max(0, cast.Elapsed - 7) / 14f, 0, 1);
            Emblem(at, FinaleCast.SealRadius, fade);
            Emblem(at, FinaleCast.SealRadius * u, fade);
            Sprite(crown.Value, at, 0, .75f * u, Paper * fade);
            if (cast.Elapsed >= 0)
            {
                Sprite(breach.Value, at, .2f, 1f + cast.Elapsed * .039f, Paper * fade);
                Sprite(burst.Value, at, 0, 2.7f, Paper * fade);
            }
            CombatLight.Spot(at, 254, 254, 0, Paper, fade * u * u);
            return;
        }
        if (cast.Kind == Stroke.Raven)
        {
            bool right = p.velocity.X > 0;
            float heading = p.velocity.ToRotation() + (right ? 0 : MathHelper.Pi);
            float k = Math.Min(1, cast.Age / 30f) * Math.Clamp((158 - cast.Age) / 10f, 0, 1);
            if (cast.Age < 31)
            {
                Emblem(at, 54 - 32 * k, k);
                StrokeLine(at, at + p.velocity * 76, 2, Paper * k);
            }
            else
                CombatLight.Beam(at, at - p.velocity * 7, 21, Silver, k * .29f);
            Sprite(flock.Value, at, heading, .214f, Color.White * k, Bird, right);
            CombatLight.Glint(at + new Vector2(right ? 15 : -15, -6), heading, 27, Paper, k);
            return;
        }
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
            Sprite(spark.Value, at, Time * 2, .42f, Silver * (.64f * opacity));
            CombatLight.Spot(at, 63, 63, 0, Silver, .56f * opacity);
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

    private static void DrawLine(FinaleCast shot)
    {
        Vector2 a = shot.Start, b = shot.End;
        Vector2 axis = shot.Projectile.velocity;
        Vector2 normal = new(-axis.Y, axis.X);
        Vector2 at = shot.Projectile.Center;
        float width = shot.Width;
        int t = shot.Elapsed;
        bool column = shot.Kind == Stroke.Column;
        if (t < 0)
        {
            // Warning borders are the actual edges. The inner pair contracts without
            // ever moving the hit test or the locked centreline.
            float u = 1 - (float)-t / (shot.Age - t);
            StrokeLine(a, b, width, Ink * (.085f + .13f * u));
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector2 offset = normal * (sign * width * .5f);
                StrokeLine(a + offset, b + offset, 3, Ink * .69f);
                StrokeLine(a + offset, b + offset, 1.35f, Paper * (.44f + u * .52f));
                offset *= 1 - u * u;
                StrokeLine(a + offset, b + offset, 1.65f, Paper * u);
            }
            float length = Vector2.Distance(a, b);
            float flow = shot.Age * (2.8f + 4.3f * u * u);
            for (float k = flow % 81; k < length; k += 81)
            {
                Vector2 point = a + axis * k;
                StrokeLine(point, point + axis * 16, 3, Ink * .96f);
                StrokeLine(point, point + axis * 16, 1.3f, Paper * .96f);
            }
            if (!column) Emblem(at, 22 + 25 * (1 - u), .92f);
            else Sprite(crown.Value, at, 0, .26f, Silver * u);
            CombatLight.Glint(at, axis.ToRotation(), 28 + 65 * u, Paper, column ? .35f : .8f);
            return;
        }
        float f = Math.Clamp((shot.Sustain + 9 - t) / 9f, 0, 1);
        StrokeLine(a, b, (width + 5) * f, Paper * f);
        StrokeLine(a, b, width * f, Ink * (.96f * f));
        StrokeLine(a, b, width * f * .54f, new Color(60, 58, 78) * f);
        if (column)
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
        StrokeLine(a, b, width * f * (column ? .065f : .20f), Color.White * f);
        Vector2 mid = (a + b) * .5f;
        CombatLight.Beam(a, mid, width * 2.4f, Silver, (column ? .25f : .51f) * f);
        CombatLight.Beam(mid, b, width * 2.4f, Silver, (column ? .25f : .51f) * f);
        float angle = axis.ToRotation();
        float extent = Vector2.Distance(a, b);
        for (int i = 0; i < 35; i++)
        {
            float k = (i * extent / 35 + t * (i % 2 == 0 ? 1 : -1) * (17 + t * .58f) + extent) % extent;
            float distance = width * (.33f + .44f * MathF.Abs(MathF.Sin(i * 7.2f + t * .09f)));
            Vector2 point = a + axis * k + normal * (i % 2 == 0 ? distance : -distance);
            if (Math.Abs(point.X - Main.screenPosition.X - Main.screenWidth / 2) > Main.screenWidth / 2 + 80 ||
                Math.Abs(point.Y - Main.screenPosition.Y - Main.screenHeight / 2) > Main.screenHeight / 2 + 80) continue;
            StrokeLine(point, point + axis * (9 + i % 6 * 4), i % 4 + 1, (i % 3 == 0 ? Ink : Paper) * f);
            if (i % 4 == 0) CombatLight.Glint(point, angle, 42, Paper, f);
            else if (i % 3 == 0) Shard(point, angle + t * .16f + i, .22f * f, i, f);
        }
        if (t < 10) Sprite(breach.Value, at, angle, .25f + t * .029f, Paper * (1 - t * .1f));
        CombatLight.Glint(at, angle, 115 * f, Paper, f);
    }
}
