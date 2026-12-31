using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Shared visual vocabulary: pearl voices, cobalt water, short white impact crests.
// Client presentation never creates hostile entities.
public sealed class IsharmlaPresentation : ModSystem
{
    // Checkpoint summons skip earlier attacks. Start decoding the charge
    // and discharge sounds while the dragon is still moving into position.
    internal static void PrepareBreathAudio()
    {
        if (Main.dedServ || IsharmlaVisuals.ClockOverride.HasValue) return;
        ModContent.Request<SoundEffect>("ArknightsMod/Sounds/Isharmla/Pressure", AssetRequestMode.AsyncLoad);
        ModContent.Request<SoundEffect>("ArknightsMod/Sounds/Isharmla/Impact", AssetRequestMode.AsyncLoad);
        ModContent.Request<SoundEffect>("ArknightsMod/Sounds/Isharmla/Release", AssetRequestMode.AsyncLoad);
        ModContent.Request<SoundEffect>("ArknightsMod/Sounds/Isharmla/Torrent", AssetRequestMode.AsyncLoad);
    }

    public static void Cue(int kind, Vector2 at)
    {
        if (Main.dedServ || IsharmlaVisuals.ClockOverride.HasValue) return;
        (string name, float pitch, float volume, int maximum) = kind switch
        {
            0 => ("Chant", -.08f, .65f, 2),
            1 => ("Answer", .05f, .40f, 3),
            2 => ("Rush", 0f, .65f, 2),
            3 => ("Release", 0f, .65f, 1),
            4 => ("Breach", -.10f, .85f, 1),
            5 => ("Pressure", 0f, .80f, 1),
            _ => ("Rush", .25f, .25f, 2)
        };
        SoundEngine.PlaySound(new SoundStyle("ArknightsMod/Sounds/Isharmla/" + name)
            { Pitch = pitch, Volume = volume, MaxInstances = maximum }, at);
    }
    public static void Impact(Vector2 at, float power)
    {
        if (Main.dedServ) return;
        TidalParticles.Burst(at, (int)(24 * power));
        if (!IsharmlaVisuals.ClockOverride.HasValue)
            SoundEngine.PlaySound(new SoundStyle("ArknightsMod/Sounds/Isharmla/Impact")
                { Volume = Math.Min(1, power * .45f), MaxInstances = 2 }, at);
        if (Main.LocalPlayer.active && Vector2.DistanceSquared(Main.LocalPlayer.Center, at) < 2400 * 2400)
            IsharmlaVisuals.Shake(Math.Min(6, 2.5f * power));
    }
    public override void ModifySunLightColor(ref Color tileColor, ref Color backgroundColor)
    {
        if (IsharmlaWorld.ActiveBoss() is not { Initialized: true } boss || Main.LocalPlayer.dead ||
            Vector2.DistanceSquared(Main.LocalPlayer.Center, boss.NPC.Center) > 5000 * 5000) return;
        float strength = boss.Stage == TideStage.Finale ? .32f * IsharmlaRules.FinaleOpacity(boss.Timer, boss.Transition) :
            boss.Stage >= TideStage.Covenant ? .30f : .16f;
        backgroundColor = Color.Lerp(backgroundColor, new Color(27, 49, 88), strength);
        tileColor = Color.Lerp(tileColor, new Color(139, 177, 203), strength * .5f);
    }
    public static void Arc(Vector2 centre, Vector2 radius, float start, float length, Color color, float width)
    {
        Vector2 previous = centre + new Vector2(MathF.Cos(start) * radius.X, MathF.Sin(start) * radius.Y);
        for (int i = 1; i <= 40; i++)
        {
            float a = start + length * i / 40;
            Vector2 next = centre + new Vector2(MathF.Cos(a) * radius.X, MathF.Sin(a) * radius.Y);
            IsharmlaVisuals.Line(previous, next, color, width); previous = next;
        }
    }
    public static void Chevron(Vector2 at, Vector2 forward, Color color, float size)
    {
        Vector2 axis = forward.SafeNormalize(Vector2.UnitX), normal = axis.RotatedBy(MathHelper.PiOver2);
        IsharmlaVisuals.Line(at - axis * size + normal * size * .6f, at, color, 2);
        IsharmlaVisuals.Line(at - axis * size - normal * size * .6f, at, color, 2);
    }
    public static void Note(Vector2 at, float angle, Color color, float scale)
    {
        // Authored with a shared silhouette; no friendly weapon or mixed boss projectile textures.
        Vector2 stem = new Vector2(0, -16 * scale).RotatedBy(angle * .18f);
        Vector2 head = at + new Vector2(-4 * scale, 5 * scale);
        IsharmlaVisuals.Orb(head, new Vector2(12, 9) * scale, IsharmlaVisuals.Abyss * (color.A / 255f));
        Main.spriteBatch.Draw(IsharmlaVisuals.Glow, head - Main.screenPosition, null, color, -.3f,
            new Vector2(32), new Vector2(.30f, .23f) * scale, SpriteEffects.None, 0);
        IsharmlaVisuals.Line(at, at + stem, color, 2.5f * scale);
        IsharmlaVisuals.Line(at + stem, at + stem + new Vector2(8, 4) * scale, color, 2.5f * scale);
        IsharmlaVisuals.Orb(head - new Vector2(1, 1), new Vector2(3) * scale, Color.White * (color.A / 255f * .8f));
    }

    internal static void DrawSinger(SpriteBatch batch, Vector2 centre, Vector2 screen, int frame, int facing,
        float gesture, float lean, Color tint, bool echo = false)
    {
        IsharmlaHumanAnimation.Draw(batch, centre, screen, frame, facing, lean, tint);
        float time = IsharmlaVisuals.Clock;
        if (gesture > .05f && !IsharmlaHumanAnimation.Turning(frame))
        {
            Color water = (echo ? new Color(136, 190, 255) : IsharmlaVisuals.Crest) * (gesture * .65f * tint.A / 255f);
            Vector2 hand = centre + (IsharmlaHumanAnimation.InFlight(frame)
                ? new Vector2(facing * 36, -5) : new Vector2(facing * 33, -13 - gesture * 9));
            Arc(hand, new Vector2(22, 32), time * .8f, 4.1f, water, 1.5f);
            Note(hand + new Vector2(facing * 22, -18), 0, water, .7f);
        }
    }
    public static void DrawHuman(SpriteBatch batch, Isharmla boss, Vector2 screen)
    {
        float visibility = boss.Stage == TideStage.Finale ?
            (boss.Timer >= Isharmla.HumanBurstAt ? 0f : 1f - .2f * IsharmlaRules.Smooth((boss.Timer - (IsharmlaRules.FinaleTime - 160)) / 150f)) : 1f;
        visibility *= boss.RiderOpacity;
        if (visibility < .01f) return;
        Vector2 at = boss.NPC.Center;
        Color water = (boss.NPC.dontTakeDamage ? new Color(153, 188, 221) : IsharmlaVisuals.Crest) * visibility;
        float gesture = boss.Transition > 0 ? .8f : boss.Gesture;
        bool dash = boss.Dashing;
        if (dash)
            for (int i = 4; i > 0; i--)
                DrawSinger(batch, at - boss.NPC.velocity * i * 1.2f, screen, IsharmlaHumanAnimation.SingerFrame(boss, i * 2), boss.NPC.spriteDirection, 0f, boss.Lean,
                    water * (.06f * (5 - i)), true);
        DrawSinger(batch, at, screen, IsharmlaHumanAnimation.SingerFrame(boss), boss.NPC.spriteDirection, gesture, boss.Lean, Color.White * visibility);
        if (boss.SoloDashWarning)
            DrawPincerLane(boss.Aim, boss.Aim + boss.DashDirection, IsharmlaVisuals.Crest,
                IsharmlaDragon.DashGuideOpacity(boss.StepBeat - Isharmla.SoloDashLock, Isharmla.SoloDashStart - Isharmla.SoloDashLock), false);
    }

    internal static void DrawPincerLane(Vector2 start, Vector2 end, Color tint, float charge, bool echo)
    {
        if (charge > 0) DrawChargeLane(start, end, tint, 1f, echo ? 29 : 36, visibility: charge);
    }

    internal static void DrawChargeLane(Vector2 start, Vector2 end, Color tint, float charge, float halfWidth, float visibility = 1f)
    {
        Vector2 travel = end - start;
        float length = travel.Length();
        if (length < 1f) return;
        Vector2 axis = travel / length;
        Vector2 normal = new(-axis.Y, axis.X);
        float angle = axis.ToRotation();
        var strip = IsharmlaVisuals.ChargeStrip;
        var batch = Main.spriteBatch;
        // Double rails with a dark-to-bright wash inward and soft ends. The bright shape
        // stays off the centreline, leaving the player silhouette readable inside the lane.
        float opacity = MathHelper.Lerp(.56f, 1f, charge) * visibility;
        IsharmlaVisuals.DrawWarningSprite(strip, start - Main.screenPosition, null, tint, opacity, angle,
            new Vector2(0, strip.Height * .5f),
            new Vector2(length / strip.Width, halfWidth * 2 / strip.Height));

        // Forward-flowing glints along both borders suggest direction without a row of arrowheads.
        float phase = IsharmlaVisuals.Clock * .8f;
        int pulses = Math.Clamp((int)(length / 460), 1, 5);
        Vector2 glintScale = new(Math.Min(length * .27f, 200) / 64f, .12f);
        for (int i = 0; i < pulses; i++)
        {
            float u = (phase + i / (float)pulses) % 1f;
            float envelope = IsharmlaRules.Smooth(Math.Min(u, 1 - u) * 7);
            Color glint = Color.Lerp(tint, Color.White, .54f) * (opacity * envelope * .46f);
            Vector2 at = start + travel * u - Main.screenPosition;
            Vector2 side = normal * (halfWidth * .88f);
            batch.Draw(IsharmlaVisuals.Glow, at + side, null, glint, angle, new Vector2(32), glintScale, SpriteEffects.None, 0);
            batch.Draw(IsharmlaVisuals.Glow, at - side, null, glint, angle, new Vector2(32), glintScale, SpriteEffects.None, 0);
        }
    }

    internal const int HeadBurstAt = 790;

    private static float DragonHeadOpacity(IsharmlaDragon dragon) => dragon.Visibility *
        (dragon.Dying >= HeadBurstAt ? 0f : 1f - .2f * IsharmlaRules.Smooth((dragon.Dying - 730) / 60f));

    // Authored 384x396 canvas shared by the skull, lower jaw and breath.
    private const float HeadPartScale = IsharmlaRules.DragonScale;
    private static Vector2 HeadOrigin => IsharmlaRules.HeadOrigin;
    private static Vector2 JawHinge => IsharmlaRules.JawHinge;

    internal static void DrawDragonHeadRim(SpriteBatch batch, IsharmlaDragon dragon, Vector2 screen)
    {
        Color edge = IsharmlaDragonRim.Tint(dragon, -1, DragonHeadOpacity(dragon));
        if (edge.A == 0) return;
        DrawHeadLayer(batch, dragon, screen, "HeadJaw", JawHinge, dragon.HeadJawPose, edge, rim: true);
        DrawHeadLayer(batch, dragon, screen, "HeadCore", HeadOrigin, 0f, edge, rim: true);
    }

    public static void DrawDragonHead(SpriteBatch batch, IsharmlaDragon dragon, Vector2 screen)
    {
        float opacity = DragonHeadOpacity(dragon);
        if (opacity < .001f) return;
        Color tint = Color.Lerp(Color.White, new Color(169, 222, 244), dragon.Charge * .22f) * opacity;
        float breath = .78f + .22f * dragon.HeadBreathPose;
        // The throat follows half of the lower jaw's travel. Leave the top layer
        // fixed under the teeth so the joint stays filled throughout the opening.
        if (dragon.HeadJawPose > .05f)
            DrawHeadLayer(batch, dragon, screen, "HeadBreath", JawHinge, dragon.HeadJawPose * .55f,
                Color.White * (opacity * breath * IsharmlaRules.Smooth((dragon.HeadJawPose - .05f) / .22f)));
        DrawHeadLayer(batch, dragon, screen, "HeadBreath", HeadOrigin, 0f, Color.White * (opacity * breath));
        DrawHeadLayer(batch, dragon, screen, "HeadJaw", JawHinge, dragon.HeadJawPose, tint);
        DrawHeadLayer(batch, dragon, screen, "HeadCore", HeadOrigin, 0f, tint);
        if (dragon.Charge > .1f)
            IsharmlaVisuals.Orb(dragon.Muzzle, new Vector2(22 + dragon.Charge * 22), IsharmlaVisuals.Crest * (dragon.Charge * .65f * opacity));
    }

    private static void DrawHeadLayer(SpriteBatch batch, IsharmlaDragon dragon, Vector2 screen,
        string art, Vector2 pivot, float localAngle, Color color, bool rim = false)
    {
        bool mirror = dragon.MirrorHead;
        float rotation = dragon.NPC.rotation;
        Vector2 anchor = dragon.NPC.Center - screen +
            (IsharmlaRules.DragonReflection(pivot - HeadOrigin, mirror) * HeadPartScale).RotatedBy(rotation);
        Texture2D texture = IsharmlaVisuals.Art(art);
        if (rim)
        {
            texture = IsharmlaDragonRim.Mask(texture);
            pivot += new Vector2(IsharmlaDragonRim.Pad);
        }
        float angle = rotation + (mirror ? -localAngle : localAngle);
        Vector2 origin = IsharmlaRules.SpriteOrigin(pivot, texture.Height, mirror);
        var effects = mirror ? SpriteEffects.FlipVertically : SpriteEffects.None;
        batch.Draw(texture, anchor, null, color, angle, origin, HeadPartScale, effects, 0f);
        if (!rim && art != "HeadBreath")
            IsharmlaDragonRim.DrawWhiteLayer(batch, texture, anchor, origin, angle, HeadPartScale, effects,
                dragon.WhiteGlow * (color.A / 255f));
    }

    public static void DrawDragonTell(IsharmlaDragon dragon)
    {
        if (dragon.Boss is not { Transition: 0 } boss || dragon.Dying > 0) return;
        if (dragon.Charge <= .05f) return;
        Vector2 axis = (dragon.Aim - dragon.Muzzle).SafeNormalize(dragon.Direction);
        IsharmlaVisuals.DrawField(dragon.Muzzle, new Vector2(130 + dragon.Charge * 90), -dragon.LocalTimer * .025f,
            IsharmlaVisuals.Crest * (dragon.Charge * .65f), "Halo");
        if (dragon.Pattern != 5)
            IsharmlaVisuals.DrawField(dragon.Muzzle + axis * 650, new Vector2(1300, 38), axis.ToRotation(),
                IsharmlaVisuals.Crest * (dragon.Charge * .17f), "Water", IsharmlaVisuals.WarningBrightness);
    }
    public static void DragonParticles(IsharmlaDragon dragon)
    {
        if (Main.dedServ || dragon.Charge < .08f || dragon.LocalTimer % 3 != 0) return;
        Vector2 edge = Main.rand.NextVector2CircularEdge(100, 70);
        TidalParticles.Emit(TideParticle.Prism, dragon.Muzzle + edge, -edge * .04f,
            new Vector2(4 + dragon.Charge * 5), IsharmlaVisuals.Crest, 25);
    }
}
