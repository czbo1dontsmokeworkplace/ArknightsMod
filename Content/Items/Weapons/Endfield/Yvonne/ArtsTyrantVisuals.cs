using System;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Yvonne;

public sealed class ArtsTyrantVisualConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;
    [DefaultValue(false)]
    public bool ReducedEffects { get; set; }
}

internal static class ArtsTyrantVisuals
{
    internal static readonly Color Pink = new(255, 48, 149);
    internal static readonly Color Aqua = new(48, 201, 255);
    private static readonly Color Pearl = new(211, 254, 255);
    private static readonly Color Ocean = new(21, 107, 247);
    private static readonly Color Rose = new(255, 128, 194);
    private static Texture2D bot;
    internal static bool Reduced => ModContent.GetInstance<ArtsTyrantVisualConfig>().ReducedEffects;
    private static float Sat(float n) => Math.Clamp(n, 0f, 1f);
    private static float Rise(float t) => 1 - MathF.Pow(1 - Sat(t), 3);
    private static float Salt(int i)
    {
        uint x = unchecked((uint)i * 2654435761u);
        x = unchecked((x ^ x >> 16) * 2246822519u);
        return (x >> 8) / 16777216f;
    }

    internal static void Report(Vector2 at, ArtsShot shot)
    {
        bool heavy = shot is ArtsShot.Heavy or ArtsShot.Finish or ArtsShot.Execute;
        var sound = shot == ArtsShot.Ice ? EndfieldSound.PistolIce : EndfieldSound.PistolShot;
        SoundEngine.PlaySound(sound with
        {
            MaxInstances = 4,
            Pitch = heavy ? -.29f : shot == ArtsShot.Rapid ? .15f : shot == ArtsShot.Ice ? -.09f : -.09f + .04f * (int)shot,
            Volume = heavy ? .64f : shot == ArtsShot.Rapid ? .24f : .44f
        }, at);
        if (heavy) Impact(at, shot == ArtsShot.Finish ? 3.6f : 1.6f);
    }

    internal static void Impact(Vector2 at, float amount)
    {
        if (Reduced || !Main.LocalPlayer.WithinRange(at, 960)) return;
        Main.instance.CameraModifiers.Add(new PunchCameraModifier(at, Vector2.UnitY, amount, 7, 10, 960, "YvonneBurst"));
    }

    // A short, open strip. Several ribbons can twist around the same axis without
    // uniformly bright outlines or reticles covering targets.
    internal static void Swirl(Vector2 c, Vector2 radii, float phase, float tilt, float width, Color tint,
        float power, float sweep)
    {
        Span<Vector2> path = stackalloc Vector2[27];
        for (int i = 0; i < path.Length; i++)
        {
            float f = i / 26f;
            path[i] = c + ((phase - f * sweep).ToRotationVector2() * radii).RotatedBy(tilt);
        }
        Silk(path, width, tint, power, .33f);
    }

    internal static void Corkscrew(Vector2 center, Vector2 axis, float length, float width, float phase, Color tint)
    {
        Span<Vector2> path = stackalloc Vector2[22];
        var n = new Vector2(-axis.Y, axis.X);
        for (int i = 0; i < path.Length; i++)
        {
            float u = i / 21f;
            path[i] = center - axis * (u * length) + n * MathF.Sin(phase + u * 11) * width * MathF.Sin(u * 2.8f);
        }
        Silk(path, width, tint == Pink ? Aqua : Pink, .92f, phase * .1f);
    }

    internal static void Orb(Vector2 center, float diameter, float turn)
    {
        Glow(center, new Vector2(diameter * 2.6f), Pink, .69f);
        Swirl(center, new Vector2(.74f, .38f) * diameter, turn, turn * .39f, diameter * .4f, Aqua, .97f, 5.85f);
        if (!Reduced)
            Swirl(center, new Vector2(.62f, .32f) * diameter, -turn, -turn * .23f, diameter * .23f, Pearl, .8f, 3.7f);
    }

    // Fourth round vents two fans of frost. The puff travels farther than the muzzle flash.
    internal static void ColdVent(Vector2 c, Vector2 axis, int age, int stamp)
    {
        Vector2 normal = new(-axis.Y, axis.X);
        float angle = axis.ToRotation();
        for (int i = 0; i < 6; i++)
        {
            float t = Sat((age - (i / 2) * 1.4f) / 10f);
            if (t <= 0 || t >= 1) continue;
            float scatter = Salt(stamp * 31 + i);
            float spread = Rise(t);
            float sign = (i & 1) == 0 ? 1f : -1f;
            Vector2 at = c + axis * (9 + (25 + 26 * scatter) * spread)
                + normal * sign * (3 + (9 + 13 * scatter) * t) - Vector2.UnitY * (t * t * 11);
            float alpha = MathF.Sin(t * MathF.PI) * (1 - t * .56f);
            Mist(at, new Vector2(34, 21) * (.44f + t * 1.5f), .2f + t * .7f,
                i % 3 == 0 ? Pearl : Aqua, .69f * alpha, angle + sign * (.23f + t));
            Vector2 tip = at + axis * (5 + 13 * scatter);
            Ice(at, tip, 3f + 3 * scatter, Pearl, .83f * alpha, scatter);
        }
    }

    internal static void Muzzle(Vector2 c, Vector2 axis, ArtsShot shot, int age, int stamp)
    {
        if (shot == ArtsShot.Fourth && !Reduced) ColdVent(c, axis, age, stamp);
        bool heavy = shot is ArtsShot.Heavy or ArtsShot.Finish or ArtsShot.Execute;
        bool blue = shot is ArtsShot.Fourth or ArtsShot.Ice || heavy || shot == ArtsShot.Rapid && (stamp & 16) == 0;
        float t = Sat(age / (shot == ArtsShot.Rapid ? 6f : heavy ? 13f : 10f));
        float scale = (heavy ? 1.52f : shot == ArtsShot.Rapid ? .79f : 1f);
        Color tint = blue ? Aqua : Pink;
        float power = 1 - t;
        if (power <= 0) return;
        Vector2 n = new(-axis.Y, axis.X);
        float angle = axis.ToRotation();
        Flash(c, new Vector2(107, 46) * scale, tint, power, angle);
        Flash(c, new Vector2(57, 34) * scale, Pearl, power, angle + .91f);
        Glow(c + axis * 13, new Vector2(104, 55) * scale, tint, power * .74f, angle);
        if (heavy)
        {
            Vector2 front = c + axis * (24 + t * 34) * scale;
            float reach = (14 + Rise(t * 2) * 12) * scale;
            for (int j = -1; j <= 1; j++)
                Ice(c - axis * 2, front + n * (j * reach), 15 * scale, Pearl, power, j * .27f);
            Beam(front - n * reach, front + n * reach, Rose, 6f, power * .67f);
        }
        if (!Reduced && shot != ArtsShot.Rapid)
        {
            Swirl(c + axis * (13 + t * 18), new Vector2(10, 21) * scale, age * .46f,
                angle + .28f, 13 * scale, blue ? Pink : Rose, power, 5.4f);
            for (int j = 0; j < 6; j++)
            {
                Vector2 tip = c + axis.RotatedBy((Salt(stamp + j) - .5f) * 1.86f) *
                    ((18 + Salt(j + 9) * 41) * scale * (.6f + t));
                Streak(Vector2.Lerp(c, tip, .27f + t * .54f), tip, j % 2 == 0 ? tint : Pearl, 5.4f, power);
            }
        }
    }

    internal static void Windup(Vector2 c, Vector2 axis, float t)
    {
        float angle = axis.ToRotation();
        float p = Main.GlobalTimeWrappedHourly * 16;
        Swirl(c, new Vector2(26, 18) * (1.15f - .51f * t), p, angle - .6f, 11, Pink, .92f, 5.6f);
        Swirl(c + axis * 8, new Vector2(16, 27) * (.72f + .36f * t), -p, angle + .25f, 13, Pink, .82f, 4.3f);
        for (int j = 0; j < 6; j++)
        {
            Vector2 d = (j * 2.4f + p * .24f).ToRotationVector2();
            float offset = 1f - (p * .13f + j * .29f) % 1f;
            Streak(c + d * (58 * offset), c + d * (33 * offset), j == 1 ? Pearl : Rose, 4f, 1 - offset);
        }
        Flash(c, new Vector2(178, 51), Aqua, t * t);
    }

    internal static void Flower(Vector2 c, float t, float size, int seed, float bearing)
    {
        float fade = 1 - Sat((t - .18f) / .82f);
        float bloom = Rise(t * 3);
        float push = size * (.63f + bloom * .43f);
        Frost(c, new Vector2(2.45f, 1.62f) * push, t, Aqua, .81f * fade, bearing);
        Flash(c, new Vector2(2.3f, 1.3f) * size, Color.White, 1 - Sat(t * 2.8f), bearing + .32f);
        Glow(c, new Vector2(2.34f) * size, Pink, fade * .46f);
        int count = Reduced ? 5 : size < 35 ? 6 : 11;
        for (int i = 0; i < count; i++)
        {
            float s = Salt(seed * 17 + i);
            Vector2 ray = (i * 2.4f + bearing + s * .36f).ToRotationVector2();
            Vector2 tip = c + ray * push * (.55f + s * .62f) + Vector2.UnitY * (t * t * size * .24f);
            Vector2 root = Vector2.Lerp(c, tip, .04f + t * .74f);
            if (i % 3 == 0)
                Streak(root, tip, Rose, size * .13f, fade);
            else Ice(root, tip, size * (.09f + .20f * s) * fade, i % 2 == 1 ? Aqua : Pearl, fade, s);
        }

        if (Reduced || size < 35) return;
        for (int i = 0; i < 4; i++)
        {
            float k = Salt(seed + 73 * i);
            Vector2 p = c + (i * 1.76f + k).ToRotationVector2() * push * .72f - Vector2.UnitY * (size * t * .52f);
            float r = (2.8f + size * .047f) * (.6f + k);
            Swirl(p, new Vector2(r), i - 4 * t, t, 4, Pink, fade, 5.8f);
            Flash(p - new Vector2(r * .45f), new Vector2(13f), Pearl, fade);
        }
    }

    internal static void Glacier(Vector2 c, int radius, float t, bool collapse, int seed)
    {
        float fade = 1 - Sat((t - .47f) / .53f);
        float open = Rise(t * 3.8f);
        float r = radius * open;
        Vector2 basePoint = c + new Vector2(0, 24);
        Color edge = collapse ? Pink : Aqua;
        Flash(c, new Vector2(320, 165), Pink, 1 - Sat(t * 4));
        Plasma(c, new Vector2(245, 136), t, Pink, .87f * (1 - Sat(t * 2.3f)));
        Frost(c, new Vector2(2.6f, 1.86f) * r, t, Aqua, fade);
        Mist(basePoint, new Vector2(radius * (1.63f + t * 1.6f), 90 + 49 * t), t, Pearl, .87f * fade);
        if (collapse)
        {
            Swirl(basePoint, new Vector2(r, r * .85f), 3.14f, 0, 19f, Aqua, fade, -MathHelper.Pi);
            Swirl(basePoint, new Vector2(r, r * .22f), t * 5, 0, 15, Rose, fade, 6.2f);
        }
        int count = Reduced ? 7 : 15;
        for (int j = 0; j < count; j++)
        {
            float u = j / (count - 1f) * 2 - 1;
            float s = Salt(seed * 9 + j);
            float growth = Rise((t - .055f - s * .12f) * 5f);
            if (growth <= .01f) continue;
            Vector2 foot = basePoint + new Vector2(u * radius * .5f, s * 18);
            Vector2 tip = foot + new Vector2(u * .44f + s * .17f - .085f,
                -(.32f + .71f * (1 - Math.Abs(u))) * (.46f + s * .74f)) * (radius * growth * (.55f + .45f * fade));
            float width = (collapse ? 12 : 35) * (.62f + s) * growth * fade;
            Ice(foot, tip, width, j % 3 == 1 ? Pearl : edge, fade, s);
            if (!Reduced)
            {
                Vector2 chunk = tip + new Vector2((s - .5f) * 153 * t, 177 * t * (t - .78f));
                Ice(chunk, chunk + new Vector2(8 * u, -15 * s), 7 * s, Pearl, fade, s * .42f);
            }
        }
        if (!Reduced)
            Swirl(c, new Vector2(r, r * .27f), -11 * t, -.09f, 25, Pearl, .72f * fade, 5.7f);
    }

    internal static void Pillar(Vector2 c, float length, float t)
    {
        float f = 1 - t;
        Vector2 tip = c - Vector2.UnitY * length * (1 + Rise(4 * t));
        Beam(c + Vector2.UnitY * 19, tip, Aqua, 45f * f, f * .8f);
        Beam(c + new Vector2(12, 10), tip + new Vector2(12, -10), Pink, 15 * f, f);
        Flash(c, new Vector2(155, 42), Pearl, f);
    }

    internal static void Vortex(Vector2 c, float t, float radius, int age, int seed)
    {
        Color tint = (seed & 1) == 0 ? Aqua : Pink;
        float lift = MathF.Sin(t * MathHelper.Pi);
        for (int j = 0; j < 3; j++)
        {
            Vector2 radii = new Vector2(1, .32f) * radius * (1 - t * .65f - j * .11f);
            Vector2 p = c - Vector2.UnitY * (j * 13 + 27 * t);
            Swirl(p, radii, .32f * age + j * 2.1f, (j - 1) * .17f, 29 * lift, tint, .88f * lift, 4.7f);
        }
        Mist(c, new Vector2(2.3f, .87f) * radius * (1 - .52f * t), t, tint, .82f * lift);
        Flash(c, new Vector2(157, 65), tint, lift);
    }

    internal static void Field(Vector2 c, float radius, float u)
    {
        Glow(c + new Vector2(0, 18), new Vector2(radius * 3, 125), Ocean, .58f);
        // The trailing ends of the streams wind inward between suction pulses.
        for (int j = 0; j < 3; j++)
        {
            float pulse = (u * 4 + j * .33f) % 1;
            float spread = radius * (1 - pulse * .72f);
            var focus = c + new Vector2(0, 18 - pulse * 24);
            Swirl(focus, new Vector2(spread, spread * .29f), u * 16 + j * 2.1f, .045f * (j - 1),
                13 + 11 * pulse, j == 2 ? Pink : Aqua, MathF.Sin(pulse * MathF.PI) * .81f, 3.84f);
        }
        float t = u * 4f % 1;
        for (int i = 0; i < (Reduced ? 4 : 12); i++)
        {
            float f = (t + i * .18f) % 1;
            Vector2 d = (i * 2.44f + f * 1.33f).ToRotationVector2() * new Vector2(radius, radius * .61f);
            Streak(c + d * (1 - f), c + d * (.84f - f), i % 3 == 0 ? Pink : Aqua, 5, MathF.Sin(f * MathHelper.Pi));
        }
    }

    internal static void Status(NPC npc, bool frozen, int layers)
    {
        float bob = MathF.Sin(Main.GlobalTimeWrappedHourly * 6 + npc.whoAmI);
        for (int i = 0; i < layers; i++)
        {
            Vector2 p = npc.Top + new Vector2((i - .5f * (layers - 1)) * 7, -7 + bob);
            Ice(p, p - Vector2.UnitY * 11, 7, Pearl, 1f, i * .23f);
        }
        if (!frozen) return;
        Vector2 size = Vector2.Min(npc.Size, new Vector2(110));
        Frost(npc.Center, size * 1.55f, .34f, Aqua, .58f);
        for (int j = -2; j <= 2; j++)
        {
            Vector2 foot = npc.Center + new Vector2(j * size.X * .18f, size.Y * .46f);
            Ice(foot, foot + new Vector2(j * 6, -size.Y * (.39f + .24f * Salt(j + 36))), 14, Aqua, .9f, Salt(j));
        }
    }

    private static Vector2 Satellite(Vector2 c, int age, int j, int finishing)
    {
        float phase = age * .04f + j * MathHelper.TwoPi / 3;
        return c + new Vector2(MathF.Cos(phase) * 47, MathF.Sin(phase) * 21 + 6)
            * (1 - .55f * Sat(finishing / 24f));
    }

    internal static void Barrage(Vector2 c, int age, int finishing)
    {
        float t = Sat(age / 90f);
        float f = Sat(finishing / 24f);
        if (age < 20) Flash(c, new Vector2(285, 95), Pearl, 1 - age / 20f);
        Vector2 foot = c + new Vector2(0, 19);
        for (int j = 0; j < 3; j++)
        {
            Vector2 at = Satellite(c, age, j, finishing);
            Glow(at, new Vector2(35), Pink, .79f);
            Swirl(foot, new Vector2(1, .23f) * (40 + 11 * j) * (.5f + .5f * t), j * 2f + age * .06f,
                0, 5 + f * 11, j == 2 && f > 0 ? Pink : Aqua, .6f + f * .3f, 6.17f);
        }
        if (f > 0) Flash(c, new Vector2(216, 64), Rose, f);
    }

    internal static void Assistants(Vector2 c, int age, int finishing)
    {
        for (int i = 0; i < 3; i++) Device(Satellite(c, age, i, finishing), .79f, MathF.Sin(i + age * .13f) * .22f);
    }

    internal static void Device(Vector2 at, float scale, float tilt)
    {
        bot ??= CreateDevice();
        Main.EntitySpriteDraw(bot, at - Main.screenPosition, null, Color.White, tilt,
            bot.Size() * .5f, scale, SpriteEffects.None);
    }

    private static Texture2D CreateDevice()
    {
        string[] rows = [
            "    kkk     kkk    ",
            "    kwpk   kpwk    ",
            "    kppkkkkkppk    ",
            "   kkpppwwwpppkk   ",
            "  kpppwrrrrrrpppk  ",
            " kpppwrrrrrrrrpppk ",
            " kppwrrkkkkkrrrppk ",
            "kkprrkkbbbbbkkrrpkk",
            "kckrkkbcccccbkkrkck",
            "kckrkbccwwwccbkpkck",
            "kckrkkbcccccbkkpkck",
            "kkkprkkbbbbbkkppkkk",
            " kppppkkkkkppppppk ",
            "  kdpppppppppppdk  ",
            "   kdddddpdddddk   ",
            "    kkkkwwwkkkk    ",
            "       kkkkk       "
        ];
        const int w = 19;
        Color[] pixels = new Color[w * rows.Length];
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < w; x++)
            pixels[y * w + x] = rows[y][x] switch
            {
                'w' => Color.White, 'c' => new Color(84, 245, 255), 'b' => Ocean, 'r' => Rose,
                'p' => Pink, 'k' => new Color(42, 24, 58), 'd' => new Color(136, 32, 103),
                _ => Color.Transparent
            };
        var texture = new Texture2D(Main.spriteBatch.GraphicsDevice, w, rows.Length);
        texture.SetData(pixels);
        return texture;
    }

    internal static void Unload()
    {
        var old = bot;
        bot = null;
        if (old != null) Main.QueueMainThreadAction(old.Dispose);
    }
}

