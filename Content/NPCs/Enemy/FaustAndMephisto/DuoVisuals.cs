using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;

internal static class DuoVisuals
{
    internal const string ArtRoot = "ArknightsMod/Content/NPCs/Enemy/FaustAndMephisto/Assets/";
    internal const string Arrow = ArtRoot + "faust_01";
    private static readonly Color Orchid = new(205, 104, 255);
    private static readonly Color Clay = new(255, 132, 85);
    private static readonly Color Ash = new(212, 242, 186);
    private static float Time => Main.GlobalTimeWrappedHourly;
    internal static Color ShotColor(bool strong) => strong ? Orchid : Clay;
    private static Texture2D Art(string path) =>
        EffectAlphaMasks.ForAlphaBlend(ModContent.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad).Value);

    // Sizes are in world pixels, including the padding in the original effect atlas.
    internal static void Stamp(SpriteBatch batch, string asset, Vector2 p, Color tint, float w, float h, float angle = 0)
    {
        Texture2D tex = Art(ArtRoot + asset);
        batch.Draw(tex, p, null, tint, angle, tex.Size() * .5f, new Vector2(w, h) / tex.Size(), SpriteEffects.None, 0);
    }

    internal static void GlowAt(SpriteBatch batch, Vector2 p, Color color, float opacity, float size)
    {
        color.A = 0;
        Stamp(batch, "star_02", p, color * opacity, size * 1.6f, size * 1.6f);
        Stamp(batch, "star_04", p, new Color(255, 246, 241, 0) * opacity, size, size, Time);
    }

    internal static void AimCue(SpriteBatch b, Vector2 focus, Vector2 heading, float power, bool strong)
    {
        Color color = ShotColor(strong);
        float angle = heading.ToRotation();
        for (int i = 0; i < 5; i++)
        {
            float size = 14 + i * 3;
            Vector2 p = focus - heading * (156 - 35 * i);
            Stamp(b, "trail_05", p, new Color(34, 23, 44) * power, size + 6, size + 6, angle);
            Stamp(b, "trail_05", p, color * power, size, size, angle);
        }
        float radius = strong ? 48 : 34;
        Stamp(b, "ray_01", focus, color * power, radius, radius);
        GlowAt(b, focus, color, power * .55f, 20);
    }

    internal static void Camouflage(SpriteBatch b, Vector2 p, float alpha)
    {
        Stamp(b, "object_04", p, new Color(98, 185, 197, 0) * (.17f * alpha), 56, 64, Time * .32f);
    }

    internal static void Charge(SpriteBatch b, Vector2 p, Vector2 dir, float power, bool strong)
    {
        Color color = ShotColor(strong);
        float angle = dir.ToRotation();
        if (strong)
        {
            Stamp(b, "trail_57", p, color * power, 48, 48, angle + Time * 6);
            Stamp(b, "trail_57", p, color * power, 48, 48, angle + Time * 6 + MathHelper.Pi);
        }
        Stamp(b, "trail_34", p + dir * 16, color * (.7f * power), 32, 20, angle);
        GlowAt(b, p, color, power, strong ? 43 : 30);
    }

    internal static void Cast(SpriteBatch b, Vector2 p, float power)
    {
        GlowAt(b, p, Ash, power, 37);
        for (int i = 0; i < 4; i++)
        {
            float a = Time * 3 + MathHelper.PiOver2 * i;
            Vector2 pos = p + a.ToRotationVector2() * (33 - 19 * power);
            Stamp(b, "yumao_01", pos, Color.White * power, 15, 15, a);
        }
    }

    internal static void Ballista(SpriteBatch b, NPC npc, Vector2 screen, Color light, Vector2 dir, bool winding)
    {
        Color tint = Color.Lerp(light, Color.White, .73f);
        Vector2 origin = npc.Bottom - screen + Vector2.UnitY * 2;
        var flip = npc.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        float tilt = Math.Clamp(MathF.Atan2(dir.Y, Math.Abs(dir.X)), -.55f, .55f) * npc.direction;
        float recoil = Math.Max(0, 1 - npc.ai[2] / 12f);
        Vector2 pivot = origin - Vector2.UnitY * 26;
        b.Draw(Art(ArtRoot + "Pedestal"), origin, null, tint, 0, new Vector2(96, 155), .395f, flip, 0);
        b.Draw(Art(ArtRoot + "Ballista"), pivot - dir * recoil * 5, null, tint, tilt, new Vector2(96, 89), .395f, flip, 0);
        Vector2 muzzle = pivot + dir * 21;
        if (winding) GlowAt(b, muzzle, Clay, .8f, 28);
        if (recoil > 0) Stamp(b, "trail_09", muzzle + dir * 8, Clay * recoil, 43, 34, dir.ToRotation());
    }

    internal static void Support(SpriteBatch batch, NPC npc, Vector2 screen, Color light, Color tint, bool winding)
    {
        int phase = (int)npc.ai[2];
        (string asset, int count) = npc.ModNPC switch
        {
            ReunionCaster => ("ArknightsMod/Content/NPCs/Enemy/ThroughChapter4/Caster", 26),
            ReunionHost => ("ArknightsMod/Content/NPCs/Enemy/TillChapter7/InsaneZombieL", 30),
            _ => ("ArknightsMod/Content/NPCs/Enemy/ThroughChapter4/Soldier", 28)
        };
        Texture2D body = ModContent.Request<Texture2D>(asset, AssetRequestMode.ImmediateLoad).Value;
        int height = body.Height / count;
        int row = winding ? 21 : Math.Abs(npc.velocity.X) > .25f ? 1 + phase / 7 % 11 : 0;
        Rectangle frame = new(0, height * row, body.Width, height);
        var flip = npc.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        var p = npc.Bottom - screen + new Vector2(0, 2);
        batch.Draw(body, p, frame, Color.Lerp(light, tint, .5f), 0f, new Vector2(frame.Width * .5f, frame.Height),
            npc.ModNPC is ReunionCrusher ? 1.28f : 1.06f, flip, 0);
        if (winding) GlowAt(batch, npc.Center - screen - new Vector2(0, 11), tint, .65f, 22);
        if (npc.ai[3] > 0)
        {
            Stamp(batch, "smoke_26", npc.Center - screen, Ash * .4f, 45, 52, phase * .012f);
            Stamp(batch, "star_10", npc.Top - screen - Vector2.UnitY * 6, Ash, 15, 15);
        }
    }

    internal static void Drift(SpriteBatch b, Projectile p, Color color, bool powder, Vector2[] history, int count)
    {
        Vector2 heading = p.velocity.SafeNormalize(Vector2.UnitX);
        float angle = heading.ToRotation();
        Vector2 last = p.Center;
        bool strong = !powder && p.ai[2] > 0;
        for (int i = 0; i < count; i++)
        {
            Vector2 v = history[i] - last;
            float length = v.Length();
            if (length < 1 || length > 108) break;
            float fade = 1 - i / (float)count;
            Vector2 mid = (last + history[i]) * .5f - Main.screenPosition;
            if (powder)
                Stamp(b, "smoke_26", mid, color * (.42f * fade), 21, 19, p.rotation + i * .28f);
            else
                Stamp(b, "trail_08", mid, color * (.91f * fade), length * 2.6f, (strong ? 154 : 93) * fade, v.ToRotation());
            last = history[i];
        }
        Vector2 at = p.Center - Main.screenPosition;
        if (powder)
        {
            Stamp(b, "smoke_26", at, new Color(48, 53, 71), 32, 32, p.rotation);
            Stamp(b, "smoke_26", at, color, 26, 26, -p.rotation);
            if (p.ModProjectile is MephistoMedicine)
                Stamp(b, "yumao_01", at, Color.White, 22, 22, angle - MathHelper.PiOver4);
            GlowAt(b, at, color, .6f, 19);
            return;
        }
        if (strong)
        {
            Texture2D fire = Art(ArtRoot + "fire_20");
            int frame = (180 - p.timeLeft) / 2 % 16;
            b.Draw(fire, at - heading * 17, fire.Frame(4, 4, frame % 4, frame / 4), Orchid, angle,
                fire.Size() / 8, .61f, SpriteEffects.None, 0);
            Stamp(b, "ray_06", at, Orchid * .75f, 19, 29, angle);
            Stamp(b, "faust_02", at, Orchid, 66, 55, angle + MathHelper.PiOver2);
        }
        if (p.ModProjectile is BallistaBolt)
            Stamp(b, "gongjian_02", at, Color.White, 24, 24, angle - MathHelper.PiOver4);
        else
            Stamp(b, "faust_01", at, Color.White, strong ? 49 : 40, strong ? 48 : 40, angle + MathHelper.PiOver2);
        GlowAt(b, at + heading * 13, color, .6f, strong ? 26 : 17);
    }

    internal static void Smoke(Vector2 position, int count = 18)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < count; i++)
            Dust.NewDustPerfect(position + Main.rand.NextVector2Circular(16, 24), DustID.Smoke,
                Main.rand.NextVector2Circular(2.2f, 1.6f), 130, new Color(63, 49, 80), 1.1f).noGravity = true;
    }

    internal static void Puff(Vector2 position, Color color, int count = 8)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < count; i++)
            Dust.NewDustPerfect(position + Main.rand.NextVector2Circular(6, 5), DustID.Cloud,
                Main.rand.NextVector2Circular(1.65f, 1.2f) - Vector2.UnitY * .42f, 120, color, .8f).noGravity = true;
    }
}
