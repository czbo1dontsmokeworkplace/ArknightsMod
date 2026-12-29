using System;
using System.Collections.Generic;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Items.Weapons.Medic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Medic.Arts;

// Original PNGs are stored verbatim. Coordinates below select Unity atlas cells at runtime.
internal static class MedicArtsVfx
{
    internal const string Root = "ArknightsMod/Content/Textures/MedicVfx/Original/Arts/";
    internal static readonly Dictionary<string, Texture2D> Materials = [];
    internal static Texture2D Texture(string path)
    {
        if (Materials.TryGetValue(path, out var texture)) return texture;
        string asset = path.Contains('/') ? path : Root + path;
        texture = ModContent.Request<Texture2D>(asset, AssetRequestMode.ImmediateLoad).Value;
        // These exported masks store straight RGB, including white in almost-transparent
        // pixels. SpriteBatch.AlphaBlend expects premultiplied RGB. Normalize the loaded
        // resource once, keeping embedded PNGs and already premultiplied textures intact.
        if (asset.StartsWith("ArknightsMod/Content/Textures/MedicVfx/Original/", StringComparison.Ordinal))
        {
            Color[] pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            if (Array.Exists(pixels, c => c.A is > 0 and < 240 && Math.Max(c.R, Math.Max(c.G, c.B)) > c.A + 16))
            {
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color c = pixels[i];
                    pixels[i] = Color.FromNonPremultiplied(c.R, c.G, c.B, c.A);
                }
                texture.SetData(pixels);
            }
        }
        Materials[path] = texture;
        return texture;
    }
    internal static Color Light(Color color, float opacity = 1) =>
        new Color(color.R, color.G, color.B, 0) * MathHelper.Clamp(opacity, 0, 1);

    internal static bool Visible(Vector2 at) => !Main.dedServ && at.DistanceSQ(Main.screenPosition
        + new Vector2(Main.screenWidth, Main.screenHeight) * .5f) < 2000 * 2000;

    internal static void Sprite(string name, Vector2 at, Vector2 size, Color tint, float opacity,
        float angle = 0, int age = 0, bool solid = false)
    {
        if (Main.dedServ || opacity <= 0) return;
        Texture2D tex = Texture(name);
        (int x, int y) = name switch
        {
            "flipbook_98" or "fire_01" => (4, 4),
            "smoke_37" or "star_34" => (3, 3),
            "star_69" => (4, 2),
            "blood_04" or "water_27" or "water_06" or "star_56" or "star_56_1"
                or "star_168" or "star_169" or "char_agoat2_02" => (2, 2),
            _ => (1, 1)
        };
        int cell = age / 3 % (x * y);
        Rectangle frame = tex.Frame(x, y, cell % x, cell / x);
        if (name == "lumen_01") frame = new Rectangle(0, 31, 128, 64);
        if (name == "M3_03") frame = new Rectangle(64, 0, 64, 64);
        if (name == "flow_68") frame = new Rectangle(0, 64, 128, 64);
        if (name == "trail_133") frame.Width /= 2;
        Main.EntitySpriteDraw(tex, at - Main.screenPosition, frame,
            solid || name == "shizi_02" ? tint * opacity : Light(tint, opacity), angle,
            frame.Size() * .5f, size / frame.Size(), SpriteEffects.None);
    }

    internal static void Puff(string sprite, Vector2 at, Vector2 velocity, Vector2 size, Color start, Color end,
        int life = 22, float opacity = .85f, float angle = 0, float growth = 0, float spin = 0, int delay = 0)
    {
        if (ParticleManager.activeParticles.Count >= 1200 || !Visible(at)) return;
        new T_Medic_Arts_Mote(sprite, at, velocity, size, start, end, life, opacity, angle, growth, spin, delay).Spawn();
    }

    // Role colors in the catalog are retained for items and UI. These are effect colors.
    internal static Color Tint(int id) => id switch
    {
        4 or 6 or 7 or 8 or 9 => new(25, 150, 255),
        5 => new(255, 190, 91),
        13 => new(84, 241, 255),
        14 => new(234, 141, 86),
        15 => new(66, 218, 229),
        16 => new(167, 227, 52),
        17 or 18 => new(213, 255, 26),
        19 => new(160, 163, 255),
        20 => new(120, 216, 255),
        21 => new(255, 56, 56),
        23 => new(116, 238, 255),
        _ => new(76, 255, 61)
    };

    private static void Sparks(Vector2 at, int id, int count, bool gather = false)
    {
        string spark = id switch
        {
            5 => "star_12", 10 or 11 or 13 or 15 or 18 or 19 => "star_23",
            14 or 16 or 17 => "star_56", 20 => "star_56_1", 21 => "star_22", 23 => "star_34",
            4 or 8 or 9 => "star_02", _ => "star_12"
        };
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = (i * MathHelper.TwoPi / count + .37f).ToRotationVector2();
            Color color = id == 15 && i % 2 == 0 ? new Color(255, 64, 64) : Tint(id);
            Puff(spark, at + dir * (gather ? 20 : 3), dir * (gather ? -1.8f : 1.6f) - Vector2.UnitY * .35f,
                new Vector2(8 + i % 3 * 3), Color.Lerp(color, Color.White, .65f), color,
                17 + i % 4 * 3, .92f, i, -.45f, .04f);
        }
    }

    // Cast and activation have different attachment points and resources.
    internal static void Cast(Vector2 at, Vector2 aim, int id, int skill = -1)
    {
        if (!Visible(at)) return;
        Color tint = Tint(id);
        if (skill >= 0)
        {
            if (id == 5 && skill == 1)
                Puff("star_36", at, Vector2.Zero, new(60), Color.White, tint, 19, .9f, 0, -.75f);
            else if (id is 0 or 1 or 2 or 3 or 10 or 11 or 12 or 13 or 22)
                Puff("fire_01", at, -Vector2.UnitY, new(42, 58), new(106, 255, 182), new(40, 255, 0), 32);
            else
                Puff("star_02", at, Vector2.Zero, new(38), Color.White, tint, 18, .68f, 0, .5f);
            Sparks(at, id, 10, true);
            return;
        }
        // Bandage and vials start at their muzzle. No extra magic emblem on the throw.
        if (id is 0 or 1 or 3) return;
        float angle = aim.ToRotation();
        void Flash(string name, float width, float height, float rotation = 0, float growth = .5f)
            => Puff(name, at, Vector2.Zero, new(width, height), Color.Lerp(tint, Color.White, .55f), tint,
                18, .9f, rotation, growth);
        switch (id)
        {
            case 2:
                Puff("star_09", at, Vector2.Zero, new(19), new(93, 255, 0), new(226, 255, 180), 12, .72f, 0, -.45f);
                Puff("star_03", at, Vector2.Zero, new(42, 27), Color.White, tint, 13, .85f, angle, -.45f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 ray = aim.RotatedBy(side * .65f);
                    Puff("trail_01_C", at - ray * 12, ray * 1.1f, new(28, 8), tint, Color.White, 12, .72f, ray.ToRotation(), -.64f);
                    Puff("star_01", at + ray * 5, ray * .7f, new(9), Color.White, tint, 16);
                }
                return;
            case 12 or 22:
                Flash("star_09", 31, 31);
                Flash("star_03", 50, 26, angle);
                Flash("trail_01_C", 46, 14, angle, -.65f);
                break;
            case 4 or 8:
                Flash("water_13", 45, 37, angle);
                Flash("smoke_02", 31, 30);
                Puff("water_18", at, aim * 1.6f, new(38, 13), Color.White, tint, 13, .86f, angle);
                break;
            case 5:
                Flash("star_36", 42, 42);
                Flash("trail_15", 61, 14, -MathHelper.PiOver2);
                break;
            case 6 or 7:
                Flash(id == 6 ? "water_06" : "water_02", 34, 34);
                Flash("water_01", 35, 27, angle);
                break;
            case 9 or 23:
                Flash("trail_24", 46, 18, angle);
                if (id == 9) Flash("lumen_02", 22, 22);
                break;
            case 10 or 11:
                Flash("star_11", 36, 36);
                Flash("ray_15", 42, 42);
                break;
            case 13:
                Flash("qilang_01", 52, 27);
                Flash("star_23", 30, 30);
                break;
            case 14:
                Flash("ray_57", 40, 40);
                Flash("trail_54", 48, 17, angle);
                break;
            case 15:
                Flash("star_04", 28, 28);
                MedicLightningVfx.PairedHalo(at);
                break;
            case 16:
                Flash("ray_30_2", 42, 42);
                Flash("flow_65", 44, 16, angle);
                break;
            case 17: Flash("ray_06", 48, 48, 0, -.75f); break;
            case 18 or 19: Flash("ray_19", 43, 43); break;
            case 20:
                Flash("star_169", 39, 39);
                Puff("char_agoat2_02", at, -Vector2.UnitY, new(18), Color.White, Color.LightPink);
                break;
            case 21:
                Flash("star_22", 36, 36);
                Flash("trail_09", 27, 10, angle + MathHelper.Pi);
                Puff("blood_04", at, aim * 1.4f, new(22), tint, Color.DarkRed);
                break;
        }
        Sparks(at, id, 5, true);
    }

    internal static void Flight(MedicArt art, Vector2 previous) => MedicSpriteFlightVisuals.Flight(art, previous);
    internal static void DrawArt(MedicArt art) => MedicSpriteFlightVisuals.Draw(art);

    internal static void Treatment(Vector2 center, int profile, int cleansed)
    {
        if (!Visible(center)) return;
        Color tint = Tint(profile);
        Color end = profile switch
        {
            5 => new(255, 124, 66), 13 => new(0, 97, 255), 14 => new(102, 131, 91),
            15 => new(42, 111, 102), 18 => new(30, 255, 0), 20 => new(253, 138, 138),
            23 => new(180, 212, 255), _ => tint
        };
        string cross = profile switch
        {
            0 or 1 or 2 or 3 or 10 or 11 or 12 or 17 or 22 => "shizi_02",
            15 => "Special_04", 16 => "ray_30_2", 20 => "star_168",
            23 => "reed2_weic_09", _ => "shizi_03"
        };
        Color start = profile switch
        {
            5 => new(255, 240, 157), 13 => new(184, 246, 255), 14 => new(40, 171, 106),
            15 => new(74, 165, 154), 21 => Color.Red,
            _ => cross == "shizi_02" ? new(172, 255, 13) : tint
        };
        if (profile == 2)
        {
            Puff("star_02", center, Vector2.Zero, new(40), new(157, 255, 118), new(59, 146, 14), 30, .32f, 0, .45f);
            Puff("shizi_02", center - Vector2.UnitY * 6, -Vector2.UnitY * 1.35f,
                new(18), new(172, 255, 13), new(0, 255, 12), 33, 1, 0, -.22f);
            for (int i = 0; i < 7; i++)
            {
                Vector2 dir = (i * MathHelper.TwoPi / 7).ToRotationVector2();
                Puff("star_12", center + dir * 9, dir * .75f - Vector2.UnitY * .78f,
                    new(12 + i % 3 * 3), new(219, 255, 171), new(51, 255, 0), 31 + i % 3 * 5, .95f, i, -.55f, .05f, i);
            }
            return;
        }
        Puff("star_02", center, Vector2.Zero, new(46), tint, end, 20, .50f, 0, .35f);
        Puff(cross, center, -Vector2.UnitY * .68f, new(profile is 16 or 20 ? 39 : 22), start, end, 28, 1, 0, .18f);
        void Layer(string sprite, float size, float aspect = 1, float rotation = 0) =>
            Puff(sprite, center, Vector2.Zero, new(size, size * aspect), tint, end, 24, .78f, rotation, .6f);
        switch (profile)
        {
            case 1 or 3: Layer("star_06", 45); Layer("star_18", 29); break;
            case 4 or 8: Layer("smoke_36", 48); Layer("water_18", 43, .42f, -1.4f); break;
            case 5: Layer("trail_04", 67, .36f, -MathHelper.PiOver2); break;
            case 6 or 7: Layer("star_18", 38); break;
            case 9:
                Layer("ray_40", 49);
                for (int i = -2; i <= 2; i++)
                    Puff("star_02", center + new Vector2(i * 7, -22), Vector2.UnitY * 2, new(3, 19), Color.White, tint);
                break;
            case 13: Layer("qilang_01", 58, .45f); Layer("flow_07", 45, .55f); break;
            case 14 or 15 or 16: MedicLightningVfx.Contact(center, profile); break;
            case 18: Layer("trail_116", 44, .55f, .3f); break;
            case 19:
                Layer("smoke_37", 50);
                for (int i = 0; i < 4; i++)
                    Puff("trail_61", center, (i * MathHelper.PiOver2).ToRotationVector2() * 1.6f, new(25, 9),
                        Color.White, tint, 18, .75f, i * MathHelper.PiOver2);
                break;
            case 20:
                Layer("char_agoat2_02", 32);
                Puff("flow_48", center, Vector2.Zero, new(46), tint, end, 26, .86f, 0, .7f, .04f);
                Puff("star_56_1", center, Vector2.Zero, new(54), tint, end, 26, .8f, 0, .75f, .05f);
                break;
            case 21:
                for (int i = -1; i <= 1; i++)
                {
                    Puff("blood_04", center, new(i, -.9f), new(15), tint, Color.DarkRed);
                    Puff("trail_09", center, new(i * .8f, -.7f), new(19, 7), tint, Color.DarkRed,
                        15, .7f, new Vector2(-i, .9f).ToRotation());
                }
                break;
            case 23: Layer("star_69", 40); break;
        }
        Sparks(center, profile, 6 + Math.Min(12, cleansed * 3));
    }

    internal static void Dissolve(Vector2 center, Vector2 velocity, int profile, bool field)
    {
        if (!Visible(center)) return;
        Color tint = Tint(profile);
        // A miss and a real treatment share OnKill. Only Treatment may show a cross.
        for (int i = 0; i < (field ? 6 : 3); i++)
            Puff("star_02", center, velocity * .08f + (i * 2.1f).ToRotationVector2(),
                new(8), Color.White, tint, 13, .64f, 0, -.6f);
    }

    internal static void Rejuvenation(Player player, int profile, int layers)
    {
        if (!Visible(player.Center)) return;
        int count = Math.Clamp((layers + 3) / 4, 1, 5);
        for (int i = 0; i < count; i++)
        {
            float angle = player.miscCounter * .045f + i * MathHelper.TwoPi / count;
            Vector2 at = player.Center + new Vector2(MathF.Cos(angle) * 20, MathF.Sin(angle) * 9 - 4);
            Puff(profile == 15 ? "star_23" : "star_56", at, -Vector2.UnitY * .4f,
                new(10), Tint(profile), Color.White, 22, .72f, angle);
        }
    }

    internal static void SkillAmbient(Player owner, int id, int tick)
    {
        if (id is 2 or 5 || tick % 6 != 0 || !Visible(owner.Center)) return;
        Vector2 at = owner.MountedCenter + new Vector2(MathF.Sin(tick * .17f) * 14, 12 * owner.gravDir);
        Color tint = Tint(id);
        string image = id switch
        {
            0 or 1 or 3 or 10 or 11 or 12 or 13 or 22 => "fire_01",
            14 => "star_56", 15 => "star_23", 16 => "trail_133",
            18 => "flipbook_98", 20 => "char_agoat2_02", 23 => "star_34", _ => "star_02"
        };
        if (image == "fire_01") tint = new Color(60, 255, 89);
        Puff(image, at, -Vector2.UnitY * owner.gravDir * 1.6f, new(15, 20), tint, Color.White,
            28, .65f, owner.gravDir < 0 ? MathHelper.Pi : 0, -.35f);
    }

    internal static void FieldAmbient(MedicHealingField field) => MedicFieldVfx.Ambient(field);
    internal static void DrawField(MedicHealingField field) => MedicFieldVfx.Draw(field);
}
