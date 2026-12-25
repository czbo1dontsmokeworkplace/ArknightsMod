using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

// Submitted skzamy maps. Select the cells in the sprite batch so atlas edges
// never leak the other half of a guidepost or the raven's separate tail.
public sealed partial class FinaleArt : ModSystem
{
    private const string Path = "ArknightsMod/Content/NPCs/Enemy/FurnaceFinale/Textures/";
    private static Asset<Texture2D> crown, posts, flock, shards, splinters, breach, burst, spark, diamond, star;
    private static readonly Color Ink = new(8, 8, 16);
    private static readonly Color Silver = new(196, 202, 219);
    private static readonly Color Paper = new(255, 250, 242);
    private static readonly Color Ash = new(134, 153, 206);
    private static readonly Color Ember = new(255, 68, 47);
    private static readonly Color Amber = new(255, 184, 110);
    private static readonly Rectangle Bird = new(0, 0, 512, 407);
    private static float Time => Main.GlobalTimeWrappedHourly;

    public override void Load()
    {
        if (Main.dedServ) return;
        static Asset<Texture2D> Import(string path, bool fracture = false)
        {
            var asset = ModContent.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad);
            Main.QueueMainThreadAction(() => PrepareForAlphaBlend(asset.Value, fracture));
            return asset;
        }
        // The rig reads this exact asset from the content cache. No other actor uses it.
        Import("ArknightsMod/Assets/Advanced/FurnaceAmiya");
        crown = Import(Path + "Crown");
        posts = Import(Path + "Furnace01");
        flock = Import(Path + "Furnace02");
        shards = Import(Path + "Furnace03");
        splinters = Import(Path + "Furnace04");
        breach = Import(Path + "Furnace05", fracture: true);
        burst = Import(Path + "Furnace06");
        spark = Import(Path + "Furnace07");
        diamond = Import(Path + "ray_116");
        star = Import(Path + "star_244");
    }

    public override void Unload() =>
        crown = posts = flock = shards = splinters = breach = burst = spark = diamond = star = null;

    // The uploaded textures contain straight RGBA, including a white light in
    // front of the entire character. AlphaBlend needs premultiplied colours.
    // Prepare only this boss's private sheets, once on the graphics thread.
    private static void PrepareForAlphaBlend(Texture2D texture, bool fracture)
    {
        var pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);
        bool straight = Array.Exists(pixels, c => c.A is > 0 and < 255 &&
            Math.Max(c.R, Math.Max(c.G, c.B)) > c.A + 2);
        if (!straight && !fracture) return;
        Vector2 center = texture.Size() * .5f;
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            if (straight) c = Color.FromNonPremultiplied(c.R, c.G, c.B, c.A);
            if (fracture)
            {
                Vector2 pos = new(i % texture.Width + .5f, i / texture.Width + .5f);
                float r = ((pos - center) / center).Length();
                c *= MathHelper.SmoothStep(1, 0, (r - .62f) / .37f);
            }
            pixels[i] = c;
        }
        texture.SetData(pixels);
    }

    internal static void Splinters(Vector2 at, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Main.rand.NextVector2Unit();
            bool dark = i % 3 != 1;
            var dust = Dust.NewDustPerfect(at + dir * Main.rand.NextFloat(3, 18),
                dark ? DustID.Smoke : DustID.GemDiamond, dir * Main.rand.NextFloat(1.3f, 6f),
                dark ? 80 : 0, dark ? Ink : Paper, Main.rand.NextFloat(.75f, 1.5f));
            dust.noGravity = dust.noLight = true;
        }
    }

    internal static void Ignite(FinaleCast cast)
    {
        Vector2 at = cast.Projectile.Center;
        Stroke kind = cast.Kind;
        Vector2 axis = cast.Projectile.velocity;
        Vector2 closest = cast.Line ? Vector2.Lerp(cast.Start, cast.End, MathHelper.Clamp(
            Vector2.Dot(Main.LocalPlayer.Center - cast.Start, axis) / (cast.End - cast.Start).Length(), 0, 1)) : at;
        float force = kind switch { Stroke.Seal => 7.5f, Stroke.Column => 1.75f, Stroke.Echo => 3.2f, _ => 4.5f };
        Accent(closest, cast.Line ? new(-axis.Y, axis.X) : Vector2.UnitY, force);
        Splinters(at, kind == Stroke.Seal ? 30 : 9);
        if (kind == Stroke.Column) return;
        SoundEngine.PlaySound(SoundID.Item122 with { Volume = .38f, Pitch = -.47f, MaxInstances = 2 }, at);
    }

    private static void Sprite(Texture2D tex, Vector2 at, float angle, float size, Color tint,
        Rectangle? part = null, bool flip = false)
    {
        Vector2 origin = (part?.Size() ?? tex.Size()) * .5f;
        Main.EntitySpriteDraw(tex, at - Main.screenPosition, part, tint, angle, origin, size,
            flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
    }

    private static void Shard(Vector2 at, float angle, float scale, int index, float opacity)
    {
        // Six intact cells in the upper two rows of the fragmentation sheet.
        int i = index % 6;
        Sprite(shards.Value, at, angle, scale, Color.White * opacity,
            new Rectangle(i % 3 * 85, i / 3 * 85, 85, 85));
    }

    private static void Emblem(Vector2 at, float radius, float alpha)
    {
        if (alpha <= .01f) return;
        for (int i = 0; i < 4; i++)
        {
            float angle = i * MathHelper.PiOver2 + Time * .45f;
            CombatLight.Arc(at, 0, radius, radius, angle, 1.33f, 5, Silver, alpha, 9);
            Shard(at + angle.ToRotationVector2() * radius, angle, .17f, i, alpha);
        }
    }

    internal static void Aura(Vector2 center, float floor, bool phaseB, float opacity, float revive)
    {
        Vector2 below = new(center.X, floor - 3);
        for (int i = 0; i < 5; i++)
        {
            Vector2 width = new(82 - 10 * i, 0);
            StrokeLine(below - width, below + width, 3 + i * 2, Color.Black * (.12f * opacity));
        }
        float time = Time;
        Orbit(center, phaseB, opacity, time);
        CombatLight.Spot(below, 256, 27, 0, phaseB ? Ember : Ash, opacity * .42f);
        float radius = phaseB ? 115 : 88;
        CombatLight.Spot(center, 262, 272, 0, Silver, (.18f + .38f * revive) * opacity);
        for (int i = 0; i < (phaseB ? 19 : 11); i++)
        {
            float u = (i * .618f + time * (.23f + i % 4 * .04f)) % 1;
            float a = time * .54f + i * 2.41f;
            float x = MathF.Cos(a) * (radius + MathF.Sin(i + u * 5) * 16);
            Vector2 at = center + new Vector2(x, 108 - u * 226);
            float power = MathF.Sin(u * MathHelper.Pi) * opacity;
            Shard(at, a + u * 3, .08f + (i % 4) * .036f, i, power);
            if (i % 3 == 0) CombatLight.Glint(at, a, 12, Paper, power);
        }
        if (phaseB)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = time * .7f + i * MathHelper.TwoPi / 3;
                CombatLight.Arc(center + new Vector2(0, 82), 0, 92, 15, a, 1.48f, 5, Silver, .66f * opacity);
            }
        }
    }

    internal static void Beacon(NPC npc)
    {
        bool charged = npc.ai[3] > 0;
        Vector2 at = npc.Center;
        float power = charged ? 1 - npc.ai[3] / FurnaceAmiya.RelayTicks : 0;
        Rectangle panel = new(charged ? 44 : 295, 18, 202, 474);
        float pulse = .5f + .5f * MathF.Cos(Time * 3.4f + npc.ai[2] * 2);
        CombatLight.Spot(at, 159, 179, 0, charged ? Ember : Ash, .48f + .39f * power);
        CombatLight.Arc(at, 0, 44, 55, Time * 1.2f, 4.1f, 6, Silver, .45f + .18f * pulse);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 pad = at + new Vector2(side * (23 + power * 9), 5);
            Sprite(posts.Value, pad, side * .08f, .156f, Silver * .94f, panel, side < 0);
        }
        Sprite(posts.Value, at, 0, .21f, Color.White, panel);
        Sprite(crown.Value, at, 0, .215f, Color.White * (charged ? .92f : .6f));
        float health = Math.Clamp(npc.life / (float)npc.lifeMax, 0, 1);
        for (int i = 0; i < 3; i++)
        {
            Vector2 gem = at + new Vector2((i - 1) * 13, -61 + (i == 1 ? -5 : 0));
            Jewel(gem, MathHelper.PiOver2, i == 1 ? 7 : 5,
                health * 3 > i ? charged ? Ember : Silver : Ash, health * 3 > i ? 1f : .21f);
        }
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 edge = at + new Vector2(sign * 20, -31);
            StrokeLine(edge, edge + Vector2.UnitY * 58, charged ? 2.65f : 1.85f,
                charged ? Ember : Silver * (.45f + .26f * pulse));
        }
        float missing = (1 - health) * 46;
        StrokeLine(at - Vector2.UnitY * 21, at + Vector2.UnitY * (25 - missing), 2, Silver * .88f);
        CombatLight.Glint(at, 0, 24 + pulse * 15, charged ? Ember : Silver, .75f);
        if (!charged) return;
        Emblem(at, 65 - power * 26, .88f);
        Sprite(star.Value, at, power * 2, .51f + power * .35f, Silver);
        CombatLight.Glint(at, 0, 46 + 64 * power, Paper, .84f);
    }

    private static void StrokeLine(Vector2 from, Vector2 to, float width, Color color)
    {
        Vector2 delta = to - from;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, from - Main.screenPosition, new Rectangle(0, 0, 1, 1),
            color, delta.ToRotation(), new Vector2(0, .5f), new Vector2(delta.Length() + .5f, width), SpriteEffects.None);
    }
}
