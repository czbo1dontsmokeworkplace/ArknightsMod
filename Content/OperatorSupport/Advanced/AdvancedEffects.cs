using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using static ArknightsMod.Content.OperatorSupport.AdvancedOperatorDispatcher;

namespace ArknightsMod.Content.OperatorSupport;

// All coordinates are in world pixels. Every emitter has a fixed pool and its own
// clock, so a multisegment enemy cannot multiply the effect budget by its length.
internal sealed partial class AdvancedEffects(int id)
{
    private enum Stamp
    {
        Halo, Glint, Star, Corona, Ripple, Smoke, Needle, Dust,
        Flash, Ash, Fuse, Fire, Spur, Rock, Crack, Bubble,
        Slab, Coil, Arc, Chips, Stone, Panel, Shock, Bolt,
        Staff, Ghost, Note, Pipe, Spark, Curtain, Crescent, Echo,
        Wave, Gem, Crystal, Score, Zap, Sword, Slash, Point,
        Flame, Spire, Shine, Jet, Glitter, Flare, Silk, Ember,
        Thrust, Exhaust, Muzzle, Cartridge, EchoChen, ChenFront, ChenDash, Dragon,
        Candle, Gash, Scythe, BloodFlash, BloodRibbon, Axe, Tooth, Edge,
        Saw, Inferno, Thermal, Heat, Glass, Prism, Diamond, Spear,
        ForgeBlade, Seal, Forge, Crucible, Frost, Temper, Phoenix, Bird,
        Torch, Pyre, Wing, Lily, Comet, PetalFire, Scope, Hunt,
        Arrow, Spike, Anchor, Crest, Wind, Sea, Tide, Square
    }
    private static Texture2D atlas;
    internal static void Clear() => atlas = null;
    internal static Color Tint(int who) => who switch
    {
        Wisadel => new Color(255, 79, 52), Rosmontis => new Color(86, 184, 255),
        Tragodia => new Color(174, 106, 255), Closure => new Color(32, 248, 209),
        Ebenholz => new Color(254, 166, 55), Oblivionis => new Color(255, 95, 188),
        Entelechia => new Color(237,52,85),
        Fiammetta => new Color(255,110,35),
        Chen => new Color(255,77,81),
        Gavial => new Color(74,242,162),
        Reed => new Color(255,161,52),
        Necrass => new Color(144,208,239),
        Carnelian => new Color(254,132,71),
        Typhon => new Color(165,118,255),
        Bagpipe => new Color(255,128,36),
        Ulpianus => new Color(72,144,255),
        Lin => new Color(244,152,208),
        Nian => new Color(255,86,49),
        Blaze => new Color(255,80,35),
        Mudrock => new Color(191,145,118),
        _ => new Color(129, 147, 255)
    };
    private Color Accent => id switch
    {
        Wisadel => new Color(255, 182, 69), Rosmontis => new Color(246, 194, 116),
        Tragodia => new Color(255, 193, 126), Closure => new Color(255, 141, 80),
        Ebenholz => new Color(249, 47, 44), Oblivionis => new Color(125, 129, 255),
        Entelechia => new Color(255,192,150),
        Fiammetta => new Color(255,221,111),
        Chen => new Color(85,186,255),
        Gavial => new Color(255,202,58),
        Reed => new Color(255,233,148),
        Necrass => new Color(165,116,255),
        Carnelian => new Color(255,208,104),
        Typhon => new Color(224,167,255),
        Bagpipe => new Color(255,217,103),
        Ulpianus => new Color(149,241,255),
        Lin => new Color(153,234,255),
        Nian => new Color(73,226,241),
        Blaze => new Color(255,171,57),
        Mudrock => new Color(246,195,110),
        _ => new Color(252, 68, 67)
    };
    private Color MainColor => Tint(id);
    private static readonly Color Ink = new(25, 19, 42);
    private int tick, mode, side, gravity, pulse, launch, recoil, nextImpact, cue, impactCursor;
    private float alpha, scale = 1f;
    private bool heavy, moving;
    private Vector2 shot, cuePoint, source;
    private readonly record struct Blast(Vector2 Point, int Time, bool Heavy, float Seed);
    private readonly Blast[] impacts = new Blast[6];
    private static Vector2 Unit(float theta) => new(MathF.Cos(theta), MathF.Sin(theta));
    private static float Out(float x) => 1f - (1f-x)*(1f-x);
    private static float Sin(float x) => MathF.Sin(x);
    private float Clock => tick / 60f + id * .64f;
    internal void Land() => launch = 32;
    internal void Activate() => pulse = 36;
    internal void Fire(Vector2 origin, Vector2 aim, bool powerful)
    {
        source = origin;
        shot = aim;
        heavy = powerful;
        recoil = 16;
    }
    internal void Cue(Vector2 pos) { cue = 12; cuePoint = pos; }
    internal void Impact(Vector2 pos, bool powerful)
    {
        if (tick < nextImpact)
        {
            // The cannon spawns a normal hit and its larger explosion in the same tick.
            int previous = (impactCursor + impacts.Length - 1) % impacts.Length;
            if (powerful && !impacts[previous].Heavy && impacts[previous].Time == tick)
                impacts[previous] = impacts[previous] with { Heavy = true };
            return;
        }
        nextImpact = tick + (id is Closure or Ebenholz ? 6 : 8);
        impacts[impactCursor] = new(pos, tick, powerful, .01f + (tick * .71f + id) % 6.28f);
        impactCursor = (impactCursor + 1) % impacts.Length;
    }
    internal void Tick(Vector2 center, int skill, int grav, int facing, float displayScale, bool travel)
    {
        tick++; mode = skill; gravity = grav; side = facing; scale = displayScale; moving = travel;
        if (pulse > 0) pulse--;
        if (launch > 0) launch--;
        if (cue > 0) cue--;
        if (recoil > 0) recoil--;
        Lighting.AddLight(center, MainColor.ToVector3() * (.13f + recoil * .019f + pulse * .005f));
    }

    // AlphaBlend with premultiplied RGB. Black-backed light masks are purely additive.
    // Pigment (smoke, ink and stone) keeps its opacity and silhouettes in daylight.
    private void Paint(Stamp stamp, Vector2 at, float w, float h, float angle, Color color, float strength,
        bool solid = false, int quadrant = -1)
    {
        if (strength <= .004f || w <= 0 || h <= 0) return;
        int k = (int)stamp;
        var rect = new Rectangle(k % 8 * 196 + 2, k / 8 * 196 + 2, 192, 192);
        if (quadrant >= 0) rect = new Rectangle(rect.X + quadrant % 2 * 96, rect.Y + quadrant / 2 * 96, 96, 96);
        Color tint = color * Math.Clamp(strength * alpha, 0f, 1f);
        if (!solid)
        {
            // Retain a fraction of coverage rather than summing several white centres.
            // This also lets strokes keep their hue against the daytime sky.
            tint.A = stamp is Stamp.Curtain or Stamp.Shine or Stamp.Glitter or Stamp.Crest ? (byte)0 : (byte)(tint.A * .52f);
        }
        Main.spriteBatch.Draw(atlas, at, rect, tint, angle, rect.Size() / 2,
            new Vector2(w / rect.Width, h / rect.Height), SpriteEffects.None, 0);
    }
    private void Glow(Vector2 at, float size, Color color, float amount) =>
        Paint(Stamp.Halo, at, size, size, 0, color, amount);
    private void Line(Vector2 a, Vector2 b, float thickness, Color color, float power, bool solid = false)
    {
        Vector2 d = b-a;
        Paint(Stamp.Needle, (a+b)*.5f, Math.Min(185f, d.Length()*1.15f), thickness*12f, d.ToRotation(), color, power, solid);
    }

}
