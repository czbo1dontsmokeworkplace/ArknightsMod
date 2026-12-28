using System;
using ArknightsMod.Content.Items.Weapons.Caster;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Caster.Passenger;

internal static class ChainArt
{
    private const string Root = "ArknightsMod/Content/Projectiles/Caster/Passenger/Assets/";
    // Default outfit effects. Keep the cast's mode on every hop, including links
    // that are still visible after the player changes skill or the buff expires.
    internal static Color Tint(ChainKind kind, int mode) => kind switch
    {
        ChainKind.Pudding => new(36, 237, 255), // 4004_pudd_09
        ChainKind.Leizi => mode == 2 ? new(255, 77, 77) : new(77, 122, 255),
        _ => new(255, 165, 57)
    };

    private static void Stamp(string name, Vector2 at, Vector2 size, float turn, Color tint, float alpha, int frame = -1,
        byte opacity = 0)
    {
        if (alpha <= 0 || size.X <= 0) return;
        var t = CasterMaterials.Get(Root + name);
        Rectangle src = frame < 0 ? t.Bounds : t.Frame(1, 4, 0, frame & 3);
        tint.A = opacity;
        Main.EntitySpriteDraw(t, at - Main.screenPosition, src, tint * alpha, turn, src.Size() * .5f,
            size / src.Size(), SpriteEffects.None);
    }

    internal static void Charge(ChainKind kind, Vector2 tip, float phase, int mode)
    {
        float light = Math.Clamp(1f - Math.Abs(phase) * 3, 0, 1);
        Color tint = Tint(kind, mode);
        StrikeLight.Halo(tip, 36, tint, .68f * light);
        if (kind == ChainKind.Pudding)
            Stamp("Special_pudd_01",tip,new Vector2(26),phase * 2,Color.White,light);
        else if (kind == ChainKind.Leizi)
            Stamp("leizi_01",tip,new Vector2(25,36),0,tint,light);
        else
            Stamp("Special_pasngr_04",tip,new Vector2(26),MathHelper.PiOver4 + phase,tint,light);
        if (mode != 0) StrikeLight.Ring(tip, 11 + light * 5, 0, 1, tint, light * .6f);
    }

    internal static void Draw(ChainKind kind, int mode, int hop, Vector2 start, Vector2 end,
        int age, int travel, int seed)
    {
        Color tint = Tint(kind, mode);
        bool thunder = kind == ChainKind.Leizi && mode == 2;
        int elapsed = age - travel;
        float fade = 1 - Math.Clamp(elapsed / 11f, 0, 1);
        float turn = (end - start).ToRotation();
        bool strike = mode == 3 && hop == 0;
        if (fade > 0)
        {
            Vector2 head = Vector2.Lerp(start, end, Math.Min(1f, (age + 1f) / travel));
            float length = start.Distance(head);
            int pieces = Math.Clamp((int)Math.Ceiling(length / (strike ? 44 : 73)), 1, 20);
            Vector2 from = start;
            Vector2 normal = (turn + MathHelper.PiOver2).ToRotationVector2();
            // Keep the ends of each link pinned. Only internal joints and thin branches flicker.
            for (int i = 1; i <= pieces; i++)
            {
                float noise = MathF.Sin(i * 11.57f + seed * 2.41f + age / 3 * 7);
                Vector2 to = Vector2.Lerp(start, head, i / (float)pieces);
                if (i < pieces) to += normal * (noise * (strike ? 18 : kind == ChainKind.Pudding ? 5 : 10));
                Vector2 middle = (from + to) * .5f;
                float a = (to - from).ToRotation();
                float w = from.Distance(to);
                if (kind != ChainKind.Leizi)
                    StrikeLight.Ray(middle, a, w * 1.3f, strike ? 13 : 6, tint, .43f * fade);
                switch (kind)
                {
                    case ChainKind.Pudding:
                        Stamp("shangdian_17",middle,new Vector2(w * 1.08f,24),a,tint,fade);
                        if (mode == 2) Stamp("shangdian_17",middle + normal * 3,new Vector2(w,31),a + MathHelper.Pi,tint,.6f * fade);
                        break;
                    case ChainKind.Leizi:
                        // The staff emits the attack trail. Enemy-to-enemy arcs use the
                        // separate attack_02_line / skill_02_line gradients.
                        Color edge = thunder ? new(113, 41, 41) : new(41, 74, 113);
                        (Color root, Color tip) = (hop == 0, thunder) switch
                        {
                            (true, false) => (new Color(0, 65, 255), tint),
                            (true, true) => (new Color(255, 56, 56), tint),
                            (false, false) => (new Color(44, 131, 167), new Color(51, 179, 255)),
                            (false, true) => (new Color(167, 77, 44), new Color(255, 88, 84))
                        };
                        Color bolt = Color.Lerp(root, tip, (i - .5f) / pieces);
                        StrikeLight.Ray(middle, a, w * 1.35f, 11, edge, .48f * fade, solid: true);
                        Stamp("shandian_15", middle, new Vector2(w * 1.08f, 30), a, bolt, fade, opacity: 164);
                        Color filament = thunder ? new(255, 120, 140) : new(120, 188, 255);
                        Stamp("leizi_lightning01", middle, new Vector2(w, 26), a, filament, fade * .76f);
                        break;
                    default:
                        Stamp("shangdian_16",middle,new Vector2(w * 1.12f, strike ? 34 : 17),a,Color.White,fade,seed + i + age / 2);
                        if (strike || mode == 1)
                            Stamp("Special_pasngr_01",middle,new Vector2(w * 1.3f, strike ? 36 : 17),a,Color.White,fade * .94f);
                        break;
                }
                if (i < pieces && MathF.Abs(noise) > .55f)
                    StrikeLight.Ray(to + normal * (noise * 7),a + noise,23,2,tint,fade);
                from = to;
            }
            StrikeLight.Halo(head, 28, tint, fade);
            if (elapsed < 0) StrikeLight.Star(head, 12, turn, Color.White, fade);
        }
        if (elapsed < 0) return;
        float t = Math.Clamp(elapsed / 19f, 0, 1);
        float power = (1 - t) * (hop == 0 ? 1 : .8f);
        float radius = (1 - (1 - t) * (1 - t)) * (strike ? 72 : mode == 0 ? 32 : 43);
        Color hit = kind == ChainKind.Leizi
            ? Color.Lerp(tint, thunder ? new(255, 77, 243) : new(9, 11, 255), t) : tint;
        StrikeLight.Halo(end, strike ? 112 : 63, hit, power);
        StrikeLight.Star(end, strike ? 44 : 23, seed * .7f, kind == ChainKind.Leizi ? tint : Color.White, power);
        if (kind == ChainKind.Pudding)
        {
            StrikeLight.Ring(end,radius,0,1,tint,power);
            Stamp("Special_pudd_01",end,new Vector2(radius * 1.9f),seed + t,tint,power);
        }
        else if (kind == ChainKind.Leizi)
        {
            StrikeLight.Ring(end,radius,-.4f,.56f,tint,power);
            Stamp("leizi_01",end - Vector2.UnitY * (12 + 24 * t),new Vector2(45,72),.12f,hit,power);
        }
        else
        {
            Stamp("Special_pasngr_04",end,new Vector2(radius * 1.8f),MathHelper.PiOver4,tint,power);
            if (strike) StrikeLight.Ring(end,radius,.08f,.52f,tint,power);
        }
        for (int i = 0; i < (strike ? 12 : 5); i++)
        {
            float a = seed + i * 2.4f;
            Vector2 pos = end + a.ToRotationVector2() * radius * (1 + i % 3 * .25f);
            StrikeLight.Ray(pos, a, (strike ? 42 : 22) * power, 3, hit, power);
        }
    }

    internal static void Storm(Vector2 center, float radius, int age, int lifetime, int seed)
    {
        float fade = Math.Clamp(Math.Min(age, lifetime - age) / 15f, 0, 1);
        Color gold = Tint(ChainKind.Passenger, 3);
        StrikeLight.Ring(center,radius,0,1,gold,fade * .18f);
        for (int i = 0; i < 12; i++)
        {
            float a = seed + i * MathHelper.TwoPi / 12 + age * .008f;
            Vector2 p = center + a.ToRotationVector2() * radius;
            StrikeLight.Ray(p,a,15,3,gold,fade * .78f);
            if (i % 3 == (age / 10) % 3)
                Stamp("shangdian_16",p,new Vector2(104,16),a + MathHelper.PiOver2,Color.White,
                    fade * .7f,age / 3 + i);
        }
        float pulse = 1 - (age % 30) / 30f;
        Stamp("Special_pasngr_04",center,new Vector2(50 + 14 * pulse),MathHelper.PiOver4,gold,fade * (.4f + .4f * pulse));
    }
}
