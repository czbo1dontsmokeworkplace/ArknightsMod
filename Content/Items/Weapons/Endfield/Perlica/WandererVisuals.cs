using System;
using ArknightsMod.Content.Projectiles.Caster.Passenger;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics.CameraModifiers;
using Terraria.ModLoader;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Perlica;

internal static class WandererVisuals
{
    internal static readonly Color Gold = new(255, 211, 55);
    private static readonly Color Core = new(255, 252, 212);
    private static readonly Color Amber = new(255, 148, 19);
    private static readonly Color Sky = new(95, 168, 255);
    private static readonly Color Ash = new(67, 61, 53);
    private static readonly LightningPalette Electricity = new(Amber, Gold, Core, new(.83f,.63f,.12f));
    private const string Directory = "ArknightsMod/Content/Items/Weapons/Endfield/Perlica/";
    private static Asset<Texture2D> scrap, unit;
    internal static void Unload() => scrap = unit = null;

    private static float Sat(float value) => Math.Clamp(value, 0f, 1f);
    private static float Out(float t) => 1f - MathF.Pow(1 - Sat(t), 3f);
    private static Vector2 Angle(float a) => new(MathF.Cos(a), MathF.Sin(a));

    internal static void Impact(Vector2 point, float power, int seed, bool strong)
    {
        if (Main.dedServ || !Main.LocalPlayer.WithinRange(point, 1600f)) return;
        Lighting.AddLight(point, Electricity.Light * power);
        PassengerLightningVisuals.Impact(point, power * .77f, seed, strong, Electricity);
        if (strong)
        {
            float shake = Math.Min(8, power * power * 1.82f);
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(point, Vector2.UnitY,
                shake, 5f, 11, 1150f, "PerlicaImpact"));
        }
    }

    internal static void DrawMark(NPC npc, bool conductive, Vector2 screenPos)
    {
        // Crawling discharge on the target rather than a second status display.
        float time = Main.GlobalTimeWrappedHourly * 7 + npc.whoAmI;
        Vector2 center = npc.Center - screenPos;
        Vector2 spread = Vector2.Min(npc.Size * .5f, new Vector2(66));
        Vector2 prev = center + Angle(time) * spread;
        Color hot = (conductive ? Gold : Amber) * (conductive ? .87f : .54f);
        hot.A = 0;
        for (int j = 1; j <= 12; j++)
        {
            float t = j / 12f;
            Vector2 next = center + Angle(time + t * (conductive ? 4.6f : 1.9f)) *
                spread * (.86f + .19f * MathF.Sin(28 * t + time * 3));
            Vector2 delta = next - prev;
            Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, prev, new Rectangle(0,0,1,1),
                hot * MathF.Sin(t * MathF.PI), delta.ToRotation(), Vector2.Zero,
                new Vector2(delta.Length() + .8f, 1.5f), SpriteEffects.None);
            prev = next;
        }
    }

    internal static float Lift(int stage, int age, int impact)
    {
        float u = Sat(age / (float)impact);
        float snap = Out((age - impact + 6f) / 8f);
        return stage switch
        {
            0 => .34f + .83f * u - snap * .92f,
            1 => -.24f + 1.42f * u - snap * .6f,
            2 => 1.1f - 1.72f * snap,
            _ => .62f + .61f * u - snap * 1.24f
        };
    }

    private static Vector2 UnitAt(Vector2 hand, int side, int stage, int age, int impact)
    {
        float t = Sat(age / (float)impact);
        float a = t * MathHelper.Pi;
        Vector2 offset = stage switch
        {
            0 => new(3f + 11 * t, -9 - 25 * MathF.Sin(a)),
            1 => new(-24 * MathF.Sin(a) + 12 * t, -10 - 33 * MathF.Sin(a)),
            2 => new(18 * MathF.Sin(a), -27 + 37 * t),
            3 => new(-20 + 44 * Out((t - .7f) * 3.4f), -15 - 13 * MathF.Sin(a * 1.5f)),
            _ => new(-15 + 27 * t, -5 - 40 * t)
        };
        offset.X *= side;
        return Vector2.Lerp(hand + offset, hand, Sat((age - impact) / 18f));
    }

    internal static void DrawUnit(Vector2 hand, int side, int stage, int age, int impact)
    {
        unit ??= ModContent.Request<Texture2D>(Directory + "WildWanderer", AssetRequestMode.ImmediateLoad);
        float t = Sat(age / (float)impact);
        float fade = Sat((age + 1) / 4f) * Sat((impact + (stage == 0 ? 12 : 21) - age) / 9f);
        float rotate = (.32f * MathF.Sin(t * 7) + (stage == 4 ? MathHelper.TwoPi * t : -.35f)) * side;
        Main.EntitySpriteDraw(unit.Value, UnitAt(hand, side, stage, age, impact) - Main.screenPosition, null,
            Color.White * fade, rotate, unit.Value.Size() * .5f, .69f + .13f * t,
            side < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
    }

    // Curved slivers share a tangent along the entire stroke. Their tips run ahead of the fading tails.
    private static void Crescent(Vector2 center, Vector2 size, float offset, float sweep, float tilt,
        float thickness, float power)
    {
        if (power < .01f) return;
        Span<Vector2> path = stackalloc Vector2[21];
        for (int i = 0; i < path.Length; i++)
        {
            float t = 1f - i / (path.Length - 1f);
            path[i] = center + (Angle(offset + t * sweep) * size).RotatedBy(tilt);
        }
        Silk(path, thickness * 1.67f, Gold, power, offset * .11f);
        Silk(path[..12], thickness * .42f, Core, power * .75f, offset * .13f);
        Flash(path[0], new(21, 13), Core, power * .87f, tilt);
    }

    private static void Diamond(Vector2 at, float half, float angle, float opacity)
    {
        Vector2 a = Angle(angle) * half;
        Vector2 b = new(-a.Y, a.X);
        Beam(at - a, at - b, Core, 3f, opacity);
        Beam(at - b, at + a, Gold, 3f, opacity);
        Beam(at + a, at + b, Core, 3f, opacity);
        Beam(at + b, at - a, Gold, 3f, opacity);
    }

    private static void Shatter(Vector2 center, int after, int seed, float scale)
    {
        if (after < 0) return;
        float t = Sat(after / 23f), fade = 1 - t, flash = 1 - Sat(after / 8f);
        Glow(center, new Vector2(113, 98) * scale, Amber, .6f * fade);
        Flash(center, new Vector2(142, 78) * scale, Core, flash, seed * .59f);
        Flash(center, new Vector2(106, 103) * scale, Gold, flash, seed * .59f + 1.1f);
        for (int i = 0; i < 8; i++)
        {
            Vector2 axis = Angle(seed * .71f + 2.39996f * i);
            float len = (35 + i % 3 * 16) * scale;
            Vector2 tip = center + axis * len * (.54f + .6f * Out(t));
            Streak(tip, center + (tip - center) * t, i % 2 == 0 ? Core : Gold, (13f - i) * scale, flash);
            if (i % 3 == 0) Arc(center, tip, Amber, 5f * scale, 10f, seed + i + after / 4, fade * .8f);
            Vector2 shard = center + axis * len * Out(t) + Vector2.UnitY * 21 * t * t;
            Ice(shard - axis * 7, shard + axis * 7, 5 * scale, Gold, fade, i * .37f);
        }
    }

    internal static void Breach(Vector2 hand, Vector2 target, int side, int beat, int age, int impact, int seed)
    {
        int after = age - impact;
        float t = Sat(age / (float)impact);
        float fade = 1 - Sat(after / (beat == 0 ? 12f : 23f));
        Vector2 emitter = UnitAt(hand, side, beat, age, impact);
        Glow(emitter, new(50, 47), Gold, t * fade * .55f);
        if (after < 0) Flash(emitter, new(49, 34), Core, t * t * .83f);
        if (beat <= 1)
        {
            Vector2 source = beat == 0 ? target - new Vector2(side * 21, 76) : emitter;
            Diamond(source, 12 * Out(t), .15f * (1 - t), fade * .93f);
            if (after < 6)
            {
                float launch = Sat((after + 9) / 9f);
                Vector2 head = Vector2.Lerp(source, target, launch);
                Streak(source, head, Gold, 19f, launch * fade);
                Arc(source, head, Gold, 8, 7, seed + age / 3, launch * fade);
                Flash(head, new(47, 27), Core, launch * fade, (target - source).ToRotation());
            }
        }
        else if (beat == 2)
        {
            float sweep = Out((after + 12) / 14f);
            Crescent(emitter, new Vector2(32, 15), 1.5f, 3.6f, side * .67f, 6, sweep * fade);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 from = target + new Vector2((-56 + i * 13) * side, -63 - i * 10);
                Vector2 to = target * 2 - from;
                Vector2 end = Vector2.Lerp(from, to, sweep * .71f);
                Arc(from, end, i == 0 ? Core : Gold, i == 0 ? 12 : 6, 8, seed + i, sweep * fade);
                if (i == 0) Streak(from, end, Gold, 20 * sweep, fade);
            }
        }
        else
        {
            float ready = Out((t - .23f) / .77f);
            float surge = Out((after + 10) / 10f);
            Vector2 axis = (target - hand).SafeNormalize(Vector2.UnitX * side);
            Vector2 normal = new(-axis.Y, axis.X);
            Crescent(hand, new(54, 13), age * .13f, 3.94f, -.22f * side, 6, ready * fade);
            Vector2 blade = Vector2.Lerp(hand, target, surge);
            for (int i = 0; i < 4; i++)
            {
                Vector2 at = blade - axis * (i * 19) + normal * (MathF.Sin(age * .14f + i) * 9f);
                Diamond(at, (16 - i * 2) * ready, axis.ToRotation(), ready * fade);
            }
            Streak(hand - axis * 24, blade + axis * 42, Gold, 36, surge * fade);
            Streak(blade + axis * 84, blade - axis * 20, Core, 14, surge * fade);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 tip = blade + axis * 31 + normal * (i * 42);
                Beam(tip, blade - axis * 21, Core, 5, surge * fade);
                Beam(tip, blade + axis * 31, Gold, 7, surge * fade);
            }
        }
        Shatter(target, after, seed, beat == 3 ? 1.40f : .75f + .12f * beat);
    }

    internal static void Execution(Vector2 hand, Vector2 point, int side, int after, int seed)
    {
        float close = Out((after + 25) / 25f);
        float fade = 1 - Sat(after / 17f);
        Vector2 axis = new(.51f * side, -.86f);
        Arc(hand, point, Gold, 14, 19, seed + after / 3, close * fade);
        for (int i = -1; i <= 1; i += 2)
        {
            Vector2 edge = point + axis * i * (1 - close) * 108;
            Crescent(edge, new(53, 19), after * .19f + i * 1.58f, 3.26f, side * .68f, 13, close * fade);
        }
        if (after >= 0) Beam(point - axis * 124, point + axis * 113, Gold, 35, fade);
        Shatter(point, after, seed, 1.8f);
    }

    internal static void Strike(Vector2 hand, Vector2 point, int side, WandererStrikeKind kind, Vector2 offset,
        int age, int after, int seed, int lane = 0)
    {
        float fade = 1 - Sat(after / 24f);
        if (kind == WandererStrikeKind.Relay)
        {
            Arc(point + offset, point, Gold, 18, 23, seed + age / 4, fade);
            Arc(point + offset, point, Core, 6, 13, seed - age / 4, fade);
            Shatter(point, after, seed, 1f);
            return;
        }
        if (kind == WandererStrikeKind.Flash)
        {
            float charge = Out(age / 23f) * fade;
            float lunge = Out((after + 13) / 13f);
            Vector2 slash = Vector2.Lerp(hand, point, lunge);
            Flash(hand, new(228, 20), Sky, 1 - Sat(age / 12f));
            Flash(hand, new(58, 78), Core, 1 - Sat(age / 12f));
            Crescent(slash, new(49, 25), age * .21f, 3.6f, -.55f * side, 14, charge);
            Streak(hand, slash, Gold, 21, lunge * fade);
            Arc(hand, slash, Amber, 8, 27, seed + age / 4, lunge * fade);
            if (after >= 0) Shatter(point, after, seed, 1.43f);
            return;
        }
        if (after < 0)
        {
            float u = age / 30f;
            Vector2 center = hand + new Vector2(-11 * side, 18 - 51 * u);
            for (int i = 0; i < 2; i++)
                Crescent(center + Vector2.UnitY * i * 16, new(39, 12), i * 2.37f + age * .23f, 3.9f, side * -.31f, 6, u);
            return;
        }
        float fork = lane == 1 ? -155f : lane == 2 ? 155f : 0f;
        Vector2 top = point - Vector2.UnitY * Math.Max(650, Main.screenHeight) + new Vector2(fork, 0);
        float flash = 1 - Sat(after / 10f);
        Beam(top, point, Gold, 53, flash);
        Arc(top, point, Core, 8 + 16 * flash, 15, seed + after / 4, fade);
        for (int i = -1; i <= 1; i += 2)
        {
            Vector2 branch = point + new Vector2(i * 68, -151);
            Arc(branch, point, Gold, 10, 21, seed + i * 77 + after / 3, fade);
            Streak(point + new Vector2(i * 97, -78), point, Gold, 31, flash);
        }
        Plasma(point, new(222, 121), Sat(after / 23f), Gold, fade);
        Mist(point, new(203, 84), Sat(after / 31f), Ash, .73f * (1 - Sat((after - 15) / 16f)));
        Shatter(point, after, seed, 1.48f);
    }

    // Upper-left to lower-right in the reference shot. Mirror the gesture with the player.
    private static Vector2 Fall(int side) => new(.407f * side, .914f);

    // The wreckage and energy trails share a single descent curve and impact tick.
    internal const int EntryTicks = 23;
    internal const float EntryDistance = 585f;
    private static float EntryProgress(int after) => MathF.Pow(Sat((after + EntryTicks) / (float)EntryTicks), 2.4f);

    internal static void Orbital(Vector2 hand, Vector2 point, int side, int age, int after, int seed)
    {
        if (age < 110)
        {
            float close = Sat((age - 58) / 38f);
            float lit = Sat(age / 11f) * (1 - Sat((age - 96) / 14f));
            Vector2 pivot = hand - new Vector2(side * 12, 4);
            Flash(hand, new(92, 64), Core, lit, MathHelper.PiOver2);
            Glow(hand, new(96, 90), Gold, (.22f + .39f * close) * lit);
            for (int i = 0; i < 3; i++)
            {
                float s = age * (.12f + .02f * i) + i * 2.4f;
                Crescent(pivot, new Vector2(114 - 17 * i, 30 + i * 7) * (1 - close * .81f),
                    s, 3.4f + close, side * (.61f - i * .36f), (7 + i * 3) * lit, lit);
                Vector2 star = hand + Angle(s) * ((77 - 16 * i) * (1 - close));
                Flash(star, new(33, 23), Core, lit);
                if (age > 51) Arc(star, hand, Gold, 7, 9, seed + i + age / 4, lit);
            }
        }

        if (after is >= -70 and < 0)
        {
            // The outer ellipse shows the blast footprint. A smaller broken ring locks
            // onto its center as tracking ends, even if the portal is above the camera.
            float lit = Sat((after + 70) / 12f);
            float closing = Out((after + 47) / 36f);
            float locked = Sat((after + 11) / 8f);
            float spin = .014f * age * side;
            Vector2 bounds = new Vector2(1, .32f) * WandererOrbitalDrop.MaxRadius;
            Vector2 inner = bounds * (1.04f - .76f * closing);
            for (int i = 0; i < 4; i++)
            {
                float offset = i * MathHelper.PiOver2;
                Crescent(point, bounds, spin + offset, 1.38f, 0, 3f, lit * (.33f + .32f * locked));
                Crescent(point, inner, offset - spin * 2, 1.16f, 0, 4f, lit * .82f);
                Vector2 dart = point + Angle(offset) * inner;
                Streak(dart, Vector2.Lerp(dart, point, .34f), Core, 6, lit * closing);
            }
            Diamond(point, 11 + 9 * (1 - closing), 0, lit);
            Flash(point, new(58, 39), Gold, lit * (.39f + locked * .5f));
            if (after >= -EntryTicks)
                Beam(point - Fall(side) * 165, point, Amber, 4f, .32f + locked * .31f);
        }
        if (after < -EntryTicks) return;
        Vector2 axis = Fall(side);
        Vector2 normal = new(-axis.Y, axis.X);
        Vector2 entry = point - axis * EntryDistance;
        Vector2 top = point - axis * Math.Max(990f, Main.screenHeight * 1.25f);
        float descent = EntryProgress(after);
        Vector2 head = point - axis * (EntryDistance * (1f - descent));
        if (after < -2)
        {
            float aperture = MathF.Sin(MathHelper.Pi * Sat((after + EntryTicks + 1) / (float)(EntryTicks - 1)));
            for (int i = 0; i < 3; i++)
                Crescent(entry, new Vector2(97 - 15 * i, 36 - 4 * i) * (.65f + aperture * .43f),
                    age * .14f + i * 2.1f, 3.6f, axis.ToRotation() + MathHelper.PiOver2, 4 + i * 3, aperture);
            Flash(entry, new(92, 29), Core, aperture, axis.ToRotation() + MathHelper.PiOver2);
        }
        float flash = 1 - Sat(after / 14f);
        float tail = 1 - Sat(after / 47f);
        float width = after < 0 ? 11 : 37 + 51 * flash;
        Beam(top, head, Gold, width * tail, tail);
        for (int i = -3; i <= 3; i++)
        {
            Vector2 d = normal * i * (after < 0 ? 3f : 9f);
            Vector2 tip = head + d;
            Streak(top + d * 1.1f, tip, i % 2 == 0 ? Gold : Core, 9f, .8f * tail);
            if (i % 3 == 0) Arc(top + d, tip, Gold, 7, 15, seed + i * 61 + age / 4, .77f * tail);
        }
        if (after < 0)
        {
            Flash(head, new(106, 36), Core, 1, axis.ToRotation());
            Streak(top + normal * 19, head + normal * 8, new Color(199, 84, 79), 4f, .68f);
            return;
        }

        float t = Sat(after / 82f);
        float expand = Out(after / 25f);
        float radius = WandererOrbitalDrop.RadiusAt(after);
        // A white-hot contact flash gives way to a ground-hugging gold shock ring.
        Flash(point, new(682, 142), Core, flash);
        Flash(point - Vector2.UnitY * 62, new(103, 293), Core, flash * flash);
        Glow(point, new Vector2(2.7f, 1.6f) * radius, Gold, .55f * tail);
        if (after < 36)
        {
            float sweep = Out((after + 2) / 27f);
            float ringFade = 1 - Sat(after / 36f);
            Vector2 ring = new(297 * sweep, 63 * sweep);
            Crescent(point + Vector2.UnitY * 6, ring, .05f, 6.27f, 0, 18 * ringFade, ringFade);
            Crescent(point + Vector2.UnitY * 9, ring * .72f, .08f, 6.27f, 0, 10 * ringFade, ringFade * .75f);
        }
        Mist(point + Vector2.UnitY * 8, new(279, 53), t, new Color(45, 40, 37), .89f * (1 - t));
        Plasma(point, new(484, 290), Sat(after / 48f), Gold, .85f * tail);
        Shatter(point, after, seed, 2.9f);
        for (int i = -1; i <= 1; i += 2)
        {
            Vector2 dust = point + new Vector2(i * 178 * expand, -31 * Out(t));
            Mist(dust, new(270, 160), t, new Color(123, 107, 87), .9f * (1 - t));
            for (int j = 0; j < 4; j++)
            {
                float drift = Out((after - j * 3) / 53f);
                Vector2 eddy = point + new Vector2(i * (56 + 79 * j) * drift, 10 - drift * (26 + (j % 2) * 51));
                float size = 28 + 136 * drift;
                Mist(eddy, new Vector2(size, size * .77f), drift, new Color(81, 73, 65),
                    .72f * (1 - t) * MathF.Sin(drift * 2.85f), i * drift * 2);
            }
            Vector2 wave = point + new Vector2(i * 261 * expand, 7);
            Streak(point, wave, Core, 22 * tail, tail);
            Arc(point, wave, Gold, 11, 15, seed + i + after / 4, tail);
        }
        for (int i = 0; i < 12; i++)
        {
            Vector2 dir = Angle(-.22f - i * .24f);
            Vector2 tip = point + dir * ((119 + i % 4 * 35) * expand);
            Streak(tip, Vector2.Lerp(point, tip, .08f + i % 4 * .07f), i % 2 == 0 ? Core : Gold, (18 + i) * flash, .76f * flash);
        }
    }

    internal static void Wreckage(Vector2 point, int side, int after, int seed)
    {
        if (after < -EntryTicks) return;
        scrap ??= ModContent.Request<Texture2D>(Directory + "WandererSalvage", AssetRequestMode.ImmediateLoad);
        Texture2D plate = scrap.Value;
        Vector2 axis = Fall(side);
        Vector2 hit = point - Main.screenPosition;
        float sink = Out(after / 19f);
        float fade = after < 0 ? Sat((after + EntryTicks + 1) / 5f) : 1 - sink;
        float descent = EntryProgress(after);
        if (fade > 0)
        {
            // Emerge broadside, then pivot the fractured tip onto the impact point.
            float tilt = axis.ToRotation() - side * .53f * (1 - descent);
            Vector2 body = hit - axis * (EntryDistance * (1 - descent) - 38 * sink);
            Vector2 pivot = plate.Size() * new Vector2(.5f + .45f * descent, .5f + .08f * side * descent);
            Main.EntitySpriteDraw(plate, body, null, Color.Lerp(Color.White, Ash, Sat(after / 19f)) * fade,
                tilt, pivot, 2f, side < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
        }
        if (after <= 0) return;
        float reveal = Sat(after / 8f);
        for (int i = 0; i < 35; i++)
        {
            float r = MathF.Abs(MathF.Sin(seed * .15f + i * 49.37f));
            float t = Sat(after / (46 + 21 * r));
            float spread = 1f - MathF.Pow(1f - t, 5);
            Vector2 pos = hit + new Vector2((i % 2 == 0 ? 1 : -1) * (32 + r * 173) * spread,
                -4f * t * (1 - t) * (29 + i % 9 * 18) + t * 15);
            int width = 5 + i % 9, height = 3 + i % 6;
            Rectangle fragment = new(plate.Width / 6 + i * 13 % (plate.Width / 2),
                plate.Height / 4 + i * 7 % (plate.Height / 4), width, height);
            Color tint = Color.Lerp(i % 4 == 0 ? Gold : Color.White, Ash, t);
            Main.EntitySpriteDraw(plate, pos, fragment, tint * (reveal * (1 - t)),
                i + t * 5, fragment.Size() * .5f, .42f + .73f * r, SpriteEffects.None);
        }
    }
}
