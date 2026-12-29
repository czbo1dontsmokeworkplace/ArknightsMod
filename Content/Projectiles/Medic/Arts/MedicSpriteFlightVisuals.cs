using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static ArknightsMod.Content.Projectiles.Medic.Arts.MedicArtsVfx;

namespace ArknightsMod.Content.Projectiles.Medic.Arts;

internal static class MedicSpriteFlightVisuals
{
    // Life is in real ticks. Draw slices of the source image along the actual oldPos history,
    // including ricochets and homing turns. Each strand has its own material and fade.
    private readonly record struct Strand(string Name, float Life, float Width, Color Head, Color Tail,
        float Offset = 0, int Row = 0);

    private static readonly Strand[] Bandage = [new("trail_36", 6, 6, Color.White, Color.White)];
    private static readonly Strand[] Vial = [
        new("trail_09", 15, 16, new(125,255,0), new(0,141,13)),
        new("trail_01", 12, 10, new(178,255,105), new(82,214,94))];
    private static readonly Strand[] Tuye = [
        new("trail_34", 15, 18, new(0,122,208), new(0,55,184)),
        new("thorns_01", 9, 14, new(38,135,216), new(0,44,255)),
        new("water_18", 4.2f, 14, new(125,224,255), new(15,56,255))];
    private static readonly Strand[] Water = [
        new("trail_67", 18, 19, new(129,182,255), new(9,31,255)),
        new("flow_11", 12, 10, new(116,192,255), new(8,163,255), 2)];
    private static readonly Strand[] Lumen = [
        new("trail_67", 18, 19, new(51,196,255), new(9,31,255), 3),
        new("trail_67", 18, 14, new(51,196,255), new(9,31,255), -3),
        new("trail_74", 12, 10, new(166,236,255), new(9,31,255))];
    private static readonly Strand[] Papyrus = [
        new("trail_34_C", 19.8f, 17, new(165,101,66), new(109,60,15), -3),
        new("trail_24", 22.8f, 12, new(165,101,66), new(93,116,82), 3),
        new("enemy_blkswb_flow_01", 18, 14, new(255,114,38), new(116,156,124)),
        new("trail_113_1", 15.6f, 22, new(180,107,67), new(126,214,83), -1)];
    private static readonly Strand[] Paprika = [
        new("trail_107", 9.6f, 17, new(255,128,128), new(39,210,255)),
        new("trail_147", 18, 18, new(124,199,180), new(35,108,144), -4),
        new("trail_123", 12, 22, new(197,140,140), new(176,101,101), 4),
        new("trail_65", 15, 11, new(197,140,140), new(176,101,101), 2)];
    private static readonly Strand[] Mon3tr = [
        new("M3_09", 12, 13, Color.White, Color.White, 0, 1),
        new("M3_09", 15, 16, Color.White, new(142,223,65)),
        new("trail_113_2", 18, 23, new(255,248,191), new(255,246,124))];
    private static readonly Strand[] Chestnut = [
        new("trail_34", 16.2f, 17, new(122,124,0), new(90,122,0)),
        new("trail_122", 12, 14, Color.White, new(252,255,154))];
    private static readonly Strand[] Honeyberry = [
        new("trail_92", 12, 15, new(244,255,64), new(0,255,33)),
        new("trail_133", 7.8f, 12, Color.White, Color.White)];
    private static readonly Strand[] Mulberry = [
        new("trail_92", 12, 18, new(177,182,255), new(90,91,255)),
        new("trail_130", 7.8f, 14, Color.White, new(169,218,255))];
    private static readonly Strand[] Eyjafjalla = [
        new("trail_61", 15, 17, new(120,216,255), new(246,126,208), -2),
        new("char_agoat2_04_clamp", 21, 14, Color.White, new(255,111,203)),
        new("trail_61", 18, 28, new(143,239,253), new(255,118,183), 2)];

    private static ReadOnlySpan<Strand> Trails(int id) => id switch
    {
        0 => Bandage, 1 or 3 => Vial, 4 => Tuye, 6 or 7 => Water, 9 => Lumen,
        14 => Papyrus, 15 => Paprika, 16 => Mon3tr, 17 => Chestnut,
        18 => Honeyberry, 19 => Mulberry, 20 => Eyjafjalla, _ => []
    };

    private static void DrawStrand(Projectile q, in Strand strand, float fade)
    {
        Texture2D tex = Texture(strand.Name);
        Rectangle source = strand.Name switch
        {
            "M3_09" => new(10, strand.Row == 0 ? 87 : 343, 410, 77),
            "char_agoat2_04_clamp" => new(0, 64, 256, 64),
            "trail_113_2" => new(0, 26, 128, 77),
            "trail_61" => new(0, 87, 256, 77),
            "thorns_01" => new(0, 105, 256, 108),
            _ => tex.Bounds
        };
        int samples = Math.Min(q.oldPos.Length, (int)MathF.Ceiling(strand.Life * q.MaxUpdates));
        Vector2 previous = q.Center;
        float last = 0;
        for (int i = 0; i < samples; i++)
        {
            if (q.oldPos[i] == Vector2.Zero) break;
            Vector2 next = q.oldPos[i] + q.Size * .5f;
            Vector2 delta = next - previous;
            float length = delta.Length();
            if (!float.IsFinite(length) || length > 96) break;
            if (length < .1f) continue;
            float t = (i + 1f) / samples;
            int u = (int)(last * source.Width);
            int width = Math.Max(1, (int)(t * source.Width) - u);
            Rectangle slice = new(source.X + u, source.Y, width, source.Height);
            float mid = (last + t) * .5f;
            Vector2 normal = new Vector2(-delta.Y, delta.X) / length;
            Vector2 center = (previous + next) * .5f + normal * (strand.Offset * MathF.Sin(mid * MathHelper.Pi));
            Vector2 scale = new((length + .8f) / width, strand.Width * (1 - mid * .65f) / slice.Height);
            Color color = Color.Lerp(strand.Head, strand.Tail, mid);
            // The dark M3 layer uses regular alpha. Black-backed light textures use additive RGB.
            Color light = strand.Row == 1 ? color * (fade * (1 - mid))
                : Light(color, .86f * fade * (1 - mid * mid));
            Main.EntitySpriteDraw(tex, center - Main.screenPosition, slice, light, delta.ToRotation(),
                slice.Size() * .5f, scale, SpriteEffects.None);
            previous = next;
            last = t;
        }
    }

    internal static void Draw(MedicArt art)
    {
        if (Main.dedServ) return;
        Projectile q = art.Projectile;
        int id = art.ProfileId, age = (int)art.Age;
        float fade = Math.Min(MathHelper.Clamp(art.Age / 6, 0, 1), MathHelper.Clamp(q.timeLeft / 24f, 0, 1));
        foreach (var strand in Trails(id)) DrawStrand(q, strand, fade);
        Color tint = Tint(id);
        Sprite("star_02", q.Center, new(29), tint, fade * (.28f + .35f * art.Armed));
        if (id is 0 or 1 or 3)
        {
            string item = id == 0 ? "bengdai_01" : id == 1 ? "moyao" : "hemo_01";
            Sprite(item, q.Center, new(id == 0 ? 26 : 32), Color.White, fade, art.Age * .22f, solid: true);
            return;
        }
        if (id == 9)
        {
            Sprite("lumen_01", q.Center, new(39, 19), Color.White, fade, q.rotation + MathHelper.Pi, solid: true);
            return;
        }
        // Where the original heal is instant, carry the cast texture on the mod's catchable art.
        (string image, float w, float h) = id switch
        {
            4 => ("water_27", 29, 27), 5 => ("star_36", 40, 29), 6 => ("water_06", 34, 34),
            7 => ("water_02", 37, 32), 8 => ("water_18", 40, 19), 14 => ("ray_57", 28, 28),
            15 => ("star_04", 32, 32), 16 => ("trail_133", 32, 25), 17 => ("star_42", 36, 36),
            18 => ("flipbook_98", 30, 30), 19 => ("trail_130", 39, 25), 20 => ("star_169", 28, 28),
            21 => ("blood_04", 27, 27), 22 => ("star_09", 34, 34), 23 => ("trail_24", 41, 19),
            _ => ("star_02", 24, 24)
        };
        Sprite(image, q.Center, new(w, h), id is 16 or 18 or 20 ? Color.White : Color.Lerp(tint, Color.White, .32f),
            fade, id is 8 or 16 or 19 or 23 ? q.rotation + MathHelper.Pi : 0, age);
    }

    internal static void Flight(MedicArt art, Vector2 previous)
    {
        Projectile q = art.Projectile;
        if (!Visible(q.Center)) return;
        int id = art.ProfileId;
        Color tint = Tint(id);
        if (!Main.gameMenu) Lighting.AddLight(q.Center, tint.ToVector3() * .34f);
        if (id == 0 || (int)art.Age % 3 != 0) return;
        if (id == 21)
            Puff("trail_09", previous, -q.velocity * .04f, new(21, 8), tint, Color.DarkRed, 12, .75f, q.rotation + MathHelper.Pi);
        string name = id switch
        {
            1 or 3 => "star_12", 4 => "water_27", 5 => "trail_15",
            6 or 7 => "water_01", 8 => "water_18", 9 => "lumen_02", 14 => "star_56",
            15 or 19 => "star_23", 16 => "star_01", 17 => "star_24", 18 => "flipbook_98",
            20 => "char_agoat2_02", 21 => "blood_04", 22 => "star_01", 23 => "star_34",
            _ => "star_02"
        };
        Vector2 side = new Vector2(-q.velocity.Y, q.velocity.X).SafeNormalize(Vector2.UnitX);
        float drift = MathF.Sin(art.Age * .71f);
        Puff(name, Vector2.Lerp(previous, q.Center, .5f) + side * (drift * 6),
            -q.velocity * .06f + side * drift * .33f, id is 5 or 8 ? new(21, 8) : new(13),
            Color.White, tint, 18, .82f, q.rotation, -.4f);
    }
}
