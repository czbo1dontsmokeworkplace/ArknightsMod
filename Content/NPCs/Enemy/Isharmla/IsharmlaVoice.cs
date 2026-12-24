using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaVisuals
{
    private static Texture2D voiceCrest;

    internal static float VoiceWaveBend(float cross)
        => .52f * (1 - cross * cross) - .25f;

    internal static Texture2D VanillaShotArt(int id)
    {
        if (!TextureAssets.Projectile[id].IsLoaded) Main.instance.LoadProjectile(id);
        return TextureAssets.Projectile[id].Value;
    }

    private static Texture2D MakeVoiceWave()
    {
        // The right half of Empress of Light's Everlasting Rainbow sprite is
        // its native soft streak. Map that streak to the bow of the sound wave.
        Texture2D rainbow = VanillaShotArt(ProjectileID.HallowBossLastingRainbow);
        int w = rainbow.Width / 2, h = rainbow.Height;
        Color[] native = new Color[w * h];
        rainbow.GetData(0, new Rectangle(w, 0, w, h), native, 0, native.Length);
        int[] ridges = new int[h];
        float[] peaks = new float[h];
        for (int row = 0; row < h; row++)
        {
            ridges[row] = w / 2;
            for (int col = 0; col < w; col++)
            {
                Color c = native[row * w + col];
                // The vanilla rainbow glow can have nonzero premultiplied RGB with
                // zero alpha so SpriteBatch draws it additively. Use its actual light.
                float value = c.R / 255f;
                if (value > peaks[row]) { peaks[row] = value; ridges[row] = col; }
            }
        }
        const int resolution = 96;
        Color[] texels = new Color[resolution * resolution];
        Vector3 ice = ShotIce.ToVector3(), cool = new Color(164, 175, 255).ToVector3(), ink = ShotInk.ToVector3();
        for (int j = 0; j < resolution; j++)
        for (int i = 0; i < resolution; i++)
        {
            float x = i / (resolution - 1f) * 2 - 1, y = j / (resolution - 1f) * 2 - 1;
            float offset = x - VoiceWaveBend(y / .84f);
            int sy = (int)((.54f + Math.Abs(y) * .35f) * (h - 1)); // Native strip begins below the frame's transparent padding.
            float fx = ridges[sy] + offset * w * 2.25f;
            float taper = 1 - IsharmlaRules.Smooth((Math.Abs(y) - .64f) / .26f);
            float nativeLight = 0;
            if (fx >= 0 && fx <= w - 1)
            {
                int sx = (int)fx;
                float blend = fx - sx;
                Color left = native[sy * w + sx], right = native[sy * w + Math.Min(sx + 1, w - 1)];
                nativeLight = MathHelper.Lerp(left.R, right.R, blend)
                    / (255f * Math.Max(.011f, peaks[sy]));
            }
            float shell = (1 - IsharmlaRules.Smooth((Math.Abs(offset) - .05f) / .17f)) * taper;
            float light = Math.Clamp(nativeLight * 1.39f, 0, 1) * taper;
            float dark = shell * .90f * (1 - light);
            Vector3 rgb = Vector3.Lerp(cool, ice, Math.Clamp(nativeLight * 1.45f, 0, 1)) * light + ink * dark;
            texels[j * resolution + i] = new Color(new Vector4(rgb, light + dark));
        }
        var material = new Texture2D(Main.instance.GraphicsDevice, resolution, resolution);
        material.SetData(texels);
        return material;
    }

    internal static void DrawVoiceWave(Vector2 at, Vector2 size, float angle, Color tint, float opacity)
    {
        if (opacity <= .012f) return;
        Texture2D material = voiceCrest ??= MakeVoiceWave();
        Main.spriteBatch.Draw(material, at - Main.screenPosition, null, tint * opacity, angle,
            material.Size() * .5f, size / material.Size(), SpriteEffects.None, 0);
    }
    private static void ReleaseVoiceMaterials()
    {
        voiceCrest?.Dispose();
        voiceCrest = null;
    }
}

public sealed partial class IsharmlaHazard
{
    internal const int VoiceCurtainStyle = 91;
    internal static bool VoiceShot(TideShot kind) => kind is TideShot.Canticle or TideShot.Note
        or TideShot.CharmNote or TideShot.EchoSinger or TideShot.ChorusWave;
    private const float ChorusDepth = 43f;
    // Only the two waves displaced by a breaching leviathan are full-sized
    // crests. The smaller traveling waves use the supplied bone fish.
    internal const float BreachWaveWidth = 240f;
    private bool BoneFish => Kind == TideShot.ChorusWave && Width < BreachWaveWidth;

    private bool ChorusCollision(Rectangle box)
    {
        Vector2 axis = Direction.SafeNormalize(Vector2.UnitX), cross = new(-axis.Y, axis.X);
        Vector2 off = box.Center.ToVector2() - Projectile.Center;
        float centerCross = Vector2.Dot(off, cross), centerAlong = Vector2.Dot(off, axis);
        float reachCross = (Math.Abs(cross.X) * box.Width + Math.Abs(cross.Y) * box.Height) * .5f;
        float reachAlong = (Math.Abs(axis.X) * box.Width + Math.Abs(axis.Y) * box.Height) * .5f;
        if (BoneFish)
            return Math.Abs(centerCross) <= 12f + reachCross && Math.Abs(centerAlong) <= 15f + reachAlong;
        float half = Width * .41f;
        if (Math.Abs(centerCross) > half + reachCross) return false;
        float lo = MathHelper.Clamp((centerCross - reachCross) / half, -1, 1);
        float hi = MathHelper.Clamp((centerCross + reachCross) / half, -1, 1);
        float loBend = IsharmlaVisuals.VoiceWaveBend(lo) * (ChorusDepth * .5f);
        float hiBend = IsharmlaVisuals.VoiceWaveBend(hi) * (ChorusDepth * .5f);
        float deepest = Math.Min(loBend, hiBend);
        float forward = lo <= 0 && hi >= 0 ? IsharmlaVisuals.VoiceWaveBend(0) * (ChorusDepth * .5f) : Math.Max(loBend, hiBend);
        return centerAlong + reachAlong >= deepest - 5 && centerAlong - reachAlong <= forward + 5;
    }

    private void DrawVoice(float fade, float warning)
    {
        int live = Age - Delay;
        Vector2 axis = Direction.SafeNormalize(Vector2.UnitX);
        bool wave = Kind == TideShot.ChorusWave;
        float pulse = .5f + .5f * MathF.Sin(Age * .13f + Projectile.identity * .97f);
        float scale = live < 0 ? MathHelper.Lerp(.72f, .98f, warning) : 1;
        Color hue = Armed ? new Color(239, 221, 255) : new Color(185, 185, 255);
        Vector2 size = wave ? new Vector2(ChorusDepth, Width) : Kind == TideShot.EchoSinger ? new Vector2(52, 60) : new Vector2(30, 34);
        float angle = wave ? axis.ToRotation() : MathF.Sin(Age * .045f) * .11f;
        if (BoneFish)
        {
            Texture2D bone = IsharmlaVisuals.Art("BoneSeaDrifter");
            Vector2 at = Projectile.Center - Main.screenPosition, origin = bone.Size() * .5f;
            Vector2 extent = new Vector2(41, 35) / bone.Size() * scale;
            angle += MathF.Sin(Age * .24f) * .065f;
            IsharmlaVisuals.Orb(Projectile.Center, new Vector2(28, 25), IsharmlaVisuals.ShotBlue * (fade * .58f));
            Main.spriteBatch.Draw(bone, at, null, Color.White * fade, angle, origin, extent,
                SpriteEffects.FlipHorizontally, 0);
            return;
        }
        if (wave)
        {
            if (live >= 0)
                IsharmlaVisuals.DrawVoiceWave(Projectile.Center - axis * 17, new Vector2(size.X * .78f, size.Y * .91f),
                    angle, new Color(158, 162, 255), fade * (.20f + .12f * pulse));
            IsharmlaVisuals.DrawVoiceWave(Projectile.Center, size * scale, angle, hue, fade);
            if (live < 0) return;
            Texture2D crestSpark = IsharmlaVisuals.VanillaShotArt(ProjectileID.HallowBossRainbowStreak);
            Vector2 peak = Projectile.Center + axis * (IsharmlaVisuals.VoiceWaveBend(0) * ChorusDepth * .5f);
            Main.spriteBatch.Draw(crestSpark, peak - Main.screenPosition, null,
                IsharmlaVisuals.ShotIce * (fade * (.48f + .10f * pulse)), angle, crestSpark.Size() * .5f,
                new Vector2(23, 25) / crestSpark.Size(), SpriteEffects.None, 0);
            return;
        }

        Texture2D fish = IsharmlaVisuals.Art("TideRay");
        Vector2 screen = Projectile.Center - Main.screenPosition;
        Vector2 scaled = new Vector2(1.42f, .96f) * (scale * (Kind == TideShot.EchoSinger ? .83f : .49f));
        angle = axis.ToRotation() + .08f * MathF.Sin(Age * .31f);
        IsharmlaVisuals.Orb(Projectile.Center, new Vector2(23 + 6 * pulse), IsharmlaVisuals.ShotBlue * (.54f * fade));
        for (int i = 4; i > 0; i--)
            Main.spriteBatch.Draw(fish, screen - axis * (6 * i), null, IsharmlaVisuals.ShotIce * (fade * (.32f - .06f * i)),
                angle, fish.Size() * .5f, scaled * (1 - i * .12f), SpriteEffects.None, 0);
        IsharmlaVisuals.DrawShotRim(fish, fish.Bounds, screen, fish.Size() * .5f, angle, scaled, fade * .88f);
        Main.spriteBatch.Draw(fish, screen, null, new Color(181, 242, 255) * fade, angle,
            fish.Size() * .5f, scaled, SpriteEffects.None, 0);
    }
}