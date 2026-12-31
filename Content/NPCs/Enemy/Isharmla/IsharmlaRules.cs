using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public enum TideStage { Cantor = 1, Leviathan, Covenant, LastSong, LastTide, Finale, LastNet }
public enum TideShot { Pearl, Seeker, Column, RainCloud, Rain, Wave, Breath, Gate, Lattice, Mine, Bubble, Typhoon, Tornado, Shark,
    Note, CharmNote, StormSpark, Bomb, MistField,
    Canticle, EchoSinger, WakeMark, FoamArc, Current, TideHeart, Harpoon, TideSeed, TideRay, PortalLance, StormVeil, StormBolt, SeaFunnel, SurgeColumn, HomingRay, ChorusWave, Stillwater, ReefCutter, ReefSpine,
    Plunge, DelugeIce, DelugeFoam, HealingSpray }

public enum TideMotion { Breach, Broadside, Spiral, Gate, Undertow, AtomicBreath, TideScissors, Tempest, CloakedBarrage, FanBurst,
    ReefTurn, RiftRelay, Counterflow, PearlCarillon, NetherCurrent, PelagicHunt, SoulFanBurst, AbyssalRise,
    Ripples, FallingStars, SplitWake, Breakwater, ReverseSpiral, Starfish, CrossSwell, Crown, BreachDash }

// All progression and geometry rules are independent of rendering and networking.
public static class IsharmlaRules
{
    public const int DragonSegments = 25; // 19 x 1.30 rounded to a whole segment.
    public const int TailTipIndex = DragonSegments - 1;
    public const int TailMidIndex = TailTipIndex - 1;
    public const int TailBaseIndex = TailTipIndex - 2;
    public const int ArrivalWarning = 300;
    internal const int TakeoffTicks = 72;
    public const int TransitionTime = 150;
    public const int FinaleTime = IsharmlaFinale.Coda + IsharmlaFinale.CodaTicks;
    public const float HumanRadius = 46;
    public const int HazardBudget = 420;
    public static int HumanPhraseLength(bool fierce) => fierce ? 288 : 360;
    public static int MotionLength(int pattern, bool final) => pattern switch
    {
        0 => 320, 1 => 320, 2 => 350, 3 => 360, 4 => 320, 5 => IsharmlaDragon.FinalBreathPatternLength,
        6 => 330, 7 => 465, 8 => IsharmlaDragon.CloakDuration, 9 => IsharmlaDragon.FanBurstDuration,
        10 => 420, 11 => 375, 12 => 408, 13 => 433,
        (int)TideMotion.NetherCurrent => 418, (int)TideMotion.PelagicHunt => 404,
        (int)TideMotion.SoulFanBurst => IsharmlaDragon.SoulFanBurstDuration, (int)TideMotion.AbyssalRise => 460,
        (int)TideMotion.BreachDash => IsharmlaDragon.BreachDashDuration, >= (int)TideMotion.Ripples => 330, _ => 360
    };
    public static float Envelope(float age, float start, float end, float fade = 24) =>
        Smooth((age - start) / fade) * Smooth((end - age) / fade);
    public static Vector2 BoundedAim(Vector2 aim) => new(
        MathHelper.Clamp(aim.X, 320, Main.maxTilesX * 16 - 320),
        MathHelper.Clamp(aim.Y, 500, Main.maxTilesY * 16 - 640));
    public const float BodyArtAngle = .2692f;
    public const float HeadArtAngle = .43f;
    // All dragon layers now use the artist's native 2px grid. Gameplay sockets
    // and hitboxes were authored against the previous 0.82-scale rig.
    public const float DragonScale = 1f;
    public const float DragonSizeFactor = DragonScale / .82f;
    internal const float TangentRadius = 96f * DragonScale;
    internal const float GateFade = 200f * DragonScale;
    internal const float GateClearance = 300f * DragonScale;
    // Coordinates in the shared 384 x 396 head canvas. The beam, its warning,
    // and its hit test use the same mouth point even on a headless server.
    internal static readonly Vector2 HeadOrigin = new(202f, 204f);
    internal static readonly Vector2 JawHinge = new(178f, 314f);
    public static readonly Vector2 DragonMuzzleOffset =
        (new Vector2(352f, 321f) - HeadOrigin).RotatedBy(-HeadArtAngle) * DragonScale;
    internal static float SegmentScale(int order) =>
        DragonScale * (order == 0 ? 1.10f : order == 1 ? 1.055f : 1f);
    internal static bool MirrorDragon(Vector2 facing, bool previous) =>
        facing.X < -.16f || facing.X <= .16f && previous;
    internal static Vector2 DragonReflection(Vector2 local, bool mirrored) => new(local.X, mirrored ? -local.Y : local.Y);
    internal static float DragonArtTurn(float heading, float art, bool mirrored) => heading + (mirrored ? art : -art);
    internal static Vector2 SpriteOrigin(Vector2 origin, int height, bool mirrored) =>
        mirrored ? new Vector2(origin.X, height - origin.Y) : origin;
    public static int DragonHitbox(int originalSide) => (int)MathF.Round(originalSide * DragonSizeFactor);
    public static float SegmentSpan(int order) => (order >= TailTipIndex ? 231.4f :
        order == TailMidIndex ? 184 : order == TailBaseIndex ? 206.7f : 232.4f) * DragonScale;
    public static float SegmentDistance(int order)
    {
        // Keep the first scale under the skull even when the jaw turns independently.
        // ~160px pitch for the trunk, with tighter spacing at the tapered tail.
        float distance = 144f * DragonScale;
        for (int i = 1; i <= order; i++) distance += (SegmentSpan(i - 1) + SegmentSpan(i)) * .5f - 72f * DragonScale;
        return distance;
    }
    public static Vector2 BoltSize(TideShot kind) => kind switch
    {
        TideShot.Rain => new Vector2(9, 23), TideShot.Seeker => new Vector2(20, 24),
        TideShot.Note or TideShot.CharmNote => new Vector2(22, 26), TideShot.StormSpark => new Vector2(26),
        _ => new Vector2(18, 18)
    };
    public static int HumanFloor(int maximum, TideStage stage) => stage switch
    {
        TideStage.Cantor or TideStage.Leviathan => (int)(maximum * .8f),
        TideStage.Covenant => maximum / 2,
        _ => 1
    };
    public static int DragonFloor(int maximum, TideStage stage) => stage switch
    {
        TideStage.Cantor or TideStage.Leviathan => (int)(maximum * .8f),
        TideStage.Covenant or TideStage.LastSong => maximum / 2,
        _ => 0
    };
    public static bool HumanVulnerable(TideStage stage) => stage is TideStage.Cantor or TideStage.Covenant or TideStage.LastSong;
    public static bool DragonVulnerable(TideStage stage) => stage is TideStage.Leviathan or TideStage.Covenant or TideStage.LastTide;
    public static float BreathTurnRate(float distance) => MathHelper.Lerp(.003f, .018f, MathHelper.Clamp((distance - 260) / 1100, 0, 1));
    public static Vector2 Attach(Vector2 joint, float angle, Vector2 artAnchor, Vector2 origin, float scale) =>
        joint - (artAnchor - origin).RotatedBy(angle) * scale;
    public static float Smooth(float v) => MathHelper.SmoothStep(0, 1, MathHelper.Clamp(v, 0, 1));
    public static int FinalePattern(int timer) => Math.Clamp(timer / 540, 0, 3);
    public static bool IsLineShot(TideShot kind) => kind is TideShot.Column or TideShot.Breath or TideShot.Gate or TideShot.Lattice;
    public static bool AllowsLineShot(int total, int lines) => (lines + 1) * 5 <= total + 1;
    public static float FinaleOpacity(int timer, int transition) => 1 - Smooth((timer - (FinaleTime - 160)) / 150f);
    // Offsets are frozen around the target when a phrase begins. No zone follows the player.
    public static Vector2[] FinaleOffsets(int pattern, int wave)
    {
        float turn = wave * MathHelper.PiOver2;
        if (pattern == 0) return new[] { new Vector2(-430, -300), new Vector2(430, -300), new Vector2(-430, 300), new Vector2(430, 300) };
        if (pattern == 1) return new[] { new Vector2(380, -270).RotatedBy(turn), new Vector2(520, 50).RotatedBy(turn),
            new Vector2(380, 270).RotatedBy(turn) };
        if (pattern == 2)
        {
            var result = new Vector2[6];
            for (int i = 0; i < result.Length; i++) result[i] = (turn + (i + 1.5f) * MathHelper.TwoPi / 8).ToRotationVector2() * 510;
            return result;
        }
        return new[] { new Vector2(-600, -260), new Vector2(-300, 260), new Vector2(300, -260), new Vector2(600, 260) };
    }
    public static int HitLimit(int life, int floor) => Math.Max(1, life - floor);
}
