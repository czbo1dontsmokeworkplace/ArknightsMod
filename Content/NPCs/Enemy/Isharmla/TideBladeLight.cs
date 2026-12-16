using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Only AbyssalSpine and its cutter use this pass. All positions are in world pixels.
// No effect spawns a damaging projectile or consumes gameplay random numbers.
public sealed class TideBladeLight : ModSystem
{
    private static readonly Color Deep = new(10, 43, 113);
    private static readonly Color Surf = new(8, 156, 242);
    private static readonly Color Aqua = new(47, 237, 249);
    private static readonly Color Pearl = new(213, 254, 255);
    private static readonly Color Gold = new(255, 208, 116);

    private enum Pulse { Wake, Sword, Cutter, Break }
    private readonly record struct Mark(Pulse Type, Vector2 Point, float Turn, float Scale,
        float Sign, ulong Tick, int Duration);

    private static readonly List<Mark> marks = new(48);
    private static Texture2D wave;

    public override void Load()
    {
        if (!Main.dedServ) On_Main.DrawProjectiles += DrawAfterProjectiles;
    }

    public override void Unload()
    {
        if (!Main.dedServ) On_Main.DrawProjectiles -= DrawAfterProjectiles;
        marks.Clear();
        var old = wave;
        wave = null;
        if (old != null) Main.QueueMainThreadAction(old.Dispose);
    }

    public override void OnWorldUnload() => marks.Clear();

    public override void PostUpdateDusts()
    {
        for (int i = marks.Count - 1; i >= 0; i--)
            if (Main.GameUpdateCount - marks[i].Tick >= (ulong)marks[i].Duration)
                marks.RemoveAt(i);
    }

    private static void DrawAfterProjectiles(On_Main.orig_DrawProjectiles original, Main self)
    {
        original(self);
        if (Main.dedServ || Main.gameMenu || marks.Count == 0) return;
        var batch = Main.spriteBatch;
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            foreach (var m in marks)
            {
                float t = Math.Clamp((Main.GameUpdateCount - m.Tick) / (float)m.Duration, 0f, 1f);
                if (m.Type == Pulse.Wake) Echo(m, t);
                else Impact(m, t);
            }
        }
        finally { batch.End(); }
    }

    // Bake the foamy crescent once per graphics device. The local +X axis is the leading edge.
    // The inner bank splits into narrow undertows and tapers toward the trailing point.
    private static Texture2D Wave()
    {
        var device = Main.instance.GraphicsDevice;
        if (wave is { IsDisposed: false } && wave.GraphicsDevice == device) return wave;
        const int size = 384;
        var pixels = new Color[size * size];
        static float Sat(float x) => Math.Clamp(x, 0f, 1f);
        static float Ridge(float x, float width) => Sat(1f - MathF.Abs(x) / width);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (2 * x + 1f) / size - 1, dy = (2 * y + 1f) / size - 1;
            float r = MathF.Sqrt(dx * dx + dy * dy);
            float a = .13f - MathF.Atan2(dy, dx);
            if (a <= 0f || a >= 2.72f || r > 1) continue;
            float u = a / 2.72f;
            float edge = .908f - .19f * u * u;
            float depth = edge - r;
            float swell = MathF.Sqrt(MathF.Sin(u * MathHelper.Pi)) * (1f - .53f * u);
            float w = .42f * swell;
            float surf = MathF.Sin(a * 13 + r * 23) + .45f * MathF.Sin(a * 39 - r * 14);
            float foam = Ridge(depth - .031f * swell - .013f * surf, .026f);
            float current = Ridge(depth - w * .46f - .021f * surf, .022f)
                + .6f * Ridge(depth - w * .72f + .018f * surf, .013f);
            float film = Sat(depth * 92) * Sat((w - depth + .026f * surf) * 35);
            float crest = Ridge(depth, .017f) + .63f * Ridge(depth + .043f * swell, .008f);
            float crossing = Sat(.48f + .4f * MathF.Sin(a * 34 + 38 * depth) + .22f * MathF.Sin(15 * a - 105 * r));
            var tint = Color.Lerp(Deep, Surf, Sat(1f - depth / Math.Max(w, .001f)));
            tint = Color.Lerp(tint, Aqua, Sat(current + foam * crossing + .36f * Ridge(depth, .13f)));
            tint = Color.Lerp(tint, Pearl, Sat(crest + foam * crossing * .62f));
            float opacity = Sat(Math.Max(film * (.94f - .51f * u), crest + current * .64f))
                * Sat(a * 8) * Sat((1f - u) * 6);
            pixels[y * size + x] = tint * opacity;
        }
        wave = new Texture2D(device, size, size);
        wave.SetData(pixels);
        return wave;
    }

    private static void Crest(Vector2 center, float radius, float turn, float sign, float strength)
    {
        if (strength < .01f) return;
        Texture2D texture = Wave();
        Main.EntitySpriteDraw(texture, center - Main.screenPosition, null, Color.White * strength,
            turn, texture.Size() * .5f, 2.2f * radius / texture.Width,
            sign < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }

    internal static void Swing(Vector2 center, float blade, float sign, float progress, float radius, float opacity)
    {
        // Start tightly at the steel. The crest rolls outward as the blade passes the target.
        float open = MathHelper.SmoothStep(.69f, 1f, Math.Clamp(progress * 2f, 0, 1));
        float r = radius * open;
        float head = blade + .13f * sign;
        Crest(center, r * .86f, head - .26f * sign, sign, opacity * .53f);
        Crest(center, r, head, sign, opacity);
        StrikeLight.Slash(center, r, head - .82f * sign, Deep, Aqua, opacity * .46f);
        StrikeLight.Slash(center, r * .69f, head - .52f * sign, Surf, Pearl, opacity * .41f);
        // Broken gilt trim echoes the ring around Isharmla's crest.
        for (int i = 0; i < 15; i++)
        {
            float u = i / 15f;
            float a = head - sign * (.07f + 1.92f * u);
            Vector2 axis = a.ToRotationVector2();
            float shell = r * (1.085f - .14f * u * u);
            Vector2 at = center + axis * shell;
            float f = opacity * (1f - .78f * u);
            StrikeLight.Ray(at, a + MathHelper.PiOver2, r * .16f, i % 3 == 0 ? 4.5f : 2.1f, Gold, f);
            if (i % 4 == 1) StrikeLight.Star(at, 14f, a, Gold, f);
            float drift = (progress * 1.9f + i * .618f) % 1;
            StrikeLight.Ray(at + axis * drift * 23, a + sign * .81f, 15 + 14 * drift, 4, Pearl, f * (1 - drift));
        }
        Vector2 tip = center + blade.ToRotationVector2() * r;
        StrikeLight.Star(tip, 35f + 16f * open, blade + .4f, Aqua, opacity);
        StrikeLight.Ray(center + blade.ToRotationVector2() * (r * .64f), blade,
            r * .93f, 13, Pearl, opacity * .7f);
    }

    internal static void LeaveWake(Vector2 point, float turn, float radius, float sign)
    {
        if (Main.dedServ || marks.Count >= 64) return;
        marks.Add(new(Pulse.Wake, point, turn, radius, sign, Main.GameUpdateCount, 21));
    }

    private static void Echo(Mark m, float t)
    {
        float f = (1 - t) * (1 - t);
        float a = m.Turn + .33f * t * m.Sign;
        Vector2 point = m.Point + (m.Turn - m.Sign * .85f).ToRotationVector2() * (19 * t);
        Crest(point, m.Scale * (1 + .18f * t), a, m.Sign, f * .56f);
        StrikeLight.Slash(point, m.Scale * (.85f + .23f * t), a - .69f * m.Sign, Deep, Aqua, f * .55f);
        for (int i = 0; i < 12; ++i)
        {
            float b = a - i * .15f * m.Sign;
            float p = (1 - (1 - t) * (1 - t)) * (23f + i % 4 * 9);
            Vector2 pos = point + b.ToRotationVector2() * (m.Scale * (.9f - i * .011f) + p) + Vector2.UnitY * 34 * t * t;
            StrikeLight.Ring(pos, 2 + i % 4, b, .92f, Aqua, f);
            StrikeLight.Ray(pos, b + m.Sign, 16 * (1 - t), 3f, Pearl, f);
        }
    }

    internal static void Hit(NPC target, Vector2 source, Vector2 axis, bool sword, bool crit)
    {
        if (Main.dedServ || marks.Count >= 64) return;
        Vector2 nearest = target.Hitbox.ClosestPointInRect(source);
        Vector2 point = Vector2.Lerp(nearest, target.Center, Math.Min(.7f, 18 / Math.Max(1f, target.Size.Length())));
        float size = (sword ? 87 : 65) * (crit ? 1.11f : 1f);
        marks.Add(new(sword ? Pulse.Sword : Pulse.Cutter, point, axis.ToRotation(), size,
            axis.X >= 0 ? 1 : -1, Main.GameUpdateCount, sword ? 19 : 15));
        Lighting.AddLight(point, .11f, .61f, .83f);
    }

    internal static void Shatter(Vector2 point, Vector2 axis)
    {
        if (Main.dedServ || marks.Count >= 64) return;
        marks.Add(new(Pulse.Break, point, axis.ToRotation(), 42, 1, Main.GameUpdateCount, 13));
    }

    private static void Impact(Mark m, float t)
    {
        Vector2 p = m.Point;
        float f = 1 - t, flash = f * f, spread = 1 - f * f * f;
        float radius = m.Scale * (.19f + .52f * spread);
        bool heavy = m.Type == Pulse.Sword;
        if (m.Type != Pulse.Break)
        {
            float tilt = heavy ? -.69f * m.Sign : m.Turn - .36f;
            StrikeLight.Lens(p, radius, new Color(0, 96, 197), f, m.Sign * t);
            StrikeLight.Ring(p, radius * (1 + .55f * t), tilt, .93f, Aqua, f);
            StrikeLight.Star(p, m.Scale * (1.2f - .35f * t), tilt, Aqua, Math.Min(1, flash * 1.55f));
            StrikeLight.Ray(p, tilt, m.Scale * 2.35f, heavy ? 17 : 10, Color.White, flash);
            if (heavy) StrikeLight.Ray(p, tilt + 1.28f, m.Scale * 1.77f, 11, Gold, flash);
        }
        int count = heavy ? 17 : 10;
        for (int i = 0; i < count; i++)
        {
            float a = 2.4f * i + m.Turn;
            Vector2 dir = a.ToRotationVector2();
            Vector2 at = p + dir * (m.Scale * spread * (.6f + i % 5 * .14f));
            at.Y -= 68f * t * (1 - t);
            StrikeLight.Ray(at, a, (13 + i % 4 * 9) * f, 4 + i % 3, i % 5 == 0 ? Gold : Pearl, f);
            if (i % 3 == 0) StrikeLight.Ring(at, 2 + i % 4, a, .84f, Aqua, f);
        }
    }

    // Two braided strands taper back from the hub. They follow the actual oldPos cache,
    // so no synthetic line connects a newly created projectile to the world origin.
    internal static void Disk(Projectile disk, float opacity)
    {
        Vector2 p = disk.Center;
        Vector2 forward = disk.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 normal = new(-forward.Y, forward.X);
        float rotation = disk.rotation;
        int side = forward.X < 0 ? -1 : 1;
        for (int strand = -1; strand <= 1; strand += 2)
        {
            Vector2 previous = p;
            for (int i = 0; i < disk.oldPos.Length; i++)
            {
                if (disk.oldPos[i] == Vector2.Zero) break;
                float u = (i + 1f) / disk.oldPos.Length;
                float width = 1 - u;
                float phase = rotation * 1.55f + i * .52f;
                Vector2 next = disk.oldPos[i] + disk.Size * .5f
                    + normal * (strand * MathF.Sin(phase) * 13f * width);
                if (Vector2.DistanceSquared(previous, next) > 72f * 72f) break;
                float f = opacity * width;
                ArtsPulse.Line(previous, next, width * 10, Deep, f * .64f, true);
                ArtsPulse.Line(previous, next, width * 5, strand < 0 ? Surf : Aqua, f * .8f);
                ArtsPulse.Line(previous, next, width * 1.6f, Pearl, f * .92f);
                if (i % 4 == 1) StrikeLight.Ray(next, forward.ToRotation(), 19 * width, 3, Gold, f);
                previous = next;
            }
        }
        StrikeLight.Halo(p, 111, Surf, .71f * opacity);
        StrikeLight.Lens(p, 24, Deep, opacity * .78f, rotation);
        for (int i = 0; i < 3; i++)
        {
            float a = rotation + i * MathHelper.TwoPi / 3f;
            Crest(p, 36, a, side, opacity * .89f);
            Vector2 tip = p + a.ToRotationVector2() * 36;
            StrikeLight.Ray(tip, a - side * 1.21f, 25, 5, Pearl, opacity);
            StrikeLight.Star(tip, 9, a, i == 0 ? Gold : Aqua, opacity);
        }
    }
}
