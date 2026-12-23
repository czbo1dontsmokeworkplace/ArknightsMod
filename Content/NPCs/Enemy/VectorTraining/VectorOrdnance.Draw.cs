using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.VectorTraining;

public sealed partial class VectorOrdnance
{
    private const string RockPath = "ArknightsMod/Content/Projectiles/Sniper/Rosmontis/Rosmontis";
    private const string PlatePath = "ArknightsMod/Assets/Advanced/RosmontisPlate";
    private const string DustPath = Common.VisualEffects.HelldiverExplosions.HelldiverExplosionArt.Assets;
    internal static Texture2D Mote => Art(DustPath + "BloomMote");
    private static readonly Color Sand = new(206, 173, 132, 0);
    private static readonly Color Chalk = new(251, 232, 201, 0);
    private static readonly Color Soil = new(52, 44, 42);
    private static Texture2D Art(string path) => ModContent.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad).Value;
    internal static void Line(SpriteBatch sb, Vector2 a, Vector2 b, float width, Color color)
    {
        Vector2 d = b - a;
        sb.Draw(TextureAssets.MagicPixel.Value, a, new Rectangle(0, 0, 1, 1), color, d.ToRotation(), new Vector2(0, .5f),
            new Vector2(d.Length(), width), SpriteEffects.None, 0);
    }
    private static void Ring(SpriteBatch sb, Vector2 at, float rx, float ry, float width, Color tint)
    {
        Vector2 prev = at + new Vector2(rx, 0);
        for (int i = 1; i <= 36; i++)
        {
            float a = i * (MathHelper.TwoPi / 36);
            Vector2 next = at + new Vector2(MathF.Cos(a) * rx, MathF.Sin(a) * ry);
            Line(sb, prev, next, width, tint);
            prev = next;
        }
    }
    private float Noise(int i)
    {
        uint x = unchecked((uint)(Projectile.identity * 1337 + 67 * i + 319));
        x = unchecked((x ^ (x >> 16)) * 0x45d9f3b);
        x = unchecked((x ^ (x >> 16)) * 0x45d9f3b);
        return ((x ^ (x >> 16)) & 65535) / 65535f;
    }
    private void ImpactEffects()
    {
        if (Projectile.DistanceSQ(Main.LocalPlayer.Center) > 2100 * 2100) return;
        bool ripple = Kind is VectorKind.Wave or VectorKind.Sweep;
        if (Run == -Fall && !ripple && Kind != VectorKind.Landing)
            SoundEngine.PlaySound(SoundID.Item71 with { Volume = .42f, Pitch = -.58f, MaxInstances = 2 }, floor);
        bool burst = Detonating && (Run - 52) % 48 == 0;
        bool hit = Run == 0 || burst || Aftershock && Run == 20;
        if (!hit && !(ripple && Run > 0 && Run < 66 && Run % 2 == 0)) return;
        Vector2 at = ripple ? Projectile.Center : burst ? Burst : floor;
        float power = ripple ? .38f : Heavy && Run == 0 ? 1.78f : Kind == VectorKind.Row ? .59f : .94f;
        if (hit && !ripple)
        {
            SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -.54f, Volume = .72f * power, MaxInstances = 3 }, at);
            if (Heavy || Kind == VectorKind.Twin)
                SoundEngine.PlaySound(SoundID.DD2_MonkStaffGroundImpact with { Pitch = -.4f, Volume = .75f, MaxInstances = 2 }, at);
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(at, new Vector2(.2f, 1f), power * 4.8f,
                6f, Heavy ? 20 : 11, 1400, "VectorGround"));
        }
        for (int i = 0; i < (ripple ? 3 : 18 * power); i++)
        {
            float f = Main.rand.NextFloat(-1, 1);
            var pos = at + new Vector2(f * (ripple ? 23 : Radius * .76f), -6);
            var v = new Vector2(f * Main.rand.NextFloat(2, 9), -Main.rand.NextFloat(1, 8)) * power;
            Dust dust = Dust.NewDustPerfect(pos, i % 3 == 0 ? DustID.Smoke : DustID.Stone, v, 38,
                new Color(134, 125, 115), Main.rand.NextFloat(.9f, 2.1f));
            dust.noGravity = i % 3 == 0;
        }
    }

    private void Warning(SpriteBatch sb, Vector2 at)
    {
        float t = RosmontisTrial.Smooth(age / 9f);
        float close = 1 - Math.Clamp(-Run / (float)Delay, 0, 1);
        float pulse = .67f + .22f * MathF.Cos(Run * .25f);
        float radius = Kind == VectorKind.Sweep ? 49 : Radius;
        var c = Color.Lerp(new Color(223, 133, 66), new Color(255, 220, 158), close) * t;
        Ring(sb, at, radius, 10, 6f, Soil * (.83f*t));
        Ring(sb, at, radius, 10, 3.5f, c * pulse);
        Ring(sb, at, radius * (1.6f - .6f * close), 15, 1.4f, c * .6f);
        Vector2 x = new(radius, 0);
        Line(sb, at - x, at + x, 13, c * .19f);
        Line(sb, at - x, at + x, 2, c * .9f);
        if (Kind == VectorKind.Sweep)
        {
            Vector2 axis = new(Math.Sign(travel),0);
            for (int i = 0; i < 15; i++)
            {
                Vector2 head = at + axis * (i * 76 + age * 2 % 76) - Vector2.UnitY * 55;
                for (int j = -1; j <= 1; j += 2)
                    Line(sb, head, head - axis * 15 + Vector2.UnitY * j * 11, 3, c * pulse);
            }
            return;
        }
        float dx = Kind == VectorKind.Bolt ? travel : 0;
        Vector2 path = new(dx, Kind == VectorKind.Bolt ? -492 : -780);
        float half = Kind == VectorKind.Landing ? RosmontisTrial.HitboxWidth * .5f : Width * .50f;
        Line(sb, at, at + path, half * 2, Soil * (.17f*t));
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 start = at + Vector2.UnitX * half * side;
            Line(sb, start, start + path, 3.5f, Soil * (.42f*t));
            Line(sb, start, start + path, 1.5f, c * (.5f + .29f * close));
            for (int j = 0; j < 5; j++)
            {
                Vector2 arrow = at + path * ((j * 90 + (-Run * 3 % 90) + 31) / 780f);
                Line(sb, arrow, arrow + new Vector2(9 * side,-8), 2.5f, c * (.7f - j * .12f));
            }
        }
    }

    private void Draw(SpriteBatch sb)
    {
        Vector2 at = floor - Main.screenPosition;
        Vector2 loc = Projectile.Center - Main.screenPosition;
        if (Kind == VectorKind.Wave)
        {
            float fade = Math.Clamp((End - Run) / 12f, 0, 1);
            Texture2D ridge = Art(RockPath + "HeavyRubble");
            for (int j = 4; j >= 0; j--)
            {
                Vector2 p = loc - new Vector2(travel * j * 17, 0);
                float k = 1 - j * .17f;
                sb.Draw(ridge, p, null, Color.White * (fade * k), travel * .20f,
                    new Vector2(ridge.Width * .5f, ridge.Height), new Vector2(.94f, 1.56f * k),
                    travel < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
                Vector2 fleck = p - new Vector2(travel * 12, (34 + Noise(j) * 26) * k);
                sb.Draw(Mote, fleck, null, Chalk * (fade * k * .85f), -.35f * travel,
                    Mote.Size() * .5f, new Vector2(9, 24) / Mote.Size(), SpriteEffects.None, 0);
            }
            return;
        }
        if (Run < 0) Warning(sb, at);
        if (Kind != VectorKind.Landing)
        {
            float alpha = RosmontisTrial.Smooth(age / 7f) * RosmontisTrial.Smooth((End - Run) / 14f);
            if (Kind == VectorKind.Sweep) loc.Y -= Length * .5f;
            if (Run < -Fall && Kind != VectorKind.Sweep)
                loc.Y += 27 * MathF.Sin(Projectile.identity + age * .07f);
            if (Run < 0 && Run >= -Fall && Kind != VectorKind.Sweep)
            {
                Vector2 axis = Vector2.UnitY.RotatedBy(Tilt);
                Texture2D spark = Art(DustPath + "SparkStreak");
                for (int i = 0; i < 12; i++)
                {
                    float u = (Noise(i) + Progress * 1.35f) % 1;
                    float side = (i % 2 == 0 ? -1 : 1) * Width * (.46f + .22f * Noise(i + 18));
                    Vector2 pos = loc + new Vector2(axis.Y,-axis.X) * side - axis * (Length * (u - .31f));
                    sb.Draw(spark, pos, null, Chalk * (Progress * MathF.Sin(u * MathHelper.Pi) * .75f),
                        axis.ToRotation(), spark.Size() * .5f, new Vector2(12 + Noise(i+36)*26, 9) / spark.Size(), SpriteEffects.None, 0);
                }
            }
            Vector2 size = new(Width / 72f, Length / 224f);
            float angle = Tilt + (Run >= 0 && Kind != VectorKind.Sweep ? .048f * MathF.Sin(Run * .83f) * MathF.Exp(-Run * .16f) : 0);
            sb.Draw(Art(PlatePath+"04"), loc - new Vector2(Width * .17f, 0), new Rectangle(34,16,57,224),
                new Color(153, 151, 155) * alpha, angle, new Vector2(28,112), size, SpriteEffects.None, 0);
            sb.Draw(Art(PlatePath+"01"), loc, new Rectangle(27,16,72,224), Color.White * alpha,
                angle, new Vector2(36,112), size, SpriteEffects.None, 0);
            sb.Draw(Art(PlatePath+"05"), loc, new Rectangle(27,16,72,224), Color.White * (.24f * alpha),
                angle, new Vector2(36,112), size, SpriteEffects.None, 0);
        }
        if (Run < 0 || Kind == VectorKind.Sweep) return;
        if (Kind == VectorKind.Stake)
        {
            int pulse = (Run - 52 + 96) % 48;
            Vector2 core = Burst - Main.screenPosition;
            if (Run >= 20 && Run < 148 && pulse >= 20)
            {
                Ring(sb, core, 116, 116, 2, Sand * .65f);
                float r = 18 + (pulse - 20) * 3.5f;
                Ring(sb, core, r, r, 3, Chalk * .7f);
            }
            if (Run >= 52 && Run < 178 && pulse < 26)
                Debris(sb, core, pulse, 116, true);
        }
        if (Run < 43) Debris(sb, at, Run, Radius, false);
        if (Run >= 20 && Kind is VectorKind.Twin or VectorKind.Bolt or VectorKind.Heavy)
            Debris(sb, at, Run - 20, Radius * 1.32f, false);
    }

    private void Debris(SpriteBatch sb, Vector2 at, int time, float r, bool air)
    {
        if (time >= 38) return;
        float fade = 1 - RosmontisTrial.Smooth(time / 38f);
        float reach = 1 - MathF.Exp(-(time + 1) * .21f);
        float heat = MathF.Exp(-time * .145f);
        Vector2 center = at - Vector2.UnitY * (air ? 0 : r * .13f);
        Texture2D smoke = Art(DustPath + "SmokePuffs");
        int clouds = Heavy ? 12 : Kind == VectorKind.Row ? 4 : 8;
        // The outer puffs roll out first. Slower, darker dust lifts behind them.
        for (int i = 0; i < clouds; i++)
        {
            float seed = Noise(i + 110), drift = Noise(i + 136);
            float side = i % 2 == 0 ? -1 : 1;
            float u = (time + 1) / 39f;
            float scale = r * (.38f + .50f * seed) * (.26f + reach * .62f + .52f * u);
            Vector2 offset = air
                ? (i * MathHelper.TwoPi / clouds).ToRotationVector2() * (r * reach * (.38f + .5f * drift))
                : new Vector2(side * r * (.22f + (.44f + .66f * drift) * reach),
                    -scale * .25f - r * u * (.53f - .42f * drift));
            Rectangle src = new(0, ((Projectile.identity + i) & 3) * smoke.Width, smoke.Width, smoke.Width);
            Color tone = Color.Lerp(new Color(71, 64, 61), new Color(197, 172, 139), drift);
            float opacity = fade * reach * (air ? .49f : .78f);
            sb.Draw(smoke, center + offset, src, tone * opacity, side * (.3f - seed + u * .9f),
                new Vector2(smoke.Width * .5f), new Vector2(1.42f, .91f) * (scale / smoke.Width), SpriteEffects.None, 0);
        }
        if (!air)
        {
            Texture2D rubble = Art(RockPath + (Heavy ? "HeavyRubble" : "ImpactRubble"));
            for (int j = -1; j <= 1; j += 2)
            {
                float k = MathF.Sin(MathF.Min(1, (time + 1) / 30f) * MathF.PI);
                sb.Draw(rubble, at + new Vector2(j * r * .30f, 3), null, Color.White * fade,
                    0, new Vector2(rubble.Width * .5f, rubble.Height), new Vector2(r * 1.34f / rubble.Width,
                    (r / rubble.Height) * (.32f + k * .60f)), j < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
            }
        }
        Texture2D shock = Art(DustPath + "ShockBloom");
        Vector2 shape = new(1f, air ? 1f : .23f);
        sb.Draw(shock, center, null, Chalk * (heat * 1.45f), 0, shock.Size() * .5f,
            shape * (r * 3.55f * reach) / shock.Size(), SpriteEffects.None, 0);
        Texture2D glow = Mote;
        sb.Draw(glow, center, null, new Color(255, 161, 83, 0) * (heat * 1.8f), 0, glow.Size() * .5f,
            new Vector2(4.3f, air ? 4.3f : 1.85f) * r / glow.Size(), SpriteEffects.None, 0);
        Texture2D rock = Art(RockPath+"StoneFragments");
        int count = Heavy ? 36 : Kind == VectorKind.Row ? 8 : 18;
        for (int j = 0; j < count; j++)
        {
            float v = Noise(j + 31);
            float angle = (j + Noise(j) * .8f) / count * MathHelper.Pi * (air ? 2 : 1) + MathHelper.Pi;
            Vector2 direction = angle.ToRotationVector2();
            float h = time + .8f;
            Vector2 offset = direction * ((.065f + v * .082f) * r * h);
            offset.Y += h * h * (air ? .12f : .43f) - 6;
            if (!air && offset.Y > 4) continue;
            Vector2 stone = at + offset;
            sb.Draw(rock, stone, new Rectangle(0, 14 * (j % 2), 14, 14), Color.Lerp(new Color(167,143,115), Color.White, v) * fade,
                h * (v - .5f), new Vector2(7), (.6f + v * 1.26f) * (Heavy ? 1.44f : 1f), SpriteEffects.None, 0);
        }
        // Stagger short-lived embers along the contact edge, independent of damaging fragments.
        if (time > 26) return;
        Texture2D spark = Art(DustPath + "SparkStreak");
        for (int i = 0; i < count * 2; i++)
        {
            float h = time + 1 - Noise(200 + i) * 5;
            float u = h / (10 + Noise(300 + i) * 12);
            if (u <= 0 || u >= 1) continue;
            float speed = Noise(400 + i);
            Vector2 dir = (MathHelper.Pi + Noise(500 + i) * (air ? MathHelper.TwoPi : MathHelper.Pi)).ToRotationVector2();
            Vector2 v = dir * (MathF.Min(r, 110) * (.052f + speed * .135f));
            float drag = 1 / (1 + h * .062f);
            Vector2 offset = v * (h * drag) + new Vector2((Noise(600 + i) - .5f) * r * .56f, .17f * h * h);
            if (!air && offset.Y > r * .12f) continue;
            float intensity = (1 - u) * (.58f + speed * .42f);
            Vector2 tip = center + offset;
            float angle = (v * (drag * drag) + Vector2.UnitY * (.34f * h)).ToRotation();
            Color tint = Color.Lerp(Chalk, new Color(238, 113, 40, 0), u);
            sb.Draw(glow, tip, null, new Color(255, 135, 54, 0) * intensity, 0, glow.Size() * .5f,
                (10 + 15 * intensity) / glow.Width, SpriteEffects.None, 0);
            sb.Draw(spark, tip, null, tint * intensity, angle, spark.Size() * .5f,
                new Vector2(4 + speed * 15 * drag, 9) / spark.Size(), SpriteEffects.None, 0);
        }
    }
}
