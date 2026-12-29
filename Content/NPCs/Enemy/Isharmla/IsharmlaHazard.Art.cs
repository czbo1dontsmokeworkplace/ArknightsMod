using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaHazard
{
    // Preserve the alternating tints in the low bit. Decoys never receive this style.
    internal const int DragonVolleyStyle = 200;

    // Damaging bodies use shipped Terraria sprites, the three generated pixel assets, or complete shader materials.
    // No line, chevron, polygon or hand-built pixel projectile fallback.
    public string GeneratedTextureName => Kind switch
    {
        TideShot.Harpoon or TideShot.PortalLance or TideShot.ReefCutter => "TideHarpoon",
        TideShot.TideSeed => "TideSeed",
        TideShot.Plunge => Style == 2 ? "TideSeed" : Style == 1 ? "TideRay" : "TideHarpoon",
        TideShot.DelugeIce => "TideHarpoon",
        TideShot.HealingSpray => "ArknightsMod/Content/NPCs/Enemy/Seamonster/TFTTShoot",
        TideShot.DelugeFoam => "TideSpray",
        TideShot.TideRay or TideShot.HomingRay => "TideRay",
        _ => null
    };
    public int CombatTexture => Kind switch
    {
        TideShot.Harpoon or TideShot.ReefCutter or TideShot.TideSeed or TideShot.TideRay or TideShot.HomingRay or TideShot.PortalLance or TideShot.StormVeil or TideShot.StormBolt or TideShot.SeaFunnel or TideShot.SurgeColumn or TideShot.Stillwater => -1,
        TideShot.Canticle or TideShot.Note or TideShot.CharmNote or TideShot.EchoSinger or TideShot.ReefSpine => -1,
        TideShot.ChorusWave => ProjectileID.HallowBossLastingRainbow,
        TideShot.FoamArc or TideShot.Pearl or TideShot.Bubble => ProjectileID.Bubble,
        TideShot.Current or TideShot.Typhoon => ProjectileID.Typhoon,
        TideShot.Seeker or TideShot.Shark => ProjectileID.MiniSharkron,
        TideShot.StormSpark or TideShot.Bomb or TideShot.TideHeart => ProjectileID.Electrosphere,
        TideShot.Rain or TideShot.WakeMark => ProjectileID.WaterBolt,
        TideShot.Mine => ProjectileID.Bubble,
        TideShot.MistField or TideShot.RainCloud => ProjectileID.ToxicCloud,
        TideShot.Tornado => ProjectileID.Sharknado,
        _ => ProjectileID.WaterBolt
    };
    private void DrawPortalLance(float warning, float fade)
    {
        Vector2 axis = Direction.SafeNormalize(Vector2.UnitX);
        int time = Age - Delay;
        Color tell = new(145, 233, 255);
        if (time < PortalGrace)
        {
            float closing = time < 0 ? 1 : 1 - IsharmlaRules.Smooth(time / (float)PortalGrace);
            IsharmlaVisuals.PortalField(Origin, axis, 38 * closing + 3, warning, false);
            IsharmlaVisuals.PortalField(Target, axis, 44 * closing + 3, warning, time >= 0);

            // Mark the outlet, not a harmful line between the two portals.
            Vector2 exitEnd = Target + axis * 420;
            IsharmlaPresentation.DrawChargeLane(Target, exitEnd, tell, warning * closing, 13);
        }

        float reveal = IsharmlaRules.Smooth(Math.Max(0, time) / (float)PortalGrace);
        float scale = MathHelper.Lerp(.54f + warning * .12f, .80f, reveal);
        DrawTexturedShot(IsharmlaVisuals.Art("TideHarpoon"), axis.ToRotation(), scale, fade,
            tell, Armed ? Color.White : Color.Lerp(tell, Color.White, .38f), 9, time >= 0);
    }

    private const int ShotHistorySize = 10;
    private Vector2[] shotHistory;
    private int shotHistoryWrite, shotHistoryCount;
    private void RecordArtPath()
    {
        if (Main.dedServ || GeneratedTextureName == null) return;
        // Capture the previous position before this AI update moves it. Close the entrance
        // trail at a portal seam instead of drawing a line across the arena.
        if (Kind == TideShot.PortalLance && Age == Delay)
        {
            shotHistoryCount = 0;
            return;
        }
        if (Age < Delay || Kind == TideShot.PortalLance && !HasAim) return;
        shotHistory ??= new Vector2[ShotHistorySize];
        shotHistory[shotHistoryWrite] = Projectile.Center;
        shotHistoryWrite = (shotHistoryWrite + 1) % ShotHistorySize;
        shotHistoryCount = Math.Min(shotHistoryCount + 1, ShotHistorySize);
    }

    private void DrawTexturedShot(Texture2D sprite, float angle, float scale, float opacity, Color tint,
        Color body, float tailWidth, bool trail)
    {
        if (trail && shotHistoryCount > 0)
        {
            Vector2 newer = Projectile.Center;
            bool harpoon = Kind is TideShot.Harpoon or TideShot.PortalLance or TideShot.ReefCutter;
            Color wake = harpoon ? new Color(94, 212, 255) : tint;
            float remaining = harpoon ? 107f : Kind == TideShot.TideSeed ? 68f : 110f;
            for (int i = 1; i <= shotHistoryCount && remaining > 0; i += 2)
            {
                Vector2 older = shotHistory[(shotHistoryWrite + ShotHistorySize - i) % ShotHistorySize];
                float gap = Vector2.Distance(newer, older);
                if (gap > 60f) break; // A correction or teleport is not a visible trail leg.
                if (gap < 2.5f) continue;
                float weight = (1 - (i - 1f) / ShotHistorySize) * Math.Min(1, gap / 10f);
                Vector2 end = Vector2.Lerp(newer, older, Math.Min(1, remaining / gap));
                IsharmlaVisuals.Line(newer, end, wake * (opacity * weight * (harpoon ? .48f : .27f)), 1 + tailWidth * weight);
                IsharmlaVisuals.Line(newer, end, Color.Lerp(wake, Color.White, .48f) * (opacity * weight * (harpoon ? .78f : .36f)),
                    1 + tailWidth * (harpoon ? .34f : .24f) * weight);
                remaining -= gap;
                newer = older;
            }
        }

        Vector2 center = Projectile.Center - Main.screenPosition, origin = sprite.Size() * .5f;
        var batch = Main.spriteBatch;
        IsharmlaVisuals.DrawShotRim(sprite, sprite.Bounds, center, origin, angle, new Vector2(scale),
            opacity * (Armed ? 1 : .79f));
        batch.Draw(sprite, center, null, body * opacity, angle, origin, scale, SpriteEffects.None, 0);
    }

    internal static int HorizontalGuideTicks(bool damaging) => damaging ? 24 : 12;

    private void DrawFinaleGuide()
    {
        int live = Age - Delay;
        float strength = IsharmlaRules.Smooth((Age + 1) / 6f) *
            (1f - IsharmlaRules.Smooth((live - Duration * .2f) / 16f));
        if (strength <= .02f) return;

        Vector2 from = Projectile.Center;
        int first = Math.Max(0, live + 1);
        if (Kind == TideShot.HomingRay)
        {
            // Reproject the turn as the target moves. At frame 37 the ray
            // commits, so the remaining section is a single straight line.
            Vector2 velocity = Direction, to = from;
            for (int t = first; t < Duration - 12; t++)
            {
                velocity = HomingVelocity(to, velocity, t);
                // Once acceleration ends the remaining path is straight.
                // Project the whole run without resimulating every frame.
                if (t >= HomingCruiseTick)
                {
                    to += velocity * (Duration - 12 - t);
                    t = Duration - 13;
                }
                else to += velocity;
                if (t == Duration - 13 || t < 37 && (t - first) % 4 == 3)
                {
                    if (CombatArtInView(from, to, 16f))
                        IsharmlaVisuals.DrawReadableRail(from, to, new Color(163, 146, 255), .75f * strength, 2.4f);
                    from = to;
                }
            }
            return;
        }

        // Both the oblique opening volleys and the rising curtains keep
        // their launch heading. Draw ahead of the note, even off screen.
        float length = Math.Min(1800f, (Duration - 12 - first) * Direction.Length());
        Vector2 end = from + Direction.SafeNormalize(Vector2.UnitY) * length;
        if (length > 0 && CombatArtInView(from, end, 16f))
            IsharmlaVisuals.DrawReadableRail(from, end, IsharmlaVisuals.ShotBlue, .56f * strength, 1.8f);
    }

    private void DrawHorizontalVolleyGuide()
    {
        if (Age >= Delay || Kind is not (TideShot.Harpoon or TideShot.TideRay or TideShot.Canticle) ||
            Kind == TideShot.Canticle && HasAim ||
            RotorShard || DecorativeCurrent ||
            (Style is not (DragonVolleyStyle or DragonVolleyStyle + 1) &&
                (Math.Abs(Direction.X) < 2f || Math.Abs(Direction.Y) > Math.Abs(Direction.X) * .25f))) return;
        int window = Math.Min(Delay, HorizontalGuideTicks(Projectile.damage > 0));
        int remaining = Delay - Age;
        if (remaining > window || window < 6) return;
        float elapsed = 1f - remaining / (float)window;
        float opacity = IsharmlaRules.Smooth(elapsed / .28f) * IsharmlaRules.Smooth((1f - elapsed) / .24f);
        Vector2 axis = Direction.SafeNormalize(Vector2.UnitX);
        Vector2 from = Projectile.Center;
        Vector2 to = from + axis * 1640f;
        // The fixed launch path is only signalled; no change to delay, damage, or trajectory.
        if (!CombatArtInView(from, to, 120f)) return;
        IsharmlaPresentation.DrawChargeLane(from, to, new Color(153, 229, 255), 1f, 11f, visibility: opacity * .79f);
    }

    private static bool CombatArtInView(Vector2 from, Vector2 to, float margin)
    {
        Vector2 middle = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) * .5f;
        Vector2 half = new Vector2(Main.screenWidth, Main.screenHeight) * .5f /
            Vector2.Max(Main.GameViewMatrix.Zoom, new Vector2(.1f)) + new Vector2(margin);
        Vector2 lo = Vector2.Min(from, to), hi = Vector2.Max(from, to);
        return lo.X < middle.X + half.X && hi.X > middle.X - half.X &&
               lo.Y < middle.Y + half.Y && hi.Y > middle.Y - half.Y;
    }

    public void DrawCombatArt()
    {
        if (ShoreShot) { DrawShoreShot(); return; }
        if (Kind is (TideShot.Canticle or TideShot.HomingRay) && Projectile.damage > 0 && Boss?.Stage == TideStage.Finale)
            DrawFinaleGuide();
        else DrawHorizontalVolleyGuide();
        Vector2 center = Projectile.Center;
        Vector2 endpoint = Ray || Tempest ? center + Direction.SafeNormalize(Vector2.UnitY) * Length : center;
        if (Kind == TideShot.PortalLance && HasAim) endpoint = Target;
        if (!CombatArtInView(center, endpoint, Tempest ? 740f : 320f)) return;
        if (Kind == TideShot.Stillwater) { DrawStillwater(); return; }
        if (Tempest) { DrawTempest(); return; }
        if (DecorativeCurrent)
        {
            float visibility = IsharmlaRules.Envelope(Age, 0, Delay + Duration, 16);
            Vector2 streakSize = new(45f, 9f);
            Texture2D motes = IsharmlaVisuals.Glow;
            Main.spriteBatch.Draw(motes, Projectile.Center - Main.screenPosition, null,
                new Color(112, 184, 217) * (visibility * .26f), Direction.ToRotation(), motes.Size() * .5f,
                streakSize / motes.Size(), SpriteEffects.None, 0f);
            return;
        }
        float warning = IsharmlaRules.Smooth(Age / (float)Math.Max(1, Delay));
        float fade = Age < Delay ? .3f + warning * .45f : Math.Min(1, Math.Max(0, (Delay + Duration - Age) / 18f));
        if (Kind == TideShot.Lattice) { DrawDeluge(warning); return; }
        if (Kind == TideShot.ReefSpine)
        {
            Texture2D spine = IsharmlaVisuals.Art("ReefSpine");
            IsharmlaVisuals.Orb(center, new Vector2(27), IsharmlaVisuals.Gold * (fade * .48f));
            Main.spriteBatch.Draw(spine, center - Main.screenPosition, null, Color.White * fade,
                Age * .14f, spine.Size() * .5f, 1, SpriteEffects.None, 0);
            return;
        }
        if (VoiceShot(Kind)) { DrawVoice(fade, warning); return; }
        if (Kind == TideShot.ReefCutter) { DrawReefCutter(warning, fade); return; }
        Color tint = Style % 2 == 0 ? new Color(115, 235, 255) : new Color(175, 155, 255);
        if (Kind == TideShot.PortalLance)
        {
            if (!HasAim) return;
            DrawPortalLance(warning, fade);
            return;
        }
        if (Ray)
        {
            Vector2 axis = Direction.SafeNormalize(Vector2.UnitY);
            Vector2 end = Projectile.Center + axis * Length;
            if (Age < Delay + 6)
            {
                IsharmlaVisuals.DrawField(Projectile.Center + axis * Length * .5f, new Vector2(Length, Math.Max(8, Width * .25f)),
                    axis.ToRotation(), tint * (.12f + warning * .16f), "Water");
                IsharmlaVisuals.DrawReadableRail(Projectile.Center, end, tint, .47f + warning * .37f, 1.6f + warning);
            }
            else
            {
                float energy = Armed ? Math.Max(.77f, fade) : fade * .70f;
                IsharmlaVisuals.LuminousBeam(Projectile.Center, axis, Length, Width * 1.8f,
                    energy, Kind == TideShot.Breath ? "Disintegration" : "OceanLaser");
            }
            IsharmlaVisuals.DrawField(Projectile.Center, new Vector2(Width * 2.5f), Age * .02f, tint * fade, "Halo");
            return;
        }
        if (Area || Kind == TideShot.TideHeart)
        {
            float diameter = Area ? Width * 2 : Age < Delay ? 50 + warning * 90 : 150;
            IsharmlaVisuals.DrawField(Projectile.Center, new Vector2(diameter), Age * .01f, tint * fade, "Lens");
            IsharmlaVisuals.DrawField(Projectile.Center, new Vector2(diameter * 1.15f), -Age * .015f, tint * fade, "Halo");
        }
        if (GeneratedTextureName is { } name)
        {
            Texture2D sprite = IsharmlaVisuals.Art(name);
            int liveAge = Age - Delay;
            bool seed = Kind == TideShot.TideSeed;
            bool seedTell = seed && liveAge is >= 62 and < 76;
            float spriteRotation = Direction.ToRotation();
            if (seed && liveAge < 76)
            {
                float spin = Age * .027f;
                spriteRotation = seedTell
                    ? spin.AngleLerp(spriteRotation, IsharmlaRules.Smooth((liveAge - 62) / 11f))
                    : spin;
            }
            float assemble = MathHelper.Lerp(.70f, .96f, warning);
            float release = 1 + .095f * IsharmlaRules.Envelope(liveAge, -2, 18, 8);
            float linger = Armed ? 1 : MathHelper.Lerp(.83f, 1, fade);
            float baseScale = Kind == TideShot.Harpoon ? .75f : seed ? .69f : .79f;
            float scale = baseScale * (liveAge < 0 ? assemble : release * linger);
            if (seed)
            {
                if (liveAge is >= 40 and < 76)
                    scale = baseScale * (.84f + MathF.Sin(Age * .28f) * .035f + .20f * IsharmlaRules.Smooth((liveAge - 62) / 14f));
                else if (liveAge >= 76)
                    scale = baseScale * (1 + .10f * (1 - IsharmlaRules.Smooth((liveAge - 76) / 14f))) * linger;
            }
            if (seedTell)
            {
                Vector2 axis = Direction.SafeNormalize(Vector2.UnitY);
                float build = IsharmlaRules.Smooth((liveAge - 62) / 14f);
                IsharmlaPresentation.DrawChargeLane(Projectile.Center, Projectile.Center + axis * 235, tint, build, 10);
            }
            if (Kind == TideShot.HomingRay)
            {
                // A small lavender pulse identifies the rare steering shot. Its outer rim
                // remains the same blue as the straight shots around it.
                float pulse = .75f + .25f * MathF.Sin(Age * .21f);
                IsharmlaVisuals.Orb(Projectile.Center, new Vector2(33, 26), new Color(136, 144, 255) * (fade * pulse * .62f));
                tint = new Color(149, 194, 255);
            }
            bool heavy = (Kind is TideShot.TideSeed or TideShot.Harpoon) && (Style & ~1) == DragonVolleyStyle;
            int sinceRelease = liveAge - (seed ? 76 : 0);
            if (heavy && sinceRelease >= 0 && Armed)
            {
                float kick = 1f - IsharmlaRules.Smooth(sinceRelease / 16f);
                scale *= 1f + .16f * kick;
                if (kick > 0)
                    IsharmlaVisuals.Orb(Projectile.Center, new Vector2(46f), tint * (.55f * kick * fade));
            }
            Color body = Armed ? Color.White : Color.Lerp(tint, Color.White, seedTell ? .64f : .39f);
            DrawTexturedShot(sprite, spriteRotation, scale, fade, tint, body,
                heavy ? (seed ? 9 : 12) : Kind == TideShot.TideRay ? 8 : seed ? 6 : 9, liveAge >= 0 && !(seed && liveAge is >= 40 and < 76));
            return;
        }
        int art = CombatTexture;
        if (!TextureAssets.Projectile[art].IsLoaded) Main.instance.LoadProjectile(art);
        Texture2D texture = TextureAssets.Projectile[art].Value;
        if (Kind == TideShot.Tornado) { DrawTornado(texture); return; }
        int frames = NativeFrames(art), height = texture.Height / frames;
        Rectangle frame = new(0, Age / 5 % frames * height, texture.Width, height);
        Vector2 size = Kind switch
        {
            TideShot.Current => new(42, 68), TideShot.Seeker or TideShot.Shark => new(48, 28),
            TideShot.WakeMark => new(32), TideShot.FoamArc when Style == StillwaterDropStyle => new(21),
            TideShot.TideHeart => new(70), TideShot.RainCloud => new(Width, 80),
            TideShot.Wave => new(76, 150), _ => new(30)
        };
        Vector2 direction = Direction.SafeNormalize(Vector2.UnitY);
        float rotation = Kind == TideShot.Current || Kind == TideShot.Typhoon ? Age * .13f : Direction.ToRotation();
        var batch = Main.spriteBatch;
        for (int i = 3; i > 0; i--)
            batch.Draw(texture, Projectile.Center - direction * i * 9 - Main.screenPosition, frame, tint * (fade * .1f),
                rotation, frame.Size() / 2, size / frame.Size() * (1 - i * .13f), SpriteEffects.None, 0);
        IsharmlaVisuals.DrawShotRim(texture, frame, Projectile.Center - Main.screenPosition, frame.Size() / 2,
            rotation, size / frame.Size(), fade * (Armed ? 1 : .72f));
        batch.Draw(texture, Projectile.Center - Main.screenPosition, frame, Color.White * fade,
            rotation, frame.Size() / 2, size / frame.Size(), SpriteEffects.None, 0);
    }
}
