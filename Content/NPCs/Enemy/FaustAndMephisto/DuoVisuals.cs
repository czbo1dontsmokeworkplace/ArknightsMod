using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;

internal static class DuoVisuals
{
    internal const string FaustSheet = "ArknightsMod/Content/NPCs/Friendly/Wisadel";
    internal const string MephistoSheet = "ArknightsMod/Content/NPCs/Friendly/Kaltsit";
    internal const string Arrow = "ArknightsMod/Content/Projectiles/Sniper/KroosAlter/KroosAlterCrossbow_Arrow";
    internal const string ArrowGlow = "ArknightsMod/Content/Projectiles/Sniper/KroosAlter/KroosAlterCrossbow_ArrowGlow";
    internal const string Bow = "ArknightsMod/Content/Items/Weapons/Sniper/Adnachiel/AdnachielCrossbow";
    internal const string Censer = "ArknightsMod/Content/Items/Material/OriginiumShard";
    private const string Sentry = "ArknightsMod/Content/Projectiles/Sniper/Pozemka/PozemkaCrossbow_Sentry";
    private const string Fog = "ArknightsMod/Assets/GrayScaleTexture/Smoke2";
    private const string Glow = "ArknightsMod/Content/Textures/OperatorVfx/StarCore";
    private const string Trail = "ArknightsMod/Content/Projectiles/Sniper/Schwarz/TrailShard";
    private static readonly Color Orchid = new(206, 113, 251);
    private static readonly Color Clay = new(226, 143, 102);
    private static readonly Color Ash = new(207, 221, 177);

    internal static Color ShotColor(bool strong) => strong ? Orchid : Clay;
    private static Texture2D Art(string path) => ModContent.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad).Value;
    private static void Sprite(SpriteBatch batch, Texture2D art, Vector2 position, Color color, Vector2 scale, float rotation = 0)
        => batch.Draw(art, position, null, color, rotation, art.Size() * .5f, scale, SpriteEffects.None, 0);

    internal static void Frame(NPC npc, int frameHeight, bool winding, bool recovery = false)
    {
        // Both temporary town strips reserve 19/21 as copies of their idle art.
        int row = winding ? 16 : recovery ? 14 : Math.Abs(npc.velocity.X) > .2f
            ? 2 + (int)(npc.frameCounter++ / 5) % 12 : (int)(npc.frameCounter++ / 24) % 2;
        npc.frame.Y = row * frameHeight;
    }

    internal static void Boss(SpriteBatch batch, NPC npc, Vector2 screen, Color color,
        bool faust, float opacity, float brace, Vector2 heading, bool strong = false)
    {
        Texture2D body = TextureAssets.Npc[npc.type].Value;
        int height = body.Height / 22;
        int row = Math.Clamp(npc.frame.Y / Math.Max(1, height), 0, 21);
        Rectangle frame = new(0, row * height, body.Width, height);
        var flip = npc.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Vector2 p = npc.Bottom - screen + new Vector2(0, 4);
        Color shade = faust ? new(132, 156, 155) : new(231, 232, 208);
        if (brace > 0)
            GlowAt(batch, npc.Center - screen, faust ? ShotColor(strong) : Ash, .52f * opacity, 27 + brace * 14);
        batch.Draw(body, p, frame, Color.Lerp(color, shade, .44f) * opacity, 0,
            new Vector2(frame.Width * .5f, frame.Height), faust ? 1.08f : 1.12f, flip, 0f);

        Vector2 hand = npc.Center - screen + new Vector2(npc.direction * 12, faust ? -5 : -2);
        if (faust)
        {
            Texture2D bow = Art(Bow);
            float rotation = heading.ToRotation() + (heading.X < 0 ? MathHelper.Pi : 0);
            batch.Draw(bow, hand + heading * 9, null, Color.Lerp(color, Color.SlateGray, .25f) * opacity,
                rotation, bow.Size() * .5f, .86f, flip, 0);
        }
        else
        {
            hand.Y -= 10 * brace;
            Sprite(batch, Art(Censer), hand, new Color(173, 182, 146) * opacity, new Vector2(.68f), brace * .4f * npc.direction);
            if (brace > 0) GlowAt(batch, hand, Ash, .70f * brace * opacity, 18);
        }
    }

    internal static void Support(SpriteBatch batch, NPC npc, Vector2 screen, Color light, Color tint, bool winding)
    {
        bool ballista = npc.ModNPC is ReunionBallista;
        int phase = (int)npc.ai[2];
        string asset = npc.ModNPC switch
        {
            ReunionBallista => Sentry,
            ReunionCaster => "ArknightsMod/Content/NPCs/Enemy/ThroughChapter4/Caster",
            ReunionHost => "ArknightsMod/Content/NPCs/Enemy/TillChapter7/InsaneZombieL",
            _ => "ArknightsMod/Content/NPCs/Enemy/ThroughChapter4/Soldier"
        };
        int count = ballista ? 4 : npc.ModNPC is ReunionCaster ? 26 : npc.ModNPC is ReunionHost ? 30 : 28;
        Texture2D body = Art(asset);
        int height = body.Height / count;
        int row = ballista ? (winding ? 2 : 0) : winding ? Math.Min(21, count - 1) : Math.Abs(npc.velocity.X) > .25f ? 1 + phase / 7 % 11 : 0;
        Rectangle frame = new(0, height * row, body.Width, height);
        var flip = npc.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        var p = npc.Bottom - screen + new Vector2(0, 2);
        batch.Draw(body, p, frame, Color.Lerp(light, tint, .5f), 0f, new Vector2(frame.Width * .5f, frame.Height),
            ballista ? .83f : npc.ModNPC is ReunionCrusher ? 1.28f : 1.06f, flip, 0);
        if (winding)
            GlowAt(batch, npc.Center - screen - new Vector2(0, 11), tint, .65f, ballista ? 26 : 22);
        if (npc.ai[3] > 0)
            Sprite(batch, Art(Fog), npc.Center - screen, Ash * .37f,
                new Vector2(.57f, .4f), phase * .012f);
    }

    internal static void GlowAt(SpriteBatch batch, Vector2 p, Color color, float opacity, float size)
    {
        Texture2D glow = Art(Glow);
        Vector2 scale = new(size / glow.Width);
        Sprite(batch, glow, p, new Color(36, 24, 44) * (.65f * opacity), scale * 1.25f);
        Sprite(batch, glow, p, color * opacity, scale);
        Sprite(batch, glow, p, Color.Lerp(color, Color.White, .55f) * opacity, scale * .37f);
    }

    internal static void AimCue(SpriteBatch b, Vector2 focus, Vector2 heading, float power, bool strong)
    {
        Color color = ShotColor(strong);
        Texture2D shard = Art(Trail);
        // A compact group of actual tapered texture marks near the threatened
        // area. Gaps keep player/ground sprites readable and show direction.
        for (int i = 0; i < 5; i++)
        {
            float scale = MathHelper.Lerp(.16f, .38f, i / 4f);
            Vector2 p = focus + heading * (-156 + 46 * i);
            Sprite(b, shard, p, new Color(34, 23, 44) * power, new Vector2(.85f, scale * 1.19f), heading.ToRotation() - MathHelper.PiOver2);
            Sprite(b, shard, p, color * (.80f * power), new Vector2(.49f, scale), heading.ToRotation() - MathHelper.PiOver2);
        }
        GlowAt(b, focus - heading * 4, color, power * .48f, strong ? 24 : 18);
    }

    internal static void Drift(SpriteBatch b, Projectile p, Color color, bool powder, Vector2[] history, int count)
    {
        Vector2 screen = Main.screenPosition;
        Vector2 heading = p.velocity.SafeNormalize(Vector2.UnitX);
        float rotation = heading.ToRotation() + MathHelper.PiOver2;
        Texture2D streak = Art(powder ? Fog : Trail);
        Vector2 last = p.Center;
        for (int i = 0; i < count; i++)
        {
            Vector2 v = history[i] - last; float distance = v.Length();
            if (distance < 1f || distance > 108f) break;
            float fade = 1f - (i + 1f) / (count + 1f);
            Color tint = Color.Lerp(color, new Color(86, 66, 120), 1f - fade);
            Vector2 scale = powder
                ? new Vector2(.26f, .22f) * (.8f + fade * .3f)
                : new Vector2(.35f + .72f * fade, (distance + 7f) / streak.Height);
            Sprite(b, streak, (last + history[i]) * .5f - screen, tint * (.56f * fade),
                scale, powder ? p.rotation + i * .19f : v.ToRotation() + MathHelper.PiOver2);
            last = history[i];
        }
        Vector2 at = p.Center - screen;
        if (powder)
        {
            Sprite(b, Art(Fog), at, new Color(49, 56, 74) * .81f, new Vector2(.56f, .49f), p.rotation);
            Sprite(b, Art(Fog), at, color * .88f, new Vector2(.43f, .39f), -p.rotation * .78f);
            GlowAt(b, at + heading * 3, color, .55f, 23f);
        }
        else
        {
            Sprite(b, Art(Arrow), at, Color.Lerp(Color.White, color, .22f), new Vector2(1.02f, 1.21f), rotation);
            Sprite(b, Art(ArrowGlow), at, color * .72f, new Vector2(.93f, 1.19f), rotation);
            GlowAt(b, at + heading * 8, color, .42f, 17);
        }
    }

    internal static void Smoke(Vector2 position, int count = 18)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < count; i++)
        {
            Vector2 travel = Main.rand.NextVector2Circular(2.2f, 1.6f) - Vector2.UnitY * .7f;
            Dust.NewDustPerfect(position + Main.rand.NextVector2Circular(16, 24),
                i % 4 == 0 ? DustID.GemAmethyst : DustID.Smoke, travel, 130, new Color(63, 49, 80), Main.rand.NextFloat(.75f, 1.28f)).noGravity = true;
        }
    }

    internal static void Puff(Vector2 position, Color color, int count = 8)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < count; i++)
            Dust.NewDustPerfect(position + Main.rand.NextVector2Circular(6, 5), i % 3 == 0 ? DustID.GemAmethyst : DustID.Cloud,
                Main.rand.NextVector2Circular(1.65f, 1.2f) - Vector2.UnitY * .42f, 120,
                Color.Lerp(color, Color.SlateGray, Main.rand.NextFloat(.45f)), Main.rand.NextFloat(.55f, .99f)).noGravity = true;
    }
}
