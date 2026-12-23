using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Utilities;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Native, independently moving dust cells, with the fast/slow layers used by Calamity water impacts.
internal static class IsharmlaWaterDebris
{
    private enum Layer : byte { Mist, Spray, Foam, Spark, TrailDust, TrailFoam, Bubble }
    private const int Capacity = 780, WakeCapacity = 440;
    private const int TrailCapacity = 270, BodyReserve = 85;
    // The vanilla Bubble Machine uses Gore_411..430 (five sizes in four colors).
    private const int VanillaBubble = 412;
    private static int trailCount, shotTrailCount;
    private struct Mote
    {
        internal Vector2 At, Velocity;
        internal Layer Layer;
        internal Color Tint;
        internal float Gain;
        internal float Scale;
        internal int Age, Life, Frame;
        internal bool ShotTrail;
    }
    private static readonly List<Mote> motes = new(Capacity);
    private static readonly UnifiedRandom visual = new(0x5EA84);
    internal static int Count => motes.Count;
    internal static void Clear() { motes.Clear(); trailCount = shotTrailCount = 0; }
    private static readonly Color Water = new(129, 208, 251), Dark = new(76, 146, 217), Foam = new(218, 242, 255);

    private static void Emit(Layer layer, Vector2 point, Vector2 v, float scale, int life, Color color, bool wake = false)
    {
        if (Main.dedServ || motes.Count >= (wake ? WakeCapacity : Capacity) ||
            !float.IsFinite(point.X + point.Y + v.X + v.Y)) return;
        motes.Add(new Mote { Layer = layer, At = point, Velocity = v, Scale = scale, Life = life, Tint = color, Frame = visual.Next(3) });
    }
    internal static void Burst(Vector2 center, int count)
    {
        if (Main.dedServ) return;
        count = Math.Clamp(count, 4, 54);
        float size = .77f + count / 100f;
        for (int i = 0; i < count; i++)
        {
            float angle = visual.NextFloat(MathHelper.TwoPi);
            Vector2 v = angle.ToRotationVector2() * visual.NextFloat(3.6f, 10.8f) * size - Vector2.UnitY;
            Vector2 point = center + visual.NextVector2Circular(12, 9) * size;
            Emit(Layer.Spray, point, v, visual.NextFloat(.53f, 1.04f) * size, visual.Next(17, 31), i % 3 == 0 ? Dark : Water);
            if (i % 2 == 0) Emit(Layer.Foam, point, v * visual.NextFloat(.26f, .46f), visual.NextFloat(.66f, 1.22f), visual.Next(14, 24), Foam);
            if (i % 4 == 0) Emit(Layer.Mist, point, v * .21f, visual.NextFloat(.74f, 1.34f), visual.Next(21, 34), Water * .44f);
            if (i % 5 == 0) Emit(Layer.Spark, point, v * .65f, visual.NextFloat(.43f, .81f), visual.Next(7, 13), Foam);
        }
    }
    internal static void Splash(Vector2 point, bool entering, float power)
    {
        if (Main.dedServ) return;
        power = Math.Clamp(power, .45f, 1.55f);
        for (int i = 0; i < (int)(28 * power); i++)
        {
            Vector2 origin = point + new Vector2(visual.NextFloat(-43, 43) * power, visual.NextFloat(-5, 4));
            Vector2 v = new(visual.NextFloat(-6, 6) * power, visual.NextFloat(entering ? -10f : -14f, -3.5f) * power);
            Emit(Layer.Spray, origin, v, visual.NextFloat(.68f, 1.15f), visual.Next(19, 36), i % 3 == 0 ? Dark : Water);
            if (i % 2 == 0) Emit(Layer.Foam, origin, v * .38f, visual.NextFloat(.54f, 1.18f), visual.Next(15, 26), Foam);
            if (i % 5 == 0) Emit(Layer.Mist, origin, v * .16f, visual.NextFloat(.63f, 1.35f), visual.Next(22, 34), Water * .38f);
        }
    }
    internal static void Wake(Vector2 position, Vector2 velocity, bool bright)
    {
        Vector2 v = -velocity.SafeNormalize(Vector2.UnitX) * MathHelper.Clamp(velocity.Length() * .075f, .38f, 2.1f);
        Emit(Layer.Spray, position + visual.NextVector2Circular(7, 7), v + visual.NextVector2Circular(.83f, .91f),
            visual.NextFloat(.47f, .86f), visual.Next(13, 22), Water * (bright ? .84f : .73f), wake: true);
        if (visual.NextBool(3))
            Emit(Layer.Foam, position, v * .48f - Vector2.UnitY * .22f, visual.NextFloat(.44f, .77f), visual.Next(12, 20), Foam * .59f, wake: true);
    }
    internal static void NativeTrail(Vector2 origin, Vector2 travel, bool bubble, bool body, float size, float opacity,
        float gain = 1f)
    {
        if (Main.dedServ || trailCount >= TrailCapacity || !body && shotTrailCount >= TrailCapacity - BodyReserve ||
            !float.IsFinite(origin.X + origin.Y + travel.X + travel.Y)) return;
        // Only fill the on-screen area, plus leeway for camera pans and fast motion.
        Vector2 screen = origin - Main.screenPosition;
        if (Main.screenWidth > 0 && Main.screenHeight > 0 &&
            (screen.X < -360 || screen.X > Main.screenWidth + 360 || screen.Y < -360 || screen.Y > Main.screenHeight + 360)) return;

        Vector2 axis = travel.SafeNormalize(Vector2.UnitX);
        float speed = Math.Min(travel.Length(), body ? 30 : 18);
        Vector2 drift = -axis * (speed * (body ? .062f : .049f));
        Vector2 scatter = visual.NextVector2Circular(body ? 7 : 2.3f, body ? 6 : 2.3f);
        bool foam = visual.NextBool(3);
        AddTrail(foam ? Layer.TrailFoam : Layer.TrailDust, origin + scatter,
            drift + visual.NextVector2Circular(.45f, .45f), size * visual.NextFloat(.60f, 1.04f),
            body ? visual.Next(15, 26) : visual.Next(10, 17), (foam ? Foam : Water) * (.88f * opacity), visual.Next(3), body, gain);
        if (bubble && trailCount < TrailCapacity && (body || shotTrailCount < TrailCapacity - BodyReserve))
        {
            // Keep the native edge and highlight; only scale opacity and use the smaller bubble sizes.
            Vector2 offset = visual.NextVector2Circular(body ? 8 : 3, body ? 5 : 3);
            AddTrail(Layer.Bubble, origin + offset, drift * .54f - new Vector2(0, .68f),
                (body ? 15f : 10f) * size * visual.NextFloat(.63f, 1f), body ? visual.Next(29, 44) : visual.Next(18, 27),
                Color.White * (.81f * opacity), visual.NextBool(4) ? 1 : 0, body, gain);
        }
    }
    private static void AddTrail(Layer kind, Vector2 point, Vector2 velocity, float scale, int life, Color tint, int frame, bool body, float gain)
    {
        if (motes.Count >= Capacity) return;
        motes.Add(new Mote { Layer = kind, At = point, Velocity = velocity, Scale = scale, Life = life,
            Tint = tint, Frame = frame, ShotTrail = !body, Gain = gain });
        trailCount++;
        if (!body) shotTrailCount++;
    }
    internal static void Step()
    {
        for (int i = motes.Count - 1; i >= 0; i--)
        {
            Mote m = motes[i];
            if (++m.Age >= m.Life)
            {
                if (m.Layer >= Layer.TrailDust) trailCount--;
                if (m.ShotTrail) shotTrailCount--;
                motes[i] = motes[^1]; motes.RemoveAt(motes.Count - 1); continue;
            }
            switch (m.Layer)
            {
                case Layer.Spray: m.Velocity *= .935f; m.Velocity.Y += .22f; break;
                case Layer.Foam: m.Velocity *= .88f; m.Velocity.Y += .045f; break;
                case Layer.Spark: m.Velocity *= .93f; break;
                case Layer.TrailDust: m.Velocity *= .94f; m.Velocity.Y += .047f; break;
                case Layer.TrailFoam: m.Velocity *= .91f; m.Velocity.Y -= .022f; break;
                case Layer.Bubble:
                    m.Velocity.X = m.Velocity.X * .965f + MathF.Sin(m.Age * .24f + m.At.X * .025f) * .038f;
                    m.Velocity.Y = MathHelper.Lerp(m.Velocity.Y, -1.06f, .10f);
                    break;
                default: m.Velocity *= .94f; m.Velocity.Y -= .029f; break;
            }
            m.At += m.Velocity;
            motes[i] = m;
        }
    }
    internal static void Draw()
    {
        if (Main.dedServ || motes.Count == 0 || !TextureAssets.Dust.IsLoaded) return;
        SpriteBatch batch = Main.spriteBatch;
        Texture2D dust = TextureAssets.Dust.Value;
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
            RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        for (int pass = 0; pass < 2; pass++)
        foreach (Mote m in motes)
        {
            if ((m.Layer == Layer.Mist) != (pass == 0)) continue;
            if (m.Layer == Layer.Bubble)
            {
                int gore = VanillaBubble + m.Frame;
                if (TextureAssets.Gore[gore]?.IsLoaded != true) Main.instance.LoadGore(gore);
                Texture2D texture = TextureAssets.Gore[gore].Value;
                float fraction = m.Age / (float)m.Life;
                float opacity = IsharmlaRules.Smooth((m.Age + 1) / 4f) * (1 - IsharmlaRules.Smooth((fraction - .56f) / .44f));
                IsharmlaVisuals.DrawEmissiveSprite(texture, m.At - Main.screenPosition, null, m.Tint, opacity,
                    m.Velocity.X * .12f, texture.Size() * .5f,
                    new Vector2(m.Scale * (.91f + fraction * .13f) / Math.Max(texture.Width, texture.Height)), m.Gain);
                continue;
            }
            int type = m.Layer switch
            {
                Layer.Mist => DustID.Smoke, Layer.Spark => DustID.BlueCrystalShard,
                Layer.Foam or Layer.TrailFoam => DustID.SilverCoin, _ => DustID.Water
            };
            Rectangle frame = new((type % 100) * 10, (m.Frame + type / 100 * 3) * 10, 8, 8);
            if (!dust.Bounds.Contains(frame)) continue;
            float t = m.Age / (float)m.Life;
            float fade = 1 - IsharmlaRules.Smooth((t - .34f) / .66f);
            float growth = m.Layer == Layer.Mist ? .94f + .63f * t : 1 - .21f * t;
            float angle = m.Layer == Layer.Spray ? m.Velocity.ToRotation() : 0;
            Vector2 scale = m.Layer == Layer.Spray ? new Vector2(1.15f, .84f) : Vector2.One;
            IsharmlaVisuals.DrawEmissiveSprite(dust, m.At - Main.screenPosition, frame, m.Tint, fade, angle, new Vector2(4),
                scale * m.Scale * growth, m.Gain);
            if (m.Layer is Layer.Foam or Layer.Spark && m.Age < m.Life * .65f)
            {
                // A tiny pale pinpoint on a few motes catches the light on dark water.
                // This is not the artwork of the blast, only a two-pixel specular accent.
                Texture2D pixel = TextureAssets.MagicPixel.Value;
                batch.Draw(pixel, m.At - Main.screenPosition, new Rectangle(0,0,1,1),
                    Foam * (fade * (m.Layer == Layer.Spark ? .74f : .53f)), 0,
                    new Vector2(.5f), new Vector2(2f, 2f) * m.Scale, SpriteEffects.None, 0);
            }
        }
        batch.End();
    }
}
